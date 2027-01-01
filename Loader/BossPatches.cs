// BossPatches.cs: правки отдельных боссов. Ключ словаря Machines: «бой|объект|FSM».
// Правка выполняется один раз, когда игра создаёт этот FSM в комнате текущего боя.
// Общий сигнал старта: событие StartEvent рассылается всем FSM, когда герой прибыл в комнату.
using System;
using System.Collections.Generic;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const string StartEvent = "SYM FIGHT START";

        static readonly Dictionary<string, Action<PlayMakerFSM>> Machines =
            new Dictionary<string, Action<PlayMakerFSM>>
            {
                { "Moss Mother|Mossbone Mother|Control", PatchMossMother },
                { "Moss Mother|Moss Vine Cluster|Control", f => f.gameObject.SetActive(false) },
                { "Moss Mother|Moss Vine Cluster (1)|Control", f => f.gameObject.SetActive(false) },

                { "Trobbio|Grand Stage Scene|Control", PatchGrandStage },
                { "Tormented Trobbio|Grand Stage Scene|Control", PatchGrandStage },
                { "Trobbio|Trobbio|Control", PatchTrobbio },

                { "The Unravelled|Boss Scene|Control", PatchUnravelledScene },
                { "The Unravelled|Conductor Boss|Control", PatchUnravelled },
                { "The Unravelled|Pipe_Vent_Hatch|Open At Battle End", f => NoExit(St(f, "State 3")) },

                { "Fourth Chorus|Boss Scene|Control", PatchFarFieldsScene },
                { "Savage Beastfly (Far Fields)|Boss Scene|Control", PatchFarFieldsScene },
                { "Fourth Chorus|song_golem|Control", PatchFourthChorus },
                { "Fourth Chorus|SG_head|Phase Control", PatchFourthChorusHead },

                // DLC Sea of Sorrow
                { "Abersham the Insatiable|Bay Gull Huge|Control", PatchBayGull },
                { "Dreadclaw|Bay Pirate Hulk Kelp Variant|Control", PatchKelpHulk },
                { "Dreadclaw|Inspect Region|Control", PatchKelpInspect },
                { "Plasmidia|Boss Scene|Intro Sequence", PatchAngelIntro },
                { "Plasmidia|Blue Angel|Control", PatchAngel },
                { "Plasmalax|Boss Scene|Control", PatchWhaleScene },
                { "Plasmalax|Head|Control", PatchWhaleHead },
                { "Captain Blueblood|Final Intro NPC|Control", PatchCaptainIntro },
                { "Captain Blueblood|Bay Pirate Boss|Control", PatchCaptain },
                { "Captain Blueblood (Bay)|Bay Pirate Boss|Control", PatchCaptainBay },
                { "Summoned Saviour|Abyss Mass|Control", PatchSaviour },
                { "Summoned Saviour|Steel Servant Scene|Control", PatchSaviourScene },
                // останки боссов (появляются в момент смерти): по ним мод узнаёт, что смерть доиграна
                { "Abersham the Insatiable|Corpse Bay Gull Huge New(Clone)|Death", PatchCorpseBlow },
                { "Dreadclaw|Corpse Bay Pirate Hulk Kelp(Clone)|Death", PatchCorpseBlow },
                { "Plasmidia|Corpse Blue Angel(Clone)|Death", PatchCorpseBlow },
            };

        // Бои, где победу мод видит по здоровью босса, а уходит после финала его сценария смерти (DeathEndsAt).
        // У остальных боёв о победе сообщает правка из GoP, и ждёт смерть она сама.
        static readonly HashSet<string> DeathScripted = new HashSet<string>
        {
            "Trobbio", "The Unravelled", "Fourth Chorus",
            "Abersham the Insatiable", "Dreadclaw", "Plasmidia", "Plasmalax", "Captain Blueblood", "Captain Blueblood (Bay)",
            "Summoned Saviour",
        };

        // Что сделать с комнатой сразу после загрузки (до прибытия героя)
        static readonly Dictionary<string, Action<Scene>> SceneSetup =
            new Dictionary<string, Action<Scene>>
            {
                // вход висит над лавой: под героя ставится временная опора
                { "Fourth Chorus", s => TempPlat(s, 76.89f, 4.9f) },
                { "Savage Beastfly (Far Fields)", s => TempPlat(s, 76.89f, 4.9f) },
                { "Crust King Khann", s => TempPlat(s, 54.93f, 548.7f) },
                // невидимые стены, чтобы не сбежать с арены; держат только героиню, капитан проходит насквозь (слева до уступа за водой, справа на палубе лодки; камера в комнате по x не зажата)
                { "Captain Blueblood (Bay)", s => { Wall(s, "Symphony Arena Wall L", 81.85f, 15f, HeroWall); Wall(s, "Symphony Arena Wall R", 167.92f, 15f, HeroWall); } },
                // вход в арену: каменная дверь (x 41.1..44.6) падает только через полсекунды, до неё успевали убежать. Стена стоит с загрузки
                { "Summoned Saviour", s => Wall(s, "Symphony Arena Wall R", 41.7f, 10f, HeroWall) },
                // упал со столба — урон и назад на арену (арена: CamLock Boss x 95.5..121.3, пол ≈ 174.3)
                { "Abersham the Insatiable", s => HazardFloor(s, "Symphony Fall Hazard", 108.4f, 162.92f, 120f) },
            };

        // Что сделать, когда герой прибыл
        static readonly Dictionary<string, Action> Arrived =
            new Dictionary<string, Action>
            {
                { "Fourth Chorus", () => { RemoveTempPlat(); SetHazardRespawn(80.32f, 8.49f); } },
                { "Savage Beastfly (Far Fields)", () => { RemoveTempPlat(); SetHazardRespawn(80.32f, 8.49f); } },
                { "Crust King Khann", RemoveTempPlat },
                // GoP после входа в Cradle_03 сам шлёт этот сигнал: зона вызова (правка SilkBossChallengeControl) ждёт именно его
                { "Grand Mother Silk", () => PlayMakerFSM.BroadcastEvent("START CHALLENGE MOD") },
                // DLC: битва начинается сама, идти к её зоне старта не нужно
                { "Dreadclaw", StartKelpBattle },
                { "Captain Blueblood (Bay)", StartCaptainBayBattle },
                { "Abersham the Insatiable", () => SetHazardRespawn(101.0f, 175.56f) },   // куда вернёт падение
                { "Coral Tower Battle", WatchCoralTowerBattle },
                { "Summoned Saviour", SummonSaviour },
                { "Captain Blueblood", CaptainOcean },   // камера и океан (AfterDeath.cs)
                { "Gurr the Outcast", GurrCamera },   // зона камеры арены (FightFixes.cs)
            };

        // ---------- Trobbio (Library_13) ----------
        // Сцена: какой Троббио выйдет, решает FSM сцены по акту. Ведём его к готовому бою.
        static void PatchGrandStage(PlayMakerFSM f)
        {
            var act2 = St(f, "Act 2"); var act3 = St(f, "Act 3");
            var ready = St(f, "Trobbio Ready"); var ready2 = St(f, "Trobbio Ready 2");
            To(act2, 1, ready);
            To(act3, 1, ready2);
            To(act3, 2, ready2);
            NoExit(ready2);
        }

        static void PatchTrobbio(PlayMakerFSM f)
        {
            var init = St(f, "Init"); var waitRefight = St(f, "Wait Refight"); var startPause = St(f, "Start Pause");
            var quick1 = St(f, "Quick Entrance 1"); var quick2 = St(f, "Quick Entrance 2"); var quick3 = St(f, "Quick Entrance 3");
            var deathPose = St(f, "Death Pose"); var final1 = St(f, "Final Pose 1"); var final2 = St(f, "Final Pose 2");
            var collapse = St(f, "Collapse");
            // короткий выход на сцену
            WaitTime(quick1, 0, 0f); WaitTime(quick2, 3, 0.1f); WaitTime(quick3, 2, 0.1f);
            WaitTime(St(f, "Final Fireworks"), 1, 0.5f);
            To(St(f, "State"), 0, waitRefight);
            To(startPause, 0, quick1);
            To(deathPose, 0, final1);
            Append(deathPose, new FsmCall { Run = () => f.SendEvent("END") });
            RemoveAt(startPause, 0);
            RemoveAt(final1, 8);
            RemoveAt(final2, 1);
            NoExit(collapse);
            DeathEndsAt(collapse);   // поклон, фейерверк, падение: смерть доиграна
            // ждёт нашего сигнала, потом выходит
            OnEvent(waitRefight, StartEvent, startPause);
            Append(init, HpCall(f, 1200, ("P2 HP", 500)));
        }

        // ---------- The Unravelled (Ward_02) ----------
        static void PatchUnravelledScene(PlayMakerFSM f)
        {
            var encStart = St(f, "Encountered Start"); var arenaStart = St(f, "Arena Start");
            var posSuck = St(f, "Pos Suck Spears Pause"); var p3Shake = St(f, "P3 Shake");
            var headAntic = St(f, "Headpiece Antic"); var headPause = St(f, "Headpiece Pause");
            var twin = St(f, "Twin Slammers"); var slamSlash = St(f, "Slammer, Slasher");
            var enemyEnd = St(f, "Enemy Phase End Pause"); var headSuck = St(f, "Headpiece Suck");
            var deathExplode = St(f, "Death Explode");
            WaitTime(arenaStart, 4, 0f);
            WaitTime(encStart, 1, 0f);
            WaitTime(St(f, "P3 Shake 2"), 2, 0.1f);
            WaitTime(St(f, "Suck Spears"), 1, 0.1f);
            WaitTime(p3Shake, 3, 0.01f);
            Disable(headAntic, 3);
            Disable(headPause, 0);
            Disable(headSuck, 0);
            Cast<Translate>(headSuck, 3).y = -1000f;
            Disable(twin, 0);
            Cast<SendEventByName>(twin, 1).delay = 0f;
            Cast<SendEventByName>(twin, 2).delay = 0.5f;
            WaitTime(St(f, "Spear Suck Pause"), 0, 0f);
            Disable(posSuck, 0);
            Disable(slamSlash, 1);
            Cast<SendEventByName>(slamSlash, 2).delay = 0f;
            Cast<SendEventByName>(slamSlash, 3).delay = 1f;
            Disable(enemyEnd, 0);
            Append(headAntic, ShortWait());
            Append(headSuck, ShortWait());
            To(arenaStart, 0, encStart);
            To(encStart, 0, p3Shake);
            NoExit(deathExplode);
        }

        static void PatchUnravelled(PlayMakerFSM f)
        {
            var init = St(f, "Init"); var die = St(f, "Die"); var deathBlow = St(f, "Death Blow");
            var introRoar = St(f, "Intro Roar");
            WaitTime(introRoar, 2, 0.1f);
            WaitTime(St(f, "Tele Antic Intro"), 3, 0f);
            To(die, 0, deathBlow);
            Disable(deathBlow, 9);
            DeathEndsAt(deathBlow);
            InsertAt(init, init.Actions.Length - 1, HpCall(f, 1000, ("P2 HP", 750), ("P3 HP", 400)));
            QuickRoar(introRoar);
        }

        // ---------- Fourth Chorus и вторая Зверомуха (Bone_East_08) ----------
        static void PatchFarFieldsScene(PlayMakerFSM f)
        {
            bool beastfly = self.currentFight.Name == "Savage Beastfly (Far Fields)";
            var init = St(f, "Init"); var remeet1 = St(f, "Remeet 1"); var remeet2 = St(f, "Remeet 2");
            var remeetReady = St(f, "Remeet Ready"); var beastflyState = St(f, "Beastfly?");
            if (beastfly)
                foreach (Transform t in f.gameObject.transform)
                    if (t.name == "Lava Plats" || t.name == "Pre Activation Floor" || t.name == "Battle End Floor")
                        t.gameObject.SetActive(false);
            WaitTime(remeet1, 7, 0.01f);
            WaitTime(remeet2, 2, 0f);
            if (remeetReady.Transitions.Length == 0) throw new InvalidOperationException("Remeet Ready has no transitions");
            remeetReady.Transitions[0].FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            Disable(init, 16); Disable(init, 18); Disable(init, 19);
            Disable(beastflyState, 0); Disable(beastflyState, 1);
            Append(init, new FsmCall { Run = () => f.SendEvent("REMEET READY") });
            InsertAt(init, 17, new FsmCall
            {
                Run = () =>
                {
                    HideFsmObject(f, "Big Drop Bomb");
                    HideFsmObject(f, "Big Drop Bomb Return");
                    if (beastfly) f.SendEvent("DEFEATED");
                }
            });
            NoExit(beastflyState);
            if (beastfly) { To(init, 0, beastflyState); To(init, 1, beastflyState); To(init, 2, beastflyState); }
            // невидимые стены по краям арены
            Wall(f.gameObject.scene, "SYM_Wall1", 66.4712f, 8.5f);
            Wall(f.gameObject.scene, "SYM_Wall2", 96.0651f, 8.5f);
        }

        static void PatchFourthChorus(PlayMakerFSM f)
        {
            var remeet = St(f, "Remeet Roar"); var roar = St(f, "Roar No Clamp");
            var deathAnim = St(f, "Death Anim"); var explode = St(f, "Explode"); var deathLand = St(f, "Death Land");
            WaitTime(roar, 11, 0.1f);
            WaitTime(St(f, "Roar Clamp"), 11, 0.1f);
            Disable(explode, 8);
            NoExit(deathLand);
            DeathEndsAt(deathLand, 0.7f);
            To(St(f, "Init"), 0, remeet);
            To(remeet, 0, roar);
            To(deathAnim, 0, explode);
            QuickRoar(roar);
        }

        // Голова хора: одно здоровье на весь бой и пороги трёх смен фаз
        static void PatchFourthChorusHead(PlayMakerFSM f)
        {
            var c1 = Cast<CompareHP>(St(f, "HP Check 1"), 0);
            var c2 = Cast<CompareHP>(St(f, "HP Check 2"), 0);
            var c3 = Cast<CompareHP>(St(f, "HP Check 3"), 0);
            InsertAt(St(f, "Init"), 0, new FsmCall
            {
                Run = () =>
                {
                    var hm = f.gameObject.GetComponent<HealthManager>();
                    if (hm != null) hm.hp = 1000;
                    c1.integer2 = 750; c2.integer2 = 500; c3.integer2 = 250;
                }
            });
        }

        // ---------- DLC: Abersham the Insatiable (Bay_Island_Pillars, объект Bay Gull Huge) ----------
        // В игре: Rest (спит в гнезде) -> WAKE, когда герой подошёл -> Wake Antic -> Wake (0,75 с) -> Roar Antic
        // -> Roar (2 с, заставка с именем) -> Battle Start. У нас просыпается по сигналу старта, паузы короткие.
        // Действия ищутся по типу, а не по номеру: с обновлениями игры номера сдвигаются.
        static void PatchBayGull(PlayMakerFSM f)
        {
            var rest = St(f, "Rest"); var wakeAntic = St(f, "Wake Antic"); var wake = St(f, "Wake"); var roar = St(f, "Roar");
            AlsoOn(rest, StartEvent, wakeAntic);
            First<Wait>(wake).time = 0.1f;
            First<Wait>(roar).time = 0.1f;
            QuickRoar(roar);
        }

        // ---------- DLC: Dreadclaw (Bay_Cave_11, объект Bay Pirate Hulk Kelp Variant) ----------
        // В игре это арена из четырёх волн (BattleScene: Wave 1, Wave 2, Wave 2a, Wave Final). Босс стоит в последней
        // и до неё лежит в водорослях (Kelp Rest). Волна шлёт ему BATTLE START: Wake Antic (1 с) -> Wake -> Wake Roar
        // (2 с, заставка с именем) -> бой. У нас остаётся только волна босса, битва начинается по приходу героя,
        // паузы короткие. Данные: запись боя в обычной игре.
        static BattleScene kelpBattle;

        static void PatchKelpHulk(PlayMakerFSM f)
        {
            KelpHulkFsm(f);
            var wave = f.GetComponentInParent<BattleWave>(true);
            var battle = f.GetComponentInParent<BattleScene>(true);
            if (wave == null || battle == null) throw new InvalidOperationException("the boss is not inside a battle wave");
            OnlyWave(battle, wave);
            kelpBattle = battle;
        }

        // Часть правки, которая трогает только FSM (её проверяет стенд)
        static void KelpHulkFsm(PlayMakerFSM f)
        {
            St(f, "Kelp Rest");   // из этого состояния босс ждёт начала волны; нет его = правка не для этой версии игры
            var wakeAntic = St(f, "Wake Antic"); var roar = St(f, "Wake Roar");
            // 100 + 600 + 600
            PhaseAt(St(f, "Kelp Rest"), "P2 HP", 1200, "Dreadclaw");
            PhaseAt(St(f, "Kelp Rest"), "P3 HP", 600, "Dreadclaw");
            First<Wait>(wakeAntic).time = 0.1f;
            First<Wait>(roar).time = 0.1f;
            QuickRoar(roar);
        }

        // В битве остаётся одна волна: остальные выключаются вместе со своими врагами и убираются из списка
        static void OnlyWave(BattleScene battle, BattleWave keep)
        {
            if (!battle.waves.Contains(keep)) throw new InvalidOperationException("the boss wave is not in the battle's list");
            int off = 0;
            for (int i = battle.waves.Count - 1; i >= 0; i--)
            {
                var w = battle.waves[i];
                if (w == keep) continue;
                if (w != null) { w.gameObject.SetActive(false); off++; }
                battle.waves.RemoveAt(i);
            }
            keep.startDelay = 0f;
            battle.battleStartPause = 0f;
            self.Logger.LogInfo("Fight: battle '" + battle.name + "' keeps only the wave '" + keep.name + "' (" + off + " waves switched off)");
        }

        // У босса есть дочерний объект Inspect Region. По сейву он либо ждёт, что герой осмотрит спящего босса
        // (первая встреча: герой тянется к нему, это и запускает битву), либо при повторном бое сам зовёт
        // BattleScene.StartBattle из состояния Restart Battle, когда герой входит в зону Refight Range.
        // Мы идём по повторному бою (encounteredKelpPirateCrew в FightPd) и переводим его в Restart Battle сигналом старта:
        // тогда битву запускает сама игра, со своей тряской камеры и остановкой тревожного звука.
        static bool kelpByFsm;

        static void PatchKelpInspect(PlayMakerFSM f)
        {
            var wait = f.Fsm.GetState("Encountered"); var restart = f.Fsm.GetState("Restart Battle");
            if (wait == null || restart == null) throw new InvalidOperationException("no 'Encountered' or 'Restart Battle' state");
            AlsoOn(wait, StartEvent, restart);
            kelpByFsm = true;
        }

        // Перед каждым боем: забыть то, что правки запомнили в прошлом бою
        static void ResetFightState()
        {
            kelpBattle = null;
            kelpByFsm = false;
            captainBayBattle = null;
            heroArrived = false;
            musicHoldLogged = false;
            musicFree = false;
        }

        // Герой вошёл в комнату боя и игрок её видит. Ставит Arrive (Fights.cs) вместе с сигналом старта.
        internal static bool heroArrived;

        // Действие для FSM: шлёт событие, как только герой прибыл. В отличие от сигнала старта, оно не теряется,
        // если FSM вошёл в это состояние позже сигнала (арена босса бывает отдельной сценой и догружается потом),
        // и не срабатывает раньше времени, пока экран ещё чёрный.
        public class WhenHeroArrived : FsmStateAction
        {
            public Fsm fsm;
            public string sendEvent;
            public override void OnEnter() { Check(); }
            public override void OnUpdate() { Check(); }
            void Check()
            {
                if (!heroArrived) return;
                (fsm ?? Fsm).Event(FsmEvent.GetFsmEvent(sendEvent));
                Finish();
            }
        }

        // Состояние ждёт героя по зоне (Trigger2dEvent), а зона срабатывает ещё во время входа в комнату.
        // Зону выключаем, то же событие шлём сами, когда герой прибыл.
        static void StartOnArrival(PlayMakerFSM f, FsmState wait, string ev)
        {
            First<Trigger2dEvent>(wait).Enabled = false;
            InsertAt(wait, wait.Actions.Length, new WhenHeroArrived { fsm = f.Fsm, sendEvent = ev });
        }

        static void StartKelpBattle()
        {
            if (kelpByFsm) return;   // битву запустит игра по сигналу старта, второй вызов StartBattle в тот же кадр её бы задвоил
            if (kelpBattle == null)
            {
                self.Logger.LogWarning("Fight: Dreadclaw's battle was not prepared, it starts as in the game (walk into the arena)");
                return;
            }
            kelpBattle.StartBattle();
        }

        // ---------- DLC: значения сейва на время боя ----------
        // Комнаты этих боссов сами решают по сейву, какое вступление показать (первая встреча с разговором и долгой
        // сценой или короткий повторный бой) и стоит ли босс на месте. На время боя комната видит значения отсюда,
        // так же как blackThreadWorld для боссов третьего акта. После боя Session возвращает сейв как был.
        static readonly Dictionary<string, object[]> FightPd = new Dictionary<string, object[]>
        {
            { "Dreadclaw",         new object[] { "encounteredKelpPirateCrew", true } },
            { "Plasmidia",         new object[] { "encounteredBlueAngel", true, "defeatedBlueAngel", false } },
            { "Plasmalax",         new object[] { "blueWhale_encountered", true } },
            { "Raging Conchfly",   new object[] { "encounteredCoralDrillerSolo", false, "defeatedCoralDrillerSolo", false } },   // как в сейве, где бой точно идёт
            { "Moorwing",          new object[] { "VampireGnatCorpseInWater", false } },   // по нему видно, что тело упало в воду
            // сколько порций плазмия осталось в Занго (0..4). При 1..3 игра режет ему хп до 250, 500, 750, при 0 до одного: в игре
            // это число уменьшает откачка плазмия, и бой начинался с последней фазы
            { "Plasmified Zango",  new object[] { "BlueAssistantBloodCount", 4 } },
            { "Captain Blueblood", new object[] { "bayPirateBossFinalEncountered", true, "bayPirateBossDefeated_posX", 0f } },
            // условие «invasion loader» в Bay_01 (по файлу сцены bay_01.bundle)
            { "Captain Blueblood (Bay)", new object[] { "defeatedBayTownAssault", false, "UnlockedBaySubmersible", true, "completedMemory_seafarer", true } },
        };

        static void ApplyFightPd(Fight f, PlayerData pd)
        {
            object[] set;
            if (f == null || pd == null || !FightPd.TryGetValue(f.Name, out set)) return;
            var done = new List<string>();
            for (int i = 0; i + 1 < set.Length; i += 2)
            {
                string name = (string)set[i];
                try
                {
                    var fi = typeof(PlayerData).GetField(name, System.Reflection.BindingFlags.Instance
                        | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    if (fi == null) { Note2("Fight: the save has no value '" + name + "', the room will see the real save"); continue; }
                    fi.SetValue(pd, Convert.ChangeType(set[i + 1], fi.FieldType, System.Globalization.CultureInfo.InvariantCulture));
                    done.Add(name + " = " + Convert.ToString(set[i + 1], System.Globalization.CultureInfo.InvariantCulture));
                }
                catch (Exception e) { Note2("Fight: could not set '" + name + "' for the fight: " + e.Message); }
            }
            if (done.Count > 0 && LogSource != null)
                LogSource.LogInfo("Fight: save values for this fight (put back after it): " + string.Join(", ", done.ToArray()));
        }

        static void Note2(string text) { var log = LogSource; if (log != null) log.LogWarning(text); }

        // Бои, где здоровье босса падает до нуля раньше настоящей смерти (последняя фаза идёт при hp <= 0).
        // Победа считается, когда сама игра объявила босса мёртвым (HealthManager.isDead), а не по здоровью.
        static readonly HashSet<string> DiesForReal = new HashSet<string> { "Plasmidia" };

        // ---------- DLC: Plasmidia (Bay_Cave_10, объект Blue Angel) ----------
        // В игре: Boss Scene|Intro Sequence по сейву выбирает «не встречал» (босса надо выудить), «встречал» или
        // «побеждён». Мы идём по «встречал»: зона Refight Range -> Encounter Capture -> ... -> Blue Arena Fades In
        // (0,75 с) -> Cliff Breaks (уступ под героем ломается, 1 с) -> Intro Burst (5,8 с) -> Boss Entry шлёт боссу ENTER.
        // Босс: Dormant -> Enter -> Roar (3 с, заставка) -> Battle Start. При hp <= 0 босс не умирает, а идёт в
        // последнюю фазу (TK Final -> Allow Defeat), поэтому победа по isDead. Данные: запись боя в обычной игре.
        static void PatchAngelIntro(PlayMakerFSM f)
        {
            var wait = St(f, "Encountered"); var capture = St(f, "Encounter Capture");
            var fade = St(f, "Blue Arena Fades In"); var cliff = St(f, "Cliff Breaks"); var burst = St(f, "Intro Burst");
            if (!Leads(wait, "ENTER", capture)) throw new InvalidOperationException("'Encountered' does not lead to 'Encounter Capture' on ENTER");
            StartOnArrival(f, wait, "ENTER");   // зона Refight Range ловила героя ещё при входе, вступление шло под чёрным экраном
            var c = First<ConvertBoolToFloat>(fade); c.trueValue = 0.2f; c.falseValue = 0.2f;
            First<Wait>(cliff).time = 0.5f; First<WaitBool>(cliff).time = 0.5f;
            First<Wait>(burst).time = 1f; First<WaitBool>(burst).time = 1f;
            // Всплеск (объект Intro Burst, анимация blue_glow_appear_fast) в игре идёт 5,8 с, а мод ждёт 1 с: всплеск доигрывал
            // уже в бою. Ускоряем его, чтобы он кончался к выходу босса.
            var fsm = f.Fsm;
            int at = System.Array.IndexOf(burst.Actions, First<AnimatorPlay>(burst)) + 1;
            InsertAt(burst, at, new FsmCall { Run = () => { var v = fsm.GetFsmGameObject("Intro Burst"); Gop.AnimatorSpeed(v != null ? v.Value : null, 6f); } });
        }

        // ---------- Summoned Saviour (Abyss Mass) ----------
        // Смерть в FSM (по файлу сцены): ZERO HP -> Death (SetParent + включает Death Effects) и всё. Ждём эффекты.
        static void PatchSaviour(PlayMakerFSM f)
        {
            DeathEndsAt(St(f, "Death"), 2.5f);
        }

        static void PatchAngel(PlayMakerFSM f)
        {
            St(f, "Dormant");
            var roar = St(f, "Roar");
            First<Wait>(roar).time = 0.1f;
            QuickRoar(roar);
        }

        // ---------- DLC: Plasmalax (Bay_Island_Basement + Bay_Island_Basement_boss, объект Head) ----------
        // В игре: Boss Scene|Control ждёт героя в зоне Start Range -> Setup (пауза 7 с при первой встрече, 2 с при
        // повторной) -> Battle Start шлёт голове BOSS START. Голова: Dormant -> Intro Type (паузы 6 и 5 с либо 3 и 2,5 с)
        // -> First Emerge ... -> Roar (3 с, заставка) -> Battle Start. Смерть обычная: ZERO HP -> Death Hit.
        static void PatchWhaleScene(PlayMakerFSM f)
        {
            var idle = St(f, "Idle"); var setup = St(f, "Setup");
            // 0.6.1: зона Start Range запускала вступление, как только догружалась сцена босса. Герой ещё входил,
            // экран был чёрным, и босс всплывал прямо под ним раньше, чем игрок видел комнату.
            if (!Leads(idle, "ENTER", setup)) throw new InvalidOperationException("'Idle' does not lead to 'Setup' on ENTER");
            StartOnArrival(f, idle, "ENTER");
            var c = First<ConvertBoolToFloat>(setup); c.trueValue = 0.2f; c.falseValue = 0.2f;
        }

        static void PatchWhaleHead(PlayMakerFSM f)
        {
            St(f, "Dormant");
            var type = St(f, "Intro Type"); var roar = St(f, "Roar"); var pos = St(f, "First Emerge Pos");
            // В Intro Type четыре SetFloatValue: пауза 1 и пауза 2 для первой встречи, потом они же для повторной.
            // Пауза 1: на воде появляется метка, где всплывёт босс. Пауза 2: вода бурлит. Вместе 1 секунда,
            // чтобы игрок успел увидеть место (в 0.6.1 было 0,3 + 0,3 с, босс появлялся без предупреждения).
            int n = 0;
            foreach (var a in type.Actions)
            {
                var set = a as SetFloatValue;
                if (set == null) continue;
                set.floatValue = n % 2 == 0 ? 0.6f : 0.4f;
                n++;
            }
            if (n != 4) throw new InvalidOperationException("'Intro Type' has " + n + " pauses, 4 expected");
            // Первое появление игра ставит в случайной точке на расстоянии до 15 от героя, в том числе прямо под ним.
            // Сдвигаем его в сторону: от 8 до 14 правее героя (вход стоит левее середины арены).
            var shift = First<FloatAddRandom>(pos); shift.addMin = 8f; shift.addMax = 14f;
            First<Wait>(roar).time = 0.1f;
            QuickRoar(roar);
            // Смерть: Death Hit -> Death Steam (3,5 с) -> Death Explode (взрыв, босс тонет). Уходим после взрыва.
            // В игре этот взрыв ещё и запускает побег из комнаты (START ESCAPE: тряска, обвал): в бою мода он не нужен.
            var explode = St(f, "Death Explode");
            DeathEndsAt(explode);
            foreach (var a in explode.Actions)
            {
                var send = a as SendEventToRegister;
                if (send != null && send.eventName != null && send.eventName.Value == "START ESCAPE") send.Enabled = false;
            }
        }

        // ---------- DLC: Captain Blueblood (Bay_Treasure_Island, объект Bay Pirate Boss, последний бой с ним) ----------
        // В игре: Final Intro NPC|Control ловит героя в зоне Start Range (Catch Hero). При первой встрече идёт разговор,
        // при повторной (bayPirateBossFinalEncountered) сразу Encountered -> Encountered 2 -> Battle Start, тот шлёт боссу
        // BATTLE START: Final Idle -> Final Roar (2 с, заставка) -> бой. Смерть: ZERO HP -> Death Check -> DIE, только
        // если босс стоит на арене (X от 277,29 до 305,61), иначе игра возвращает ему 5 hp. Через 6 с после смерти
        // появляется NPC, разговор с которым запускает концовку DLC: мод уходит раньше.
        static void PatchCaptainIntro(PlayMakerFSM f)
        {
            St(f, "Encountered");
            var catchHero = St(f, "Catch Hero");
            AlsoOn(St(f, "Idle"), StartEvent, catchHero);
            // Объект включается самим боссом и до Idle ждёт в «Wait for position», пока герой войдёт в комнату.
            // Сигнал старта может прийти ещё в этом состоянии, а зона Start Range героя, который уже стоит в ней, не заметит.
            AlsoOn(St(f, "Wait for position"), StartEvent, catchHero);
        }

        // Хп босса из таблицы боёв (Bosses.cs)
        static int HpOf(string fight)
        {
            foreach (var x in Fights) if (x.Name == fight) return x.Hp;
            throw new InvalidOperationException("no fight '" + fight + "'");
        }

        // Порог фазы: игра считает его долей от полного хп (MultiplyIntByFloat кладёт результат в переменную variable).
        // Ставим такую долю, чтобы фаза началась ровно на left оставшегося хп; полединицы — запас на округление вниз.
        internal static void PhaseAt(FsmState s, string variable, int left, string fight)
        {
            foreach (var a in s.Actions)
            {
                var m = a as MultiplyIntByFloat;
                if (m == null || m.storeResult == null || m.storeResult.Name != variable) continue;
                m.multiplyFloat = (left + 0.5f) / HpOf(fight);
                return;
            }
            throw new InvalidOperationException("'" + s.Name + "' does not count '" + variable + "'");
        }

        static void PatchCaptain(PlayMakerFSM f)
        {
            // Final Idle ставит капитану 1600 и от этого числа считает пороги фаз: подставляем хп из таблицы боёв
            First<SetHP>(St(f, "Final Idle")).hp = HpOf("Captain Blueblood");
            // 350 + 825 + 825
            PhaseAt(St(f, "Final Idle"), "P2 HP", 1650, "Captain Blueblood");
            PhaseAt(St(f, "Final Idle"), "P3 HP", 825, "Captain Blueblood");
            var roar = St(f, "Final Roar");
            First<Wait>(roar).time = 0.1f;
            QuickRoar(roar);
            // Смерть: Final Death Stagger -> Final Steam (3,5 с) -> Final Blow (взрыв, босса отбрасывает) -> падает.
            DeathEndsAt(St(f, "Final Blow"));
            // Через секунду после падения игра включает NPC, разговор с которым запускает концовку DLC. В бою мода его нет.
            foreach (var a in St(f, "Activate Final NPC").Actions)
                if (a is ActivateGameObjectDelay) a.Enabled = false;
        }

        // ---------- DLC: Captain Blueblood, первый бой (Bay_01 + Bay_01_boss, нападение пиратов на город) ----------
        // В игре: Battle Scene из четырёх волн (пираты с гарпунами, пушки, летуны), капитан в Wave 4. До своей волны он ждёт в
        // Leap In Ready; волна шлёт BATTLE START: Leap In Range -> прыжок -> Jump In Land -> Intro Roar (3 с, заставка) -> бой.
        // Смерть: Death Check (ZERO HP) -> Bay Death Start -> Bay Death Air -> (падает в воду: Water Stun, выпрыгивает) ->
        // Bay Death Land -> Death Facing -> Activate NPC (раненый капитан на колене, с ним можно поговорить). Данные: запись
        // боя в обычной игре. У нас остаётся только волна капитана, битва начинается по
        // приходу героя, рёв короткий, разговор не включается.
        static BattleScene captainBayBattle;

        static void PatchCaptainBay(PlayMakerFSM f)
        {
            CaptainBayFsm(f);
            var wave = f.GetComponentInParent<BattleWave>(true);
            var battle = f.GetComponentInParent<BattleScene>(true);
            if (wave == null || battle == null) throw new InvalidOperationException("the captain is not inside a battle wave");
            OnlyWave(battle, wave);
            captainBayBattle = battle;
        }

        // Часть правки, которая трогает только FSM (её проверяет стенд)
        static void CaptainBayFsm(PlayMakerFSM f)
        {
            St(f, "Leap In Ready");   // ждёт свою волну; нет состояния = правка не для этой версии игры
            var roar = St(f, "Intro Roar");
            First<Wait>(roar).time = 0.1f;
            QuickRoar(roar);
            DeathEndsAt(St(f, "Death Facing"));
            // Долгое возвращение: убитый капитан упал в воду или с края, до Death Facing
            // дело не дошло, и мод ждал все 12 с. Эти состояния бывают и в живом бою, поэтому считаются концом смерти,
            // только когда у капитана уже нет здоровья.
            DeathEndsAtIfDead(St(f, "Water Stun"), 1.5f);
            DeathEndsAtIfDead(St(f, "Stun Off Edge"), 1.5f);
            // На случай, если капитан катится и застревает в самой сцене смерти: ждём её не дольше 6 с
            // (обычно она занимает около 3–4 с) и пишем в лог, в каком состоянии он был
            DeathEndsWithin(St(f, "Death Type"), 6f);
            // раненый капитан остаётся лежать, но разговора с ним в бою мода нет
            foreach (var a in St(f, "Activate NPC").Actions)
                if (!(a is Tk2dPlayAnimation)) a.Enabled = false;
        }

        static void StartCaptainBayBattle()
        {
            if (captainBayBattle == null)
            {
                self.Logger.LogWarning("Fight: the captain's battle in the bay was not prepared, it starts as in the game (all four waves)");
                return;
            }
            captainBayBattle.StartBattle();
        }

        // ---------- Ворота арены ----------
        // В игре ворота (объекты с FSM «BG Control»)
        // закрывает сцена босса событием BG CLOSE во вступлении, а мод вступление пропускает. У Гурра это Boss Scene
        // (Bone_East_18b, Gates: три Battle Gate Ant Straight), у Summoned Saviour — Battle Scene/Gates (закрывает
        // BattleScene.LockInBattle при своём старте, а призыв мода её не стартует). Шлём BG CLOSE воротам сами,
        // только тем, что ближе 45 к герою, чтобы не трогать двери на выходах из комнаты.
        static readonly HashSet<string> CloseGatesFights = new HashSet<string> {
            "Gurr the Outcast", "Summoned Saviour", "Moss Mother x2", "Captain Blueblood (Bay)",
        };
        const float GateReach = 45f;

        System.Collections.IEnumerator CloseArenaGates(Fight f)
        {
            yield return new WaitForSeconds(0.2f);
            if (currentFight != f) yield break;
            var hero = HeroController.instance;
            if (hero == null) yield break;
            var hp = (Vector2)hero.transform.position;
            int n = 0;
            foreach (var fsm in UnityEngine.Object.FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
            {
                // у Спасителя вход в арену закрывает дверь со своей машиной «FSM»: без неё от призыва можно было убежать
                if (fsm == null || (fsm.FsmName != "BG Control" && !(fsm.FsmName == "FSM" && fsm.name == "entrance_door"))) continue;
                if (((Vector2)fsm.transform.position - hp).magnitude > GateReach) continue;
                fsm.SendEvent("BG CLOSE");
                n++;
            }
            Logger.LogInfo("Fight: arena gates closed by the mod: " + n + " (" + f.Name + ")");
        }

        // ---------- Summoned Saviour (Bone_Steel_Servant) ----------
        // FSM «Steel Servant Scene|Control» (по файлу сцены): Pause -> Setup Encountered -> Init (задание
        // STEEL_SERVANT выполнено? -> Completed) -> Idle -> герой в Start Range -> Capture -> Flourish -> Convo (разговор с
        // вассалом) -> End Dialogue -> Summon Start -> Summon Burst -> Battle (BATTLE START, включает Abyss Mass).
        // Мод перескакивает из Idle сразу в Summon Start: без захвата героя и без разговора. Режим Стальной души сцена не проверяет.
        // 0.9.5: зона Start Range запускала сцену игры раньше мода, если героиня сразу бежала вперёд: диалог, а через 3 с
        // второй Summon Start. Теперь из Idle сцена сама не выходит, призывает только мод и один раз.
        static void PatchSaviourScene(PlayMakerFSM f) { NoExit(St(f, "Idle")); }

        static void SummonSaviour() { self.StartCoroutine(SummonSaviourWhenIdle()); }

        static System.Collections.IEnumerator SummonSaviourWhenIdle()
        {
            PlayMakerFSM ctrl = null;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                if (ctrl == null)
                {
                    var go = GameObject.Find("Steel Servant Scene");
                    if (go != null) ctrl = PlayMakerFSM.FindFsmOnGameObject(go, "Control");
                }
                if (ctrl != null && ctrl.ActiveStateName == "Idle") break;
                yield return null;
            }
            if (ctrl == null) { self.Logger.LogWarning("Fight: Steel Servant Scene|Control not found, the Saviour will not be summoned"); yield break; }
            SummonOnce(ctrl);
        }

        static void SummonOnce(PlayMakerFSM ctrl)
        {
            string s = ctrl.ActiveStateName;
            if (s != "Idle")
            {
                // сцена игры всё-таки пошла сама: она дойдёт до боя, второй призыв не нужен
                if ("|Start Range|Capture|Flourish|Convo|End Dialogue|Summon Start|Summon Burst|Battle|".Contains("|" + s + "|"))
                {
                    self.Logger.LogWarning("Fight: the game itself started the summon scene (state '" + s + "'), the mod does not summon a second time");
                    return;
                }
                self.Logger.LogWarning("Fight: the summon scene is in state '" + s + "' (not Idle), summoning anyway");
            }
            ctrl.SetState("Summon Start");
            self.Logger.LogInfo("Fight: the Saviour is summoned by the mod (the scene was in '" + s + "')");
        }

        // ---------- Coral Tower Battle (Memory_Coral_Tower, все четыре арены) ----------
        // В башне четыре арены (Battle Scene Chamber 1–4). Герой встаёт в зону первой (там же вход GoP
        // start_battle_entry2), битва идёт волнами, победа — когда арена отметила себя завершённой (как Forum Battle).
        // У GoP для этой битвы правок FSM нет. setPDBoolOnEnd у арены пуст (проверено по файлу сцены).
        static void WatchCoralTowerBattle()
        {
            var chambers = new BattleScene[4];
            foreach (var b in UnityEngine.Object.FindObjectsByType<BattleScene>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                for (int i = 0; i < chambers.Length; i++)
                    if (b.gameObject.name == "Battle Scene Chamber " + (i + 1)) chambers[i] = b;
            if (chambers[0] == null) { self.Logger.LogWarning("Fight: Battle Scene Chamber 1 not found, the end of the battle will not be seen"); return; }
            self.StartCoroutine(StartChamberIfIdle(chambers[0]));
            self.StartCoroutine(WatchChambers(self.currentFight, chambers));
        }

        // 0.9.15: победа после всех четырёх арен, а не после первой. Следующую арену запускает сама игра, когда героиня
        // поднимется в её зону (BattleScene.OnTriggerEnter2D). В логе видно, где кто остановился.
        static System.Collections.IEnumerator WatchChambers(Fight f, BattleScene[] chambers)
        {
            var completed = AccessTools.Field(typeof(BattleScene), "completed");
            BattleScene last = null;
            for (int i = 0; i < chambers.Length; i++)
            {
                var c = chambers[i];
                if (c == null) { self.Logger.LogWarning("Fight: Battle Scene Chamber " + (i + 1) + " not found, skipped"); continue; }
                last = c;
                self.Logger.LogInfo("Fight: tower arena " + (i + 1) + " of " + chambers.Length + " at (" + c.transform.position.x.ToString("0.0") + ", " + c.transform.position.y.ToString("0.0")
                    + "), on " + c.gameObject.activeInHierarchy + ", done before the fight " + (completed != null && (bool)completed.GetValue(c)));
            }
            for (int i = 0; i < chambers.Length && completed != null; i++)
            {
                var c = chambers[i];
                if (c == null || c == last) continue;
                while (c != null && !(bool)completed.GetValue(c)) { if (self.currentFight != f) yield break; yield return null; }
                if (self.currentFight != f) yield break;
                self.Logger.LogInfo("Fight: tower arena " + (i + 1) + " of " + chambers.Length + " is done");
            }
            yield return self.StartCoroutine(Gop.WatchBattleEnd(last));
        }

        // Если за секунду битва сама не началась (герой встал в зону до её включения), запускаем её
        static System.Collections.IEnumerator StartChamberIfIdle(BattleScene chamber)
        {
            yield return new WaitForSeconds(1f);
            var started = typeof(BattleScene).GetField("started", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            if (chamber == null || started == null || (bool)started.GetValue(chamber)) yield break;
            self.Logger.LogInfo("Fight: the tower arena did not start by itself, starting it");
            chamber.StartBattle();
        }

        // ---------- конец сценария смерти ----------
        // С этого состояния смерть босса считается доигранной: мод ждёт ещё wait секунд (и паузу LeaveWait) и уходит.
        // Действие ставится первым, чтобы сработать, даже если состояние тут же сменится.
        static void DeathEndsAt(FsmState s, float wait = 1f)
        {
            InsertAt(s, 0, new FsmCall { Run = () => DeathShown(wait) });
        }

        // То же, но только если у босса уже кончилось здоровье (состояние встречается и посреди боя)
        static void DeathEndsAtIfDead(FsmState s, float wait = 1f)
        {
            InsertAt(s, 0, new FsmCall { Run = () => { if (deadSince >= 0f) DeathShown(wait); } });
        }

        // Запасной конец смерти: через seconds после входа в состояние смерть считается доигранной, даже если застряла
        static void DeathEndsWithin(FsmState s, float seconds)
        {
            InsertAt(s, 0, new FsmCall { Run = () => { if ((object)self != null) self.StartCoroutine(self.DeathFallback(seconds)); } });
        }

        System.Collections.IEnumerator DeathFallback(float seconds)
        {
            var f = currentFight;
            yield return new WaitForSeconds(seconds);
            if (f == null || currentFight != f || deathShownAt >= 0f) yield break;
            Logger.LogWarning("Fight: the death of " + f.Name + " is taking over " + seconds + " s, counted as played out" + BossStatesNote());
            DeathShown(0.5f);
        }

        // Останки босса DLC (объект «Corpse ...», машина Death): Stagger -> Steam (3,5 с) -> Blow (взрыв)
        static void PatchCorpseBlow(PlayMakerFSM f)
        {
            DeathEndsAt(St(f, "Blow"));
        }

        // ---------- помощники для правок ----------
        // Первое действие нужного типа в состоянии
        static T First<T>(FsmState s) where T : FsmStateAction
        {
            foreach (var a in s.Actions)
                if (a is T) return (T)a;
            throw new InvalidOperationException("'" + s.Name + "' has no " + typeof(T).Name);
        }

        // Ещё один переход по событию (прежние переходы остаются)
        // Есть ли у состояния переход по событию в нужное состояние
        static bool Leads(FsmState s, string ev, FsmState to)
        {
            foreach (var t in s.Transitions)
                if (t.FsmEvent != null && t.FsmEvent.Name == ev && (ReferenceEquals(t.ToFsmState, to) || t.ToState == to.Name)) return true;
            return false;
        }

        static void AlsoOn(FsmState s, string ev, FsmState to)
        {
            var list = new List<FsmTransition>(s.Transitions);
            list.Add(new FsmTransition { FsmEvent = FsmEvent.GetFsmEvent(ev), ToState = to.Name, ToFsmState = to });
            s.Transitions = list.ToArray();
        }

        static FsmState St(PlayMakerFSM f, string name)
        {
            var s = f.Fsm.GetState(name);
            if (s == null) throw new InvalidOperationException("state '" + name + "' not found");
            return s;
        }

        static T Cast<T>(FsmState s, int index) where T : FsmStateAction
        {
            if (index >= s.Actions.Length) throw new InvalidOperationException("'" + s.Name + "' has no action " + index);
            var a = s.Actions[index] as T;
            if (a == null) throw new InvalidOperationException("'" + s.Name + "' action " + index + " is " + s.Actions[index].GetType().Name + ", not " + typeof(T).Name);
            return a;
        }

        static void WaitTime(FsmState s, int index, float time) { Cast<Wait>(s, index).time = time; }
        static void Disable(FsmState s, int index) { Cast<FsmStateAction>(s, index).Enabled = false; }

        static void To(FsmState from, int index, FsmState to)
        {
            if (index >= from.Transitions.Length) throw new InvalidOperationException("'" + from.Name + "' has no transition " + index);
            from.Transitions[index].ToState = to.Name;
            from.Transitions[index].ToFsmState = to;
        }

        static void NoExit(FsmState s) { s.Transitions = new FsmTransition[0]; }

        static void OnEvent(FsmState s, string ev, FsmState to)
        {
            s.Transitions = new[] { new FsmTransition { FsmEvent = FsmEvent.GetFsmEvent(ev), ToState = to.Name, ToFsmState = to } };
        }

        static void InsertAt(FsmState s, int index, FsmStateAction a)
        {
            var list = new List<FsmStateAction>(s.Actions);
            list.Insert(Mathf.Clamp(index, 0, list.Count), a);
            s.Actions = list.ToArray();
        }

        static void RemoveAt(FsmState s, int index)
        {
            if (index >= s.Actions.Length) throw new InvalidOperationException("'" + s.Name + "' has no action " + index);
            var list = new List<FsmStateAction>(s.Actions);
            list.RemoveAt(index);
            s.Actions = list.ToArray();
        }

        static Wait ShortWait()
        {
            return new Wait { time = 0.1f, finishEvent = FsmEvent.GetFsmEvent("FINISHED") };
        }

        // Рёв босса без долгой раскачки
        static void QuickRoar(FsmState s)
        {
            foreach (var a in s.Actions)
                if (a is StartRoarEmitter r) { r.roarBurst = true; return; }
        }

        static void HideFsmObject(PlayMakerFSM f, string variable)
        {
            var v = f.Fsm.GetFsmGameObject(variable);
            if (v != null && v.Value != null) v.Value.SetActive(false);
        }

        // Действие для FSM: здоровье босса и пороги фаз
        static FsmCall HpCall(PlayMakerFSM f, int total, params (string name, int value)[] marks)
        {
            return new FsmCall
            {
                Run = () =>
                {
                    var hm = f.gameObject.GetComponent<HealthManager>();
                    if (hm != null)
                    {
                        hm.hp = total;
                        var init = AccessTools.Field(typeof(HealthManager), "initHp");
                        if (init != null) init.SetValue(hm, total);
                    }
                    foreach (var m in marks)
                    {
                        var v = f.Fsm.GetFsmInt(m.name);
                        if (v != null) v.Value = m.value;
                    }
                    self.Logger.LogInfo("Fight: '" + f.gameObject.name + "' health " + total);
                }
            };
        }

        static GameObject tempPlat;

        static void TempPlat(Scene scene, float x, float y)
        {
            tempPlat = new GameObject("SYM_TempPlat");
            SceneManager.MoveGameObjectToScene(tempPlat, scene);
            tempPlat.AddComponent<BoxCollider2D>();
            tempPlat.layer = 8;   // слой твёрдой земли
            tempPlat.transform.position = new Vector3(x, y, 0f);
        }

        static void RemoveTempPlat()
        {
            if (tempPlat != null) tempPlat.SetActive(false);
            tempPlat = null;
        }

        static void SetHazardRespawn(float x, float y)
        {
            var pd = PlayerData.instance;
            if (pd != null) pd.hazardRespawnLocation = new Vector3(x, y, 0f);
        }

        // Невидимый пол-ловушка как у GoP (слой 22, DamageHero, тип опасности 2): герой получает урон и игра ставит его
        // на точку возврата (SetHazardRespawn), как после шипов
        static void HazardFloor(Scene scene, string name, float x, float y, float width)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.layer = 22;
            go.transform.position = new Vector3(x, y, -0.1f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(width, 1f);
            var d = go.AddComponent<DamageHero>();
            d.hazardType = (GlobalEnums.HazardType)(2);
            d.OnDamagedHero = new UnityEngine.Events.UnityEvent();
        }

        // Стена, которая держит только героиню: слой 13 (HERO_DETECTOR). По таблице столкновений игры (globalgamemanagers,
        // Physics2DSettings) он сталкивается со слоем героини 9 и не сталкивается с врагами (11). Слой 28
        // (HERO_ONLY) с героиней НЕ сталкивается: с ним в 0.9.4–0.9.14 стен у первого капитана не было вовсе.
        const int HeroWall = 13;

        static void Wall(Scene scene, string name, float x, float y, int layer = 8)
        {
            var go = new GameObject(name, typeof(BoxCollider2D));
            SceneManager.MoveGameObjectToScene(go, scene);
            go.layer = layer;   // 8 = твёрдая земля: герой точно не пройдёт
            go.transform.position = new Vector3(x, y, -0.1f);
            go.GetComponent<BoxCollider2D>().size = new Vector2(1f, 50f);
            go.AddComponent<NonSlider>();   // за невидимую стену нельзя цепляться
        }
    }
}
