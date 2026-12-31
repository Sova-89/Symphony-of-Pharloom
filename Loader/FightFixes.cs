// Symphony of Pharloom: общие правки боёв.
//   1. Концентрация Охотницы переходит из боя в бой пантеона.
//   2. Вход в комнату-воспоминание (боссы грёз) больше не лечит.
//   3. Лейс из Глубоких доков начинает бой, даже если её ударили до сигнала старта.
//   4. Камера арены Гурра; проверка камеры в начале каждого боя.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using HutongGames.PlayMaker;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        // ---------- концентрация Охотницы ----------
        // Игра хранит её в HeroController.hunterUpgState и обнуляет в ResetAllCrestState. Между боями это делают MaxHealth
        // (возврат сейва) и событие TOOL EQUIPS CHANGED (SyncHud). Запоминаем счётчик до них и возвращаем после.
        static readonly FieldInfo fHunterState = typeof(HeroController).GetField("hunterUpgState", BindingFlags.Instance | BindingFlags.NonPublic);
        int focusHits;
        string focusCrest;

        void FocusTake()
        {
            FocusForget();
            var hero = HeroController.instance;
            var pd = PlayerData.instance;
            if (hero == null || pd == null) return;
            focusHits = hero.HunterUpgState.CurrentMeterHits;
            focusCrest = pd.CurrentCrestID;
        }

        void FocusForget() { focusHits = 0; focusCrest = null; }

        // last: герой уже в комнате следующего боя, дальше счётчик ведёт сама игра
        void FocusGiveBack(bool last)
        {
            int hits = focusHits;
            string crest = focusCrest;
            if (last) FocusForget();
            if (hits <= 0 || seq == null) return;
            try
            {
                var hero = HeroController.instance;
                var pd = PlayerData.instance;
                if (hero == null || pd == null || fHunterState == null || pd.CurrentCrestID != crest) return;
                var state = hero.HunterUpgState;
                if (state.CurrentMeterHits >= hits) return;
                state.CurrentMeterHits = hits;
                fHunterState.SetValue(hero, state);
                Logger.LogInfo("Pantheon: the Hunter's focus carried over, " + hits + " hits");
            }
            catch (Exception e) { Logger.LogWarning("Pantheon: the Hunter's focus was not carried over: " + e.Message); }
        }

        // ---------- боссы грёз ----------
        // При входе в зону воспоминаний GameManager.EnteredNewMapZone зовёт HeroController.MaxHealthKeepBlue: полное лечение.
        // В этих боях мода лечение пропускаем, остальное (запись состояния до воспоминания) игра делает как раньше.
        static readonly HashSet<string> NoDreamHeal = new HashSet<string> {
            "Nyleth", "Crust King Khann", "Skarrsinger Karmelita", "Clover Dancers", "Palestag",
        };
        static bool enteringZone;

        void InitDreamHeal()
        {
            try
            {
                var zone = AccessTools.Method(typeof(GameManager), "EnteredNewMapZone");
                var heal = AccessTools.Method(typeof(HeroController), "MaxHealthKeepBlue");
                if (zone == null || heal == null) { Logger.LogWarning("Fights: the memory heal was not found, dream bosses still heal on entry"); return; }
                var h = new Harmony("sova.symphony.dreamheal");
                h.Patch(zone, prefix: new HarmonyMethod(typeof(Plugin), nameof(ZoneEnterPrefix)),
                    finalizer: new HarmonyMethod(typeof(Plugin), nameof(ZoneEnterFinalizer)));
                h.Patch(heal, prefix: new HarmonyMethod(typeof(Plugin), nameof(NoDreamHealPrefix)));
            }
            catch (Exception e) { Logger.LogError("Fights: the memory heal was not switched off: " + e.Message); }
        }

        public static void ZoneEnterPrefix() { enteringZone = true; }
        public static void ZoneEnterFinalizer() { enteringZone = false; }

        public static bool NoDreamHealPrefix()
        {
            if (!enteringZone || ReferenceEquals(self, null) || self.currentFight == null || !NoDreamHeal.Contains(self.currentFight.Name)) return true;
            self.Logger.LogInfo("Fight: the heal of the memory room is skipped (" + self.currentFight.Name + "), health " + PlayerData.instance.health);
            return false;
        }

        // ---------- камера ----------
        // Гурр: зону камеры арены (CamLock B, центр 170..174,5) включает вступление Boss Scene, а оно ждёт входа героя
        // в зону, где герой мода уже стоит. Без неё камера у левой стены уходит за арену.
        static void GurrCamera()
        {
            var boss = GameObject.Find("Boss Scene");
            var cam = boss != null ? boss.transform.Find("CamLock B") : null;
            if (cam == null) { self.Logger.LogWarning("Fight: Gurr's camera area was not found"); return; }
            cam.gameObject.SetActive(true);
        }

        // Через 2,5 с после старта: где камера и какая зона её держит. По этой строке видно причину, если камера стоит не там.
        IEnumerator CameraCheck(Fight f)
        {
            yield return new WaitForSeconds(2.5f);
            if (currentFight != f) yield break;
            try
            {
                var gc = GameCameras.SilentInstance;
                var hero = HeroController.SilentInstance;
                if (gc == null || gc.cameraController == null || hero == null) yield break;
                var cc = gc.cameraController;
                var area = cc.CurrentLockArea;
                Vector2 c = cc.transform.position, h = hero.transform.position;
                Vector2 shift = cc.transform.parent != null ? (Vector2)cc.transform.parent.position : Vector2.zero;
                Logger.LogInfo("Camera: " + f.Name + ": at " + c + ", hero " + h + ", mode " + cc.mode + "/" + gc.cameraTarget.mode
                    + ", parent " + shift + ", fov " + ForceCameraAspect.CurrentMainCamFov.ToString("0.#") + ", area "
                    + (area != null ? area.name + " x " + area.cameraXMin + ".." + area.cameraXMax + " y " + area.cameraYMin + ".." + area.cameraYMax + " priority " + area.priority : "none"));
            }
            catch (Exception e) { Logger.LogWarning("Camera: check failed: " + e.Message); }
        }

        // ---------- босс не вышел (софтлок Raging Conchfly) ----------
        // Битву (BattleScene) может начать сама игра, как только героиня вбежала в зону: раньше нашего сигнала. Волна шлёт боссу
        // BATTLE START один раз, а он ещё ждёт сигнал в Init и событие пропускает. Второй StartBattle ничего не делает (started),
        // и босс навсегда остаётся в Dormant. Если битва идёт, а босс всё ещё спит, будим его тем же событием.
        internal static IEnumerator WakeIfAsleep(Fsm fsm, BattleScene battle, string asleep)
        {
            var f = self.currentFight;
            var started = AccessTools.Field(typeof(BattleScene), "started");
            if (started == null) yield break;
            float slept = 0f, idle = 0f;
            while (self.currentFight == f && battle != null && fsm.FsmComponent != null)
            {
                yield return null;
                if (fsm.ActiveStateName != asleep) yield break;
                if (!(bool)started.GetValue(battle))
                {
                    // героиня на арене, а битву не начал никто: ни зона игры, ни зона мода
                    if (!heroArrived || idle < 0f) continue;
                    idle += Time.deltaTime;
                    if (idle < 3f) continue;
                    idle = -1f;
                    self.Logger.LogWarning("Fight: nobody has started the battle in 3 s, starting it (" + f.Name + ")");
                    battle.StartBattle();
                    continue;
                }
                slept += Time.deltaTime;
                float delay = battle.waves.Count > 0 && battle.waves[0] != null ? battle.waves[0].startDelay : 0f;
                if (slept < delay + 0.5f) continue;
                self.Logger.LogWarning("Fight: the battle has started but the boss still sleeps, waking it (" + f.Name + ")");
                fsm.FsmComponent.SendEvent("BATTLE START");
                yield return null;
                if (fsm.ActiveStateName == asleep) self.Logger.LogWarning("Fight: the boss did not wake up (" + f.Name + ")");
                yield break;
            }
        }

        IEnumerator BossStatesLater(Fight f)
        {
            yield return new WaitForSeconds(12f);
            if (currentFight != f || leaving) yield break;
            Logger.LogInfo("Fight: 12 s in, " + f.Name + ", bosses found " + bossHms.Count + BossStatesNote());
        }
    }

    static partial class Gop
    {
        // Лейс ждёт в Dormant. Удар по ней до сигнала старта уводит её в Block Voice -> Dormant Block -> Dormant Blocked Idle,
        // а эти состояния сигнала мода не знали: он терялся, и она парировала без конца. Теперь он начинает бой и оттуда.
        static void LaceStartsFromBlock(Fsm fsm)
        {
            var start = fsm.GetState("Scene Start");
            foreach (var name in new[] { "Block Voice", "Dormant Block", "Dormant Blocked Idle" })
            {
                var s = fsm.GetState(name);
                var list = new List<FsmTransition>(s.Transitions);
                list.Add(new FsmTransition { FsmEvent = FsmEvent.GetFsmEvent(StartEvent), ToState = start.Name, ToFsmState = start });
                s.Transitions = list.ToArray();
            }
        }
    }
}
