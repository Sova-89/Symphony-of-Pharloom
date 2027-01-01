// FastEntry.cs — вход героя в комнату мода без пауз игры и возврат после смерти без замедления (0.0.57).
//
// Чёрный экран после смерти длился 1,59 с, из них 1,34 с — шаг
// «герой поставлен, игра идёт». В обычном входе в Зал тот же шаг занимает 0,54 с. Причин две, обе в коде игры:
//   1. HeroController.EnterScene для двери ждёт 0,165 с (EnterHeroSubFadeUp) и ещё 0,33 с (дверь с dontWalkOutOfDoor).
//      Ждёт по часам игры (WaitForSeconds), экран у нас в это время чёрный, ждать нечего.
//   2. Заготовка смерти замедляет игру в 20 раз (в логе «time x0,05»). Мы обрываем её через 0,2 с, замедление остаётся
//      и растягивает те же паузы входа: 0,54 с превращаются в 1,34 с.
// Здесь: (1) паузы входа обнуляются, только пока грузится комната мода; (2) пока идёт возврат, замедление снимается.
// Часы игры быстрее обычного не идут: TimeManager сам не пускает скорость выше 1, и мы её не трогаем.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        static BepInEx.Configuration.ConfigEntry<bool> cfgFastEntry;
        internal static bool fastEntryNow;        // идёт загрузка комнаты мода
        internal static float fastEntryUntil;     // и не дольше этого момента (страховка, если загрузка оборвётся)
        internal static int entryWaitsCut;        // сколько пауз игры убрано за эту загрузку
        internal static int entryWaitsFound;      // сколько таких пауз нашлось в коде игры при запуске

        // Паузы входа в коде игры: 0,165 с перед включением экрана и 0,33 с у двери, из которой герой не выходит шагом
        internal static readonly float[] EntryWaits = { 0.165f, 0.33f };
        internal static readonly string[] EntryRoutines = { "EnterScene", "EnterHeroSubFadeUp" };

        void InitFastEntry(Harmony h)
        {
            cfgFastEntry = Config.Bind("Rooms", "FastEntry", true,
                "Вход в комнаты мода (Атриум, Зал, комната отдыха) без пауз игры: игра при входе через дверь ждёт 0.165 и 0.33 секунды, "
                + "экран в это время чёрный. true (по умолчанию): пауз нет, переход короче на полсекунды. false: как в игре. На входы в бои не влияет.");
            int routines = 0;
            foreach (var name in EntryRoutines)
            {
                try
                {
                    var mn = RoutineBody(typeof(HeroController), name);
                    if (mn == null) { Logger.LogWarning("Rooms: fast entry: the game has no routine " + name); continue; }
                    h.Patch(mn, transpiler: new HarmonyMethod(typeof(Plugin), nameof(EntryWaitsTranspiler)));
                    routines++;
                }
                catch (Exception e) { Logger.LogWarning("Rooms: fast entry: " + name + " was not changed: " + e.Message); }
            }
            Logger.LogInfo("Rooms: fast entry " + (cfgFastEntry.Value ? "on" : "off in the settings") + ": " + entryWaitsFound
                + " entry pause(s) of the game found in " + routines + " routine(s)");
        }

        // Тело корутины игры: вложенный тип «<Имя>d__N» и его MoveNext
        internal static MethodInfo RoutineBody(Type owner, string name)
        {
            foreach (var t in owner.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public))
                if (t.Name.StartsWith("<" + name + ">d__", StringComparison.Ordinal))
                    return t.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return null;
        }

        internal static bool IsEntryWait(float seconds)
        {
            foreach (var w in EntryWaits) if (Mathf.Abs(seconds - w) < 0.0005f) return true;
            return false;
        }

        // После каждой такой константы вставляем вызов EntryWait: он вернёт её же или 0
        public static IEnumerable<CodeInstruction> EntryWaitsTranspiler(IEnumerable<CodeInstruction> src)
        {
            var ask = typeof(Plugin).GetMethod(nameof(EntryWait), BindingFlags.Static | BindingFlags.Public);
            foreach (var c in src)
            {
                yield return c;
                if (c.opcode == OpCodes.Ldc_R4 && c.operand is float && IsEntryWait((float)c.operand))
                {
                    entryWaitsFound++;
                    yield return new CodeInstruction(OpCodes.Call, ask);
                }
            }
        }

        public static float EntryWait(float seconds)
        {
            if (!fastEntryNow || cfgFastEntry == null || !cfgFastEntry.Value) return seconds;
            return EntryWaitCut(seconds);
        }

        // Отдельно, чтобы вне загрузки комнаты мода часы Unity не трогались совсем
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static float EntryWaitCut(float seconds)
        {
            if (Time.realtimeSinceStartup > fastEntryUntil) { fastEntryNow = false; return seconds; }
            entryWaitsCut++;
            return 0f;
        }

        void FastEntryBegin() { entryWaitsCut = 0; fastEntryUntil = Time.realtimeSinceStartup + 30f; fastEntryNow = true; }
        void FastEntryEnd() { fastEntryNow = false; }

        // ---- замедление, оставшееся от вспышки смерти ----
        // Рычаги времени медленнее обычного ставим на 1 (не отпускаем: хозяин рычага может им ещё пользоваться).
        // Возвращает, сколько рычагов пришлось поправить; slowest — самый медленный из них.
        internal static int UnslowTime(ref float slowest)
        {
            int done = 0;
            try
            {
                var list = fTimeControls != null ? fTimeControls.GetValue(null) as IList : null;
                if (list == null) return 0;
                var slow = new List<TimeManager.TimeControlInstance>();
                foreach (var o in list)
                {
                    var c = o as TimeManager.TimeControlInstance;
                    if (c != null && c.TimeScale < 0.99f) slow.Add(c);
                }
                foreach (var c in slow)
                {
                    if (c.TimeScale < slowest) slowest = c.TimeScale;
                    c.TimeScale = 1f;
                    done++;
                }
            }
            catch (Exception) { }
            return done;
        }

        // Идёт от чёрного экрана после смерти до конца возврата. Правим в конце кадра: после корутин игры, которые ведут замедление.
        IEnumerator KeepTimeNormal()
        {
            string was = TimeNote();
            int frames = 0, fixes = 0; float slowest = 1f, t = 0f;
            var end = new WaitForEndOfFrame();
            while ((leaving || returning || againNow) && t < 6f)
            {
                int n = UnslowTime(ref slowest);
                if (n > 0) { frames++; fixes += n; }
                yield return end;
                t += Time.unscaledDeltaTime;
            }
            againNow = false;
            if (fixes > 0)
                Logger.LogInfo("Time: slow motion left by the death flash was taken off on " + frames + " frame(s) (slowest x" + slowest.ToString("0.##")
                    + "; at the cut: " + was + "); now x" + Time.timeScale.ToString("0.##"));
            else
                Logger.LogInfo("Time: no slow motion to take off after the death flash (at the cut: " + was + ")");
        }
    }
}
