// ============================================================================
//  AfterDeath.cs: что происходит, пока босс умирает, и мелочи комнат боя.
//  Что исправлено: после смерти босса ничего не ранит, в воде героиня тонет,
//  с боссов падают предметы, на Шакре каждый раз надпись «Мрачная топь», у второго капитана камера внизу.
//  Что менять: CarefulDeath (боссы, чья смерть не бьёт по героине), WaterWait и WaterLimit (Топекрыл в воде).
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using GlobalEnums;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        // Смерть второго капитана идёт несколько секунд со взрывами, и удар по Хорнет в это время давал софтлок.
        // Здесь его удары, как и раньше, не проходят, а вода и шипы работают.
        static readonly HashSet<string> CarefulDeath = new HashSet<string> { "Captain Blueblood" };

        void InitAfterDeath()
        {
            var h = new Harmony("sova.symphony.afterdeath");
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            GuardFight(h, typeof(HeroController).GetMethod("CanTakeDamage", all), null, nameof(CanTakeDamagePostfix));
            GuardFight(h, typeof(HeroController).GetMethod("CanTakeDamageIgnoreInvul", all), null, nameof(CanTakeDamagePostfix));
            GuardFight(h, typeof(HeroController).GetMethod("TakeDamage", all), nameof(TakeDamagePrefix), null);
            GuardFight(h, typeof(HealthManager).GetMethod("SpawnItemDrop", all), nameof(NoDropPrefix), null);
            GuardFight(h, typeof(GameManager).GetMethod("CanPickupsExist", all), null, nameof(NoPickupsPostfix));
            GuardFight(h, typeof(AreaTitleController).GetMethod("Play", all), nameof(NoAreaTitlePrefix), null);
            InitMaggotWater();   // MaggotWater.cs
        }

        void GuardFight(Harmony h, MethodInfo m, string prefix, string postfix)
        {
            if (m == null) { Logger.LogWarning("Fights: the game has no method for " + (prefix ?? postfix) + ", this rule is off"); return; }
            try
            {
                h.Patch(m, prefix == null ? null : new HarmonyMethod(typeof(Plugin), prefix),
                    postfix == null ? null : new HarmonyMethod(typeof(Plugin), postfix));
            }
            catch (Exception e) { Logger.LogError("Fights: " + (prefix ?? postfix) + " was not installed: " + e.Message); }
        }

        static bool InFight { get { return !ReferenceEquals(self, null) && self.currentFight != null; } }

        // ---------- урон ----------
        // Мод уже уводит героиню после победы: ничто её не ранит
        public static void CanTakeDamagePostfix(ref bool __result) { if (safeAfterWin) __result = false; }

        public static bool TakeDamagePrefix(HazardType hazardType)
        {
            if (safeAfterWin) return false;
            return !(InFight && deadSince >= 0f && CarefulDeath.Contains(self.currentFight.Name)
                && (hazardType == HazardType.ENEMY || hazardType == HazardType.EXPLOSION || hazardType == HazardType.NON_HAZARD));
        }

        // Героиня в этот миг упала в лаву или на шипы: даём игре вернуть её на место, иначе уход столкнётся с возвратом
        IEnumerator HazardEnds()
        {
            float waited = 0f;
            while (waited < 4f)
            {
                var hero = HeroController.SilentInstance;
                if (hero == null || !(hero.cState.hazardDeath || hero.cState.hazardRespawning)) break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (waited > 0f) Logger.LogInfo("Fight: waited " + waited.ToString("0.0") + " s for the hero to come back from a hazard");
        }

        // ---------- Топекрыл ----------
        // Победу объявляет приземление его тела, а в воде оно не приземляется: мод ждал запасные 15 секунд.
        // Игра сама отмечает в сейве, что тело упало в воду. Второй срок на случай, если отметки не будет.
        const float WaterWait = 1.6f, WaterLimit = 8f;
        static float waterSince = -1f;

        bool DiesInWater(float dead)
        {
            if (currentFight.Name != "Moorwing") return false;
            var pd = PlayerData.instance;
            if (pd == null || !pd.VampireGnatCorpseInWater) waterSince = -1f;
            else if (waterSince < 0f) waterSince = Time.time;
            bool go = (waterSince >= 0f && Time.time - waterSince >= WaterWait) || dead >= WaterLimit;
            if (go) Logger.LogInfo("Fight: Moorwing's body " + (waterSince >= 0f ? "is in the water" : "did not land") + ", leaving");
            return go;
        }

        // ---------- предметы и название места ----------
        // Предметы, которые в игре выпадают с боссов (сувенир, личинка), в бою мода не нужны: сейв после боя всё равно возвращается
        public static bool NoDropPrefix() { return !InFight; }
        public static void NoPickupsPostfix(ref bool __result) { if (InFight) __result = false; }

        // Название места («Мрачная топь» на Шакре): игра считает, что героиня здесь впервые, и показывает его каждый бой
        public static bool NoAreaTitlePrefix() { return !InFight; }

        // ---------- второй капитан ----------
        // Пока вода поднимается, камеру держит сама вода (Cam Controller) и отпускает, когда героиня добежала до верха острова
        // (END FREE CAM). У нас героиня уже стоит там, и сигнал приходит раньше воды: камера оставалась внизу, а вода поднималась
        // медленно. Ждём воду и повторяем сигнал.
        static void CaptainOcean() { self.StartCoroutine(self.CaptainOceanSignal(self.currentFight)); }

        IEnumerator CaptainOceanSignal(Fight f)
        {
            PlayMakerFSM cam = null;
            for (float t = 0f; t < 10f && cam == null; t += 0.25f)
            {
                yield return new WaitForSeconds(0.25f);
                if (currentFight != f) yield break;
                foreach (var m in UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
                    if (m != null && m.name == "Cam Controller" && m.FsmName == "Camera Control") { cam = m; break; }
            }
            if (cam == null) { Logger.LogWarning("Fight: the captain's ocean did not rise, the camera is left to the game"); yield break; }
            yield return new WaitForSeconds(0.3f);
            if (currentFight != f) yield break;
            EventRegister.SendEvent("END FREE CAM");
            yield return null;
            if (currentFight != f || cam == null) yield break;
            if (cam.ActiveStateName != "End Free Mode") cam.SendEvent("END FREE CAM");
            Logger.LogInfo("Fight: the captain's ocean is up, the camera is free (" + cam.ActiveStateName + ")");
        }
    }

    public partial class Plugin
    {
        // Крик Ллейс на старте (0.9.15): героиня стоит до «Begin Battle», там управление возвращает сама игра. Если вступление
        // встанет, через 8 с управление возвращаем мы. Проверка каждый кадр: конец входа в комнату может вернуть управление раньше.
        internal static void HoldHeroForLace(Fsm intro) { self.StartCoroutine(HoldHeroUntilBattle(intro, self.currentFight)); }

        static System.Collections.IEnumerator HoldHeroUntilBattle(Fsm intro, Fight f)
        {
            self.Logger.LogInfo("Fight: Lost Lace appears, the hero is held until 'Begin Battle'");
            for (float t = 0f; t < 8f; t += Time.deltaTime)
            {
                var hero = HeroController.SilentInstance;
                if (hero == null || hero.cState.dead || self.currentFight != f) yield break;
                if (intro.ActiveStateName == "Begin Battle") { self.Logger.LogInfo("Fight: Lost Lace begins, the hero was held for " + t.ToString("0.0") + " s"); yield break; }
                if (!hero.controlReqlinquished) hero.RelinquishControl();
                yield return null;
            }
            self.Logger.LogWarning("Fight: Lost Lace's intro is stuck in '" + intro.ActiveStateName + "', the hero is released by the mod");
            if (HeroController.SilentInstance == null || self.currentFight != f) yield break;
            HeroController.SilentInstance.RegainControl();
            HeroController.SilentInstance.StartAnimationControl();
        }
    }
}
