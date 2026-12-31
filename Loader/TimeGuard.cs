// TimeGuard.cs: время игры не должно оставаться остановленным после перехода, который начал мод.
// Нажатие «[» посреди боя давало долгий чёрный экран, после которого игра застывала.
// Лог 0.0.46: «still waiting … state ENTERING_LEVEL … time x0» все 25 с и «time x0» после возврата.
// Игра ставит героя в комнату по своим часам; если они стоят, она ждёт вечно.
// Часы игры = TimeManager.TimeScale × CameraShakeTimeScale × … × «рычаги времени» (TimeManager.UpdateTimeScale). Остановить их могут:
//   - пауза (GameManager.SetPausedState ставит TimeScale 0);
//   - «стоп-кадр» удара (CameraShakeManager.FreezeFrames ставит CameraShakeTimeScale 0 и возвращает 1 в конце своей корутины;
//     если корутину оборвать, ноль остаётся — CameraShakeManager.OnDisable его не снимает);
//   - рычаг времени, который не отпустили (TimeManager.CreateTimeControl, например BattleScene.EndBattle).
// Какой из них срабатывает, по логу 0.0.46 не видно. Поэтому: «[» на паузе не работает, а если во время перехода мода
// часы стоят дольше секунды без паузы — пишем в лог, что именно их держит, и запускаем.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const float TimeStuckAfter = 1f;   // настоящие стоп-кадры игры длятся доли секунды

        // обычное отражение, без AccessTools: эти поля заполняются при загрузке класса плагина
        const BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        const BindingFlags AnyInst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly FieldInfo fFreezesRunning = typeof(CameraShakeManager).GetField("_freezesRunning", AnyStatic);
        static readonly FieldInfo fTimeControls = typeof(TimeManager).GetField("_timeControlInstances", AnyStatic);
        static readonly FieldInfo fBaseScale = typeof(TimeManager).GetField("_timeScale", AnyStatic);
        static readonly FieldInfo fShakeScale = typeof(TimeManager).GetField("_cameraShakeTimeScale", AnyStatic);
        static readonly PropertyInfo pBaseScale = typeof(TimeManager).GetProperty("TimeScale", AnyStatic);
        static readonly PropertyInfo pShakeScale = typeof(TimeManager).GetProperty("CameraShakeTimeScale", AnyStatic);

        // Игра сама остановила часы: меню паузы или инвентарь.
        // 0.0.49: инвентарь тоже ставит игру на паузу (GameManager.SetIsInventoryOpen зовёт SetPausedState), но состояние игры
        // при этом остаётся PLAYING, а IsGamePaused() смотрит только на состояние. В 0.0.48 мод этого не знал и на скамейке
        // Атриума, пока в инвентаре меняли крест, «запустил» часы (лог: «Time: … during play (… base x0 … state PLAYING)»).
        static readonly FieldInfo fIsPaused = typeof(GameManager).GetField("isPaused", AnyInst);
        internal static bool InventoryOpen()
        {
            var pd = PlayerData.instance;
            return pd != null && pd.isInventoryOpen;
        }
        internal static bool GamePaused()
        {
            var gm = GameManager.SilentInstance;
            if (gm == null) return false;
            if (gm.GameState == GlobalEnums.GameState.PAUSED || InventoryOpen()) return true;
            try { return fIsPaused != null && (bool)fIsPaused.GetValue(gm); } catch (Exception) { return false; }
        }

        static float ReadScale(FieldInfo f)
        {
            try { return f != null ? (float)f.GetValue(null) : -1f; } catch (Exception) { return -1f; }
        }

        // Что сейчас держит часы игры (для лога)
        internal static string TimeNote()
        {
            int controls = -1, stopped = 0, freezes = -1;
            try
            {
                var list = fTimeControls != null ? fTimeControls.GetValue(null) as IList : null;
                if (list != null)
                {
                    controls = list.Count;
                    foreach (var c in list)
                    {
                        var p = c != null ? c.GetType().GetProperty("TimeScale", AnyInst) : null;
                        if (p != null && (float)p.GetValue(c, null) < 0.01f) stopped++;
                    }
                }
            }
            catch (Exception) { }
            try { if (fFreezesRunning != null) freezes = (int)fFreezesRunning.GetValue(null); } catch (Exception) { }
            var gm = GameManager.SilentInstance;
            return "time x" + Time.timeScale.ToString("0.##") + ": base x" + ReadScale(fBaseScale).ToString("0.##")
                + ", hit freeze x" + ReadScale(fShakeScale).ToString("0.##") + " (freezes running " + freezes + ")"
                + ", time controls " + controls + " (stopped " + stopped + ")"
                + ", paused " + GamePaused() + ", inventory open " + InventoryOpen() + ", state " + (gm != null ? gm.GameState.ToString() : "no game");
        }

        // Каждый кадр, пока игрок в моде. Чиним только одно: игра меняет комнату (состояние не PLAYING и не PAUSED),
        // а часы стоят дольше секунды. В такой момент ни пауза, ни инвентарь законно открыты быть не могут, а игра
        // без часов героиню в комнату не поставит. В обычной игре часы не трогаем: только пишем в лог, если они стоят без паузы.
        float timeStoppedFor;
        bool timeStopNoted;
        void TimeWatchTick()
        {
            if (!session && !leavingMod && currentFight == null) { timeStoppedFor = 0f; timeStopNoted = false; return; }
            if (Time.timeScale >= 0.01f) { timeStoppedFor = 0f; timeStopNoted = false; return; }
            var gm = GameManager.SilentInstance;
            if (gm == null) return;
            var st = gm.GameState;
            bool changingRoom = st == GlobalEnums.GameState.ENTERING_LEVEL || st == GlobalEnums.GameState.EXITING_LEVEL || st == GlobalEnums.GameState.LOADING;
            if (!changingRoom && GamePaused()) { timeStoppedFor = 0f; timeStopNoted = false; return; }
            timeStoppedFor += Time.unscaledDeltaTime;
            if (changingRoom)
            {
                if (timeStoppedFor < TimeStuckAfter) return;
                timeStoppedFor = 0f;
                RestartTime("a room change");
            }
            else if (timeStoppedFor >= 3f && !timeStopNoted)
            {
                timeStopNoted = true;
                Logger.LogWarning("Time: game time stands still with no pause and no inventory (" + TimeNote() + "); left as is");
            }
        }

        void RestartTime(string where)
        {
            string was = TimeNote();
            var did = new List<string>();
            try
            {
                if (ReadScale(fShakeScale) < 0.01f && pShakeScale != null)
                {
                    if (fFreezesRunning != null) fFreezesRunning.SetValue(null, 0);
                    pShakeScale.SetValue(null, 1f, null);
                    did.Add("hit freeze ended");
                }
            }
            catch (Exception e) { Logger.LogWarning("Time: the hit freeze could not be ended: " + e.Message); }
            try
            {
                var list = fTimeControls != null ? fTimeControls.GetValue(null) as IList : null;
                if (list != null)
                {
                    var stuck = new List<object>();
                    foreach (var c in list)
                    {
                        var p = c != null ? c.GetType().GetProperty("TimeScale", AnyInst) : null;
                        if (p != null && (float)p.GetValue(c, null) < 0.01f) stuck.Add(c);
                    }
                    foreach (var c in stuck)
                    {
                        var rel = c.GetType().GetMethod("Release", AnyInst);
                        if (rel != null) rel.Invoke(c, null);
                    }
                    if (stuck.Count > 0) did.Add(stuck.Count + " time control(s) released");
                }
            }
            catch (Exception e) { Logger.LogWarning("Time: time controls could not be released: " + e.Message); }
            try
            {
                // пауза инвентаря, пережившая смену комнаты: снимаем её так, как это делает сама игра
                var gm = GameManager.SilentInstance;
                if (InventoryOpen() && gm != null)
                {
                    var m = typeof(GameManager).GetMethod("SetIsInventoryOpen", AnyInst);
                    if (m != null) { m.Invoke(gm, new object[] { false }); did.Add("inventory pause lifted"); }
                }
                if (ReadScale(fBaseScale) < 0.01f && pBaseScale != null) { pBaseScale.SetValue(null, 1f, null); did.Add("base time set to 1"); }
            }
            catch (Exception e) { Logger.LogWarning("Time: base time could not be set: " + e.Message); }
            if (Time.timeScale < 0.01f) { Time.timeScale = 1f; did.Add("Unity time set to 1"); }
            Logger.LogWarning("Time: game time stood still with no pause during " + where + " (" + was + "); done: "
                + (did.Count > 0 ? string.Join(", ", did) : "nothing") + "; now x" + Time.timeScale.ToString("0.##"));
        }

        // ---- крест, надетый на скамейке мода, остаётся ----
        // Без этого крест на скамейке в Атриуме не менялся.
        // Лог 0.0.46, строка после первого боя: «save values put back …: CurrentCrestID, PreviousCrestID» — крест, надетый на скамейке
        // Атриума, мод вернул к тому, что был на входе. Окно снаряжения мода свои перемены запоминает (Gear.cs, GearChange),
        // а перемены из инвентаря игры — нет. До 0.0.89 мод следил за крестом, только пока героиня сидит на скамейке, и крест,
        // надетый стоя (с модом на смену снаряжения где угодно), после боя менялся на прежний, например Охотница III на Охотницу I.
        // Теперь: что надето в комнате мода вне боя — то и есть «как на входе».
        static readonly string[] BenchKept = { "CurrentCrestID", "PreviousCrestID", "IsCurrentCrestTemp" };
        static FieldInfo[] benchKeptFields;

        void BenchKeepTick()
        {
            if (!session || currentFight != null || !inRoom || returning || leavingMod) return;
            var pd = PlayerData.instance;
            if (pd == null || !IsOwnScene(curScene)) return;
            if (benchKeptFields == null)
            {
                var l = new List<FieldInfo>();
                foreach (var n in BenchKept) { var f = typeof(PlayerData).GetField(n, AnyInst); if (f != null) l.Add(f); }
                benchKeptFields = l.ToArray();
            }
            foreach (var f in benchKeptFields)
            {
                object now, was;
                try { now = f.GetValue(pd); } catch (Exception) { continue; }
                if (!snapshot.TryGetValue(f, out was) || Equals(now, was)) continue;
                snapshot[f] = now;
                if (f.Name == "CurrentCrestID") Logger.LogInfo("Session: crest changed in " + curScene + " (" + was + " -> " + now + "), kept");
            }
        }

        // ---- темнота экрана в комнатах мода (0.0.60) ----
        // После боя комната оставалась тёмной. Лог: бой в Bay_Cave_11, после возврата в Зал
        // «darkness: on screen 1 … room 0»: на экране осталась темнота пещеры, хотя у комнаты мода темнота 0.
        // Игра ставит темноту экрана в CustomSceneManager.Start (число «Darkness Level» у виньетки героини и событие RESET)
        // и в DarknessRegion (области темноты; список «внутри каких областей героиня» — общий на всю игру и переживает комнату).
        // Кто из них оставил 1, по логу не видно, поэтому: в комнате мода сверяем экран с комнатой и, если не совпало,
        // ставим темноту комнаты тем же способом, что игра (DarknessRegion.SetDarknessLevel), и пишем в лог, что нашли.
        static readonly FieldInfo fInsideRegions = typeof(DarknessRegion).GetField("_insideRegions", AnyStatic);
        float darkCheckAt;

        void DarknessTick()
        {
            if (!inRoom || Time.unscaledTime < darkCheckAt) return;
            darkCheckAt = Time.unscaledTime + 0.5f;
            SyncDarkness("in the room");
        }

        internal bool SyncDarkness(string where)
        {
            try
            {
                var hero = HeroController.SilentInstance; var gm = GameManager.SilentInstance;
                if (hero == null || gm == null || gm.sm == null || hero.vignetteFSM == null) return false;
                var v = hero.vignetteFSM.FsmVariables.FindFsmInt("Darkness Level");
                if (v == null) return false;
                int want = gm.sm.darknessLevel, was = v.Value;
                // области темноты из ушедших комнат в списке игры не нужны
                int regions = -1, gone = 0;
                var list = fInsideRegions != null ? fInsideRegions.GetValue(null) as IList : null;
                if (list != null)
                {
                    for (int i = list.Count - 1; i >= 0; i--)
                        if ((list[i] as UnityEngine.Object) == null) { list.RemoveAt(i); gone++; }
                    regions = list.Count;
                }
                if (was == want && gone == 0) return false;
                if (was != want && regions <= 0) DarknessRegion.SetDarknessLevel(want);
                Logger.LogInfo("Darkness: " + where + ": the screen was at darkness " + was + ", the room is " + want
                    + (was != want ? (regions <= 0 ? "; set to the room's" : "; left: the hero is inside " + regions + " darkness region(s)") : "")
                    + "; darkness regions the game still remembered from rooms that are gone: " + gone
                    + "; vignette state '" + hero.vignetteFSM.ActiveStateName + "'");
                return was != want;
            }
            catch (Exception e) { Logger.LogWarning("Darkness: check failed: " + e.Message); return false; }
        }

        // ---- падение из комнаты мода (0.0.62) ----
        // Стены комнат можно отодвинуть или убрать: упавшая героиня
        // появляется у скамейки. Без стен героиня может уйти или упасть за край комнаты.
        // Как только она ниже рамки камеры комнаты (или далеко сбоку от неё), экран гаснет и комната загружается
        // заново с героиней у скамейки (обычный переход мода, ~0,35 с). Урона нет. Если скамейки в комнате нет — у входа.
        const float FallBelow = 2f;     // на столько ниже нижнего края рамки камеры
        const float FallAside = 8f;     // на столько сбоку от рамки
        bool fallRescue;
        BepInEx.Configuration.ConfigEntry<bool> cfgFallRescue;

        void InitFallRescue()
        {
            cfgFallRescue = Config.Bind("Rooms", "FallRescue", true,
                "Если Хорнет упала или ушла за край комнаты мода, вернуть её к скамейке этой комнаты (без урона). "
                + "true (по умолчанию): возвращать. false: не трогать (тогда комнате нужны стены и пол без дыр)");
        }

        void FallTick()
        {
            if (!inRoom || !roomReady || fallRescue || busy || returning || !hasCamBounds) return;
            if (cfgFallRescue == null || !cfgFallRescue.Value) return;
            var hero = HeroController.SilentInstance; var gm = GameManager.SilentInstance;
            if (hero == null || gm == null || gm.IsInSceneTransition || gm.GameState != GlobalEnums.GameState.PLAYING) return;
            if (!roomScene.IsValid() || !roomScene.isLoaded) return;
            var p = hero.transform.position;
            if (!FellOut(p.x, p.y, camBounds)) return;
            StartCoroutine(FallRescue(roomScene.name, p));
        }

        internal static bool FellOut(float x, float y, Rect room)
        {
            return y < room.yMin - FallBelow || x < room.xMin - FallAside || x > room.xMax + FallAside;
        }

        IEnumerator FallRescue(string sceneName, Vector3 from)
        {
            fallRescue = true; busy = true;
            string spawn = hasBench ? "At_Bench" : null;
            Logger.LogInfo("Fall: the hero left the room " + sceneName + " at " + (from - Offset).x.ToString("0.0") + ", " + (from - Offset).y.ToString("0.0")
                + " (camera frame " + (camBounds.xMin - Offset.x).ToString("0") + ".." + (camBounds.xMax - Offset.x).ToString("0") + ", bottom " + (camBounds.yMin - Offset.y).ToString("0")
                + "); back to " + (hasBench ? "the bench" : "the entry"));
            float t0 = Time.realtimeSinceStartup;
            yield return FadeTo(1f, 0.1f);
            int menu = menuTicket;
            yield return StartCoroutine(GoRoom(sceneName, spawn));
            if (menu != menuTicket) yield break;
            if (!loadOk)
            {
                Logger.LogError("Fall: the room " + sceneName + " did not load again, leaving the mod");
                fallRescue = false; busy = false;
                yield return StartCoroutine(Leave());
                yield break;
            }
            yield return null;
            yield return FadeTo(0f, 0.1f);
            var hero = HeroController.SilentInstance;
            Logger.LogInfo("Fall: back in " + sceneName + " in " + (Time.realtimeSinceStartup - t0).ToString("0.0") + " s, hero at "
                + (hero != null ? (hero.transform.position - Offset).ToString() : "?"));
            fallRescue = false; busy = false;
        }
    }
}
