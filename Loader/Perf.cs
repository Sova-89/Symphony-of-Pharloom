// Symphony of Pharloom: нагрузка мода. Две вещи.
//
// 1. Рисование. Раньше у плагина был свой OnGUI, и Unity звала его каждый кадр по два раза и больше, даже когда
//    рисовать нечего (обычная игра, мод не открыт). Теперь рисует отдельный маленький компонент SymphonyOverlay:
//    он включён, только пока есть что рисовать (затемнение, окно снаряжения, значки привязок, окошко у статуи,
//    подсказки в комнатах мода, надпись). В обычной игре без привязок он выключен, и Unity его не зовёт вообще.
//    Раскладку IMGUI (GUILayout) мод не использует, поэтому она у компонента отключена: один вызов на кадр вместо двух.
//
// 2. Замер. В лог идут строки «Perf: …»: средний кадр, сколько кадров длиннее 50 мс и сколько миллисекунд на кадр
//    занимает код мода (Update и рисование), отдельно для обычной игры, окна снаряжения, комнат мода и боя.
//    По ним видно, грузит ли игру сам мод. Сам замер стоит два чтения счётчика времени на кадр.
//    Не меряется: вставки в методы игры (они выходят сразу, когда мод не в деле) и видеокарта.
//    Отключить: [Debug] PerfLog = false.
using System;
using System.Diagnostics;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace SymphonyLoader
{
    // Рисует всё, что мод показывает на экране. Включается и выключается из Plugin.SyncOverlay.
    internal sealed class SymphonyOverlay : MonoBehaviour
    {
        void Awake() { useGUILayout = false; }

        void OnGUI()
        {
            var p = Plugin.self;
            if ((object)p == null) return;
            long t0 = Stopwatch.GetTimestamp();
            try { p.DrawOverlay(); }
            finally { Plugin.PerfDraw(Stopwatch.GetTimestamp() - t0); }
        }
    }

    public partial class Plugin
    {
        ConfigEntry<bool> cfgPerf;
        SymphonyOverlay overlay;

        static long perfTicksUpdate, perfTicksDraw, perfTicksIcons, perfWorstIcons;
        static int perfFrames, perfDraws, perfSlow;
        static float perfSeconds, perfWorstFrame;
        static string perfState = "";
        static bool perfOn;

        const float PerfSlowFrame = 0.05f;        // кадр длиннее 50 мс считается медленным
        const float PerfEveryGame = 300f;         // обычная игра: строка раз в 5 минут
        const float PerfEveryOther = 60f;         // окно, комнаты мода, бой: раз в минуту

        void InitPerfConfig()
        {
            cfgPerf = Config.Bind("Debug", "PerfLog", true,
                "Писать в лог строки «Perf»: средний кадр, медленные кадры и сколько миллисекунд на кадр занимает код мода. "
                + "Нужно, чтобы по логу тестера было видно, грузит ли игру сам мод. На скорость игры не влияет.");
            perfOn = cfgPerf.Value;
        }

        void InitOverlay()
        {
            overlay = gameObject.AddComponent<SymphonyOverlay>();
            overlay.enabled = false;
            try
            {
                Logger.LogInfo("Perf: PC: " + SystemInfo.graphicsDeviceName + ", video memory " + SystemInfo.graphicsMemorySize + " MB, memory "
                    + SystemInfo.systemMemorySize + " MB, processor threads " + SystemInfo.processorCount + ", screen " + Screen.width + "x" + Screen.height);
            }
            catch (Exception) { }
        }

        // Есть ли сейчас что рисовать. Правило собрано в чистую функцию, чтобы его проверял стенд.
        internal static bool OverlayNeeded(float fade, bool window, bool pick, bool inRoom, bool inFight, bool flash, bool bindsShown)
        {
            return fade > 0.001f || window || pick || inRoom || inFight || flash || bindsShown;
        }

        bool NeedsOverlay()
        {
            return OverlayNeeded(fade, gearWindow != null && gearWindow.Open, pickFight != null, inRoom, currentFight != null,
                Time.unscaledTime < flashUntil, AnyBind() && HeroController.SilentInstance != null);
        }

        // В конце каждого кадра (LateUpdate): к этому времени клавиши и сопрограммы кадра уже отработали
        void SyncOverlay()
        {
            if (overlay == null) return;
            bool need = NeedsOverlay();
            if (overlay.enabled != need) overlay.enabled = need;
        }

        // ---------- замер ----------
        string PerfStateNow()
        {
            if (HeroController.SilentInstance == null) return "";   // меню и загрузка: не меряем
            if (gearWindow != null && gearWindow.Open) return "gear window";
            if (currentFight != null) return "fight";
            if (inRoom) return curScene == SceneHall ? "Hall" : "Atrium";
            return "game";
        }

        void PerfFrame(long ticks)
        {
            if (!perfOn) return;
            string st = PerfStateNow();
            if (st != perfState) { PerfFlush(); perfState = st; }
            if (st.Length == 0) return;
            float dt = Time.unscaledDeltaTime;
            perfTicksUpdate += ticks;
            perfFrames++;
            perfSeconds += dt;
            if (dt > perfWorstFrame) perfWorstFrame = dt;
            if (dt > PerfSlowFrame) perfSlow++;
            PerfWhyFrame(dt, dt > PerfSlowFrame);   // PerfWhy.cs: отчего кадр был долгим
            if (perfSeconds >= (st == "game" ? PerfEveryGame : PerfEveryOther)) PerfFlush();
        }

        internal static void PerfDraw(long ticks)
        {
            if (!perfOn) return;
            perfTicksDraw += ticks;
            perfDraws++;
        }

        internal static void PerfIcons(long ticks)
        {
            if (!perfOn) return;
            perfTicksIcons += ticks;
            if (ticks > perfWorstIcons) perfWorstIcons = ticks;
        }

        static double TicksMs(long ticks) { return ticks * 1000.0 / Stopwatch.Frequency; }

        void PerfFlush()
        {
            // меньше 60 кадров: слишком короткий отрезок, цифры ничего не скажут
            if (perfFrames >= 60 && perfState.Length > 0)
                Logger.LogInfo(PerfLine(perfState, perfSeconds, perfFrames, perfSlow, perfWorstFrame, TicksMs(perfTicksUpdate), TicksMs(perfTicksDraw),
                    TicksMs(perfTicksIcons), TicksMs(perfWorstIcons)) + PerfWhyNote());
            else PerfWhyNote();   // короткий отрезок: счётчики причин тоже сбрасываем
            perfTicksUpdate = 0; perfTicksDraw = 0; perfTicksIcons = 0; perfWorstIcons = 0;
            perfFrames = 0; perfDraws = 0; perfSlow = 0;
            perfSeconds = 0f; perfWorstFrame = 0f;
        }

        // Строка замера. updateMs: всё время Update мода за отрезок (поиск значков входит в него), drawMs: рисование.
        internal static string PerfLine(string state, float seconds, int frames, int slow, float worstFrame, double updateMs, double drawMs,
            double iconsMs, double iconsWorstMs)
        {
            var c = CultureInfo.InvariantCulture;
            if (frames <= 0) return "Perf: " + state + ": no frames";
            double frameMs = seconds * 1000.0 / frames;
            double modMs = (updateMs + drawMs) / frames;
            double share = frameMs > 0 ? modMs / frameMs * 100.0 : 0;
            string line = "Perf: " + state + ", " + seconds.ToString("0", c) + " s, " + frames + " frames: frame " + frameMs.ToString("0.0", c)
                + " ms on average (" + (frameMs > 0 ? 1000.0 / frameMs : 0).ToString("0", c) + " fps), frames over 50 ms: " + slow
                + ", longest " + (worstFrame * 1000f).ToString("0", c) + " ms; the mod's own code: " + modMs.ToString("0.000", c) + " ms per frame ("
                + share.ToString("0.00", c) + "% of the frame): keys and checks " + (Math.Max(0, updateMs - iconsMs) / frames).ToString("0.000", c)
                + ", drawing " + (drawMs / frames).ToString("0.000", c);
            if (iconsMs > 0.5)
                line += "; icon search " + iconsMs.ToString("0", c) + " ms in total, longest step " + iconsWorstMs.ToString("0", c) + " ms";
            return line;
        }
    }
}
