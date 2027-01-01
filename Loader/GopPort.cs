// GopPort.cs: правки поведения боссов перенесены из мода Gods of Pharloom 0.0.1.12.
// Gods of Pharloom: лицензия MIT, Copyright (c) 2025 Reinzer, github.com/reinzer/GodsOfPharloom.
// Полный текст лицензии: LICENSE-GodsOfPharloom.txt.
// Подгонка под Symphony сделана обёртками в GopShim.cs.
using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace SymphonyLoader
{
    static partial class Gop
    {
        // «бой|объект|FSM» -> правка
        public static readonly Dictionary<string, Func<Fsm, bool>> Table = new Dictionary<string, Func<Fsm, bool>>
        {
            { "Great Conchflies|Driller A|Control", GreatConchfliesDriller },
            { "Great Conchflies|Driller B|Control", GreatConchfliesDriller },
            { "Great Conchflies|Boss Scene|Control", GreatConchfliesBattleScene },
            { "Great Conchflies|Boss Scene|Boss AI", GreatConchfliesBattleSceneBossAI },
            { "Great Conchflies|Corpse Coral Conch Driller Giant(Clone)|Death", GreatConchfliesCorpseControl },
            { "The Last Judge|Last Judge|Control", LastJudge },
            { "The Last Judge|Boss Scene|Control", LastJudgeBattleScene },
            { "The Last Judge|Corpse Last Judge(Clone)|Control", LastJudgeCorpseControl },
            { "Phantom|Phantom|Control", Phantom },
            { "Phantom|Boss Scene|Control", PhantomBossScene },
            { "Savage Beastfly (Chapel)|Bone Flyer Giant|Control", SavageBeastfly1 },
            { "Savage Beastfly (Chapel)|Boss Scene|Control", SavageBeastfly1BossScene },
            { "Savage Beastfly (Chapel)|Corpse Giant Bone Flyer(Clone)|Death", SavageBeastfly1CorpseControl },
            { "Sister Splinter|Splinter Queen|Control", SisterSplinter },
            { "Sister Splinter|Boss Scene|Battle Control", SisterSplinterBossScene },
            { "Sister Splinter|Approaches|Control", SisterSplinterApproaches },
            { "Sister Splinter|Boss Return Scene|Bud Control", SisterSplinterBossReturnScene },
            { "Sister Splinter|Corpse Splinter Queen(Clone)|Death", SisterSplinterCorpseControl },
            { "Widow|Spinner Boss|Control", Widow },
            { "Widow|Boss Scene|Control", WidowBossScene },
            { "Widow|Bell Shrine Lever|Activate Delayed", WidowLever },
            { "Broodmother|Slab Fly Broodmother|Control", Broodmother },
            { "Broodmother|Corpse Slab Fly Broodmaster(Clone)|Death", BroodmotherCorpseControl },
            { "Broodmother|Battle Gate Slab (2)|BG Control", BroodmotherBGControl },
            { "Cogwork Dancers|Boss Scene|Sequence", CogDancersBossScene },
            { "Cogwork Dancers|Dancer Control|Control", CogDancersDancerControl },
            { "Cogwork Dancers|Dancer A|Control", CogDancersDancerAB },
            { "Cogwork Dancers|Dancer B|Control", CogDancersDancerAB },
            { "Disgraced Chef Lugoli|Roachkeeper Chef (1)|Control", DustChef },
            { "Disgraced Chef Lugoli|kitchen_gong|Tink Hit Force", DustChefKitchenGong },
            { "Disgraced Chef Lugoli|Corpse Roachkeeper Chef(Clone)|Death", DustChefCorpseControl },
            { "Disgraced Chef Lugoli|Kitchen Pipe Gong|Gong Hit Reaction", DustChefGongHitReaction },
            { "Father of the Flame|Wisp Pyre Effigy|Summon Control", FatherOfFlame },
            { "Father of the Flame|Battle Gate Swamp|BG Control", FatherOfFlameGateControl },
            { "First Sinner|First Weaver|Control", FirstSinner },
            { "First Sinner|Shrine First Weaver|Inspection", FirstSinnerInspection },
            { "First Sinner|Boss Scene|Outro", FirstSinnerBossSceneOutro },
            { "First Sinner|Corpse First Weaver(Clone)|Death", FirstSinnerCorpseControl },
            { "Forebrothers Signis & Gron|Boss Scene|Control", ForebrothersSignisAndGronBossScene },
            { "Forebrothers Signis & Gron|Dock Guard Slasher|Control", ForebrothersSignisAndGronSlasher },
            { "Forebrothers Signis & Gron|Dock Guard Thrower|Control", ForebrothersSignisAndGronThrower },
            { "Garmond & Zaza|Garmond Scene|Control", GarmondAndZazaSceneControl },
            { "Garmond & Zaza|Garmond Fighter|Control", GarmondAndZaza },
            { "Garmond & Zaza|Citadel Library NPC|Dialogue", GarmondAndZazaDestroyNPCComponent },
            { "Grand Mother Silk|Silk Boss|Control", SilkBoss },
            { "Grand Mother Silk|Intro Sequence|First Challenge", SilkBossIntroSequence },
            { "Grand Mother Silk|Boss Title|Title Control", SilkBossTitleControl },
            { "Grand Mother Silk|Silk Boss|Phase Control", SilkBossPhaseControl },
            { "Grand Mother Silk|Challenge Region|Challenge", SilkBossChallengeControl },
            { "Grand Mother Silk|Death Sequence|Control", SilkBossDeathSequence },
            { "Groal the Great|Swamp Shaman|Control", GroalTheGreat },
            { "Groal the Great|Battle Gate Swamp|BG Control", GroalTheGreatCloseGate },
            { "Groal the Great|Battle Gate Swamp (1)|BG Control", GroalTheGreatCloseGate },
            { "Groal the Great|Battle Gate Swamp (2)|BG Control", GroalTheGreatCloseGate },
            { "Groal the Great|Battle Gate Swamp (3)|BG Control", GroalTheGreatCloseGate },
            { "Lace (Cradle)|door_cutsceneEndLaceTower|Travel Control", Lace2door_cutsceneEndLaceTower },
            { "Lace (Cradle)|Lace Boss2 New|Control", Lace2BossControl },
            { "Lace (Cradle)|Corpse Lace2(Clone)|Control", Lace2CorpseControl },
            { "Lace (Cradle)|Lace Return Corpse|Position", Lace2ReturnCorpseDeactivate },
            { "Lace (Cradle)|song_tower_right_gate|Control", Lace2RightGate },
            { "Raging Conchfly|Coral Conch Driller Giant Solo|Control", RagingConchfly },
            { "Raging Conchfly|Corpse Coral Conch Driller Giant Solo(Clone)|Death", RagingConchflyCorpseControl },
            { "Savage Beastfly (Far Fields)|Bone Flyer Giant|Control", SavageBeastfly2 },
            { "Savage Beastfly (Far Fields)|Corpse Giant Bone Flyer Quest(Clone)|Death", SavageBeastfly2CorpseControl },
            { "Shakra|Mapper Spar NPC|Attack Enemies", ShakraAttackEnemies },
            { "Shakra|Mapper Call Pole|Control", ShakraCallPole },
            { "Bell Eater|Centipede Control|Control", BellEaterControl },
            { "Clover Dancers|Dancer A|Control", CloverDancersDancerAB },
            { "Clover Dancers|Dancer B|Control", CloverDancersDancerAB },
            { "Clover Dancers|Green Prince Boss NPC|Dialogue", CloverDancersGreenPrinceBossNPC },
            { "Clover Dancers|Dancer Control|Control", CloverDancersDancerControl },
            { "Clover Dancers|Corpse Green Prince(Clone)|Death", CloverDancersCorpseControl },
            { "Crawfather|Crawfather|Control", CrawfatherControl },
            { "Crawfather|Battle Start|Battle Start", CrawfatherBattleStart },
            { "Crawfather|Corpse Crawfather(Clone)|Death", CrawfatherCorpseControl },
            { "Gurr the Outcast|Bone Hunter Trapper|Control", GurrTheOutcastControl },
            { "Gurr the Outcast|TrapBench|Control", GurrTheOutcastTrapBenchControl },
            { "Gurr the Outcast|Boss Scene|Control", GurrTheOutcastBossSceneControl },
            { "Gurr the Outcast|Corpse Bone Hunter Trapper(Clone)|Death", GurrTheOutcastCorpseControl },
            { "Nyleth|Boss Scene|Control", NylethBossSceneControl },
            { "Nyleth|Flower Queen Boss|Control", NylethControl },
            { "Nyleth|Corpse Flower Queen(Clone)|Death", NylethCorpseControl },
            { "Pinstress|Pinstress Boss|Control", PinstressBossControl },
            { "Pinstress|Pinstress Control|Control", PinstressControl },
            { "Pinstress|NPC|NPC Control", PinstressNPCControl },
            { "Shrine Guardian Seth|Seth|Control", SethControl },
            { "Shrine Guardian Seth|Seth|Phase Control", SethPhaseControl },
            { "Shrine Guardian Seth|Corpse Seth(Clone)|Death", SethCorpseControl },
            { "Skarrsinger Karmelita|Hunter Queen Boss|Control", SkarrsingerKarmelitaBossControl },
            { "Skarrsinger Karmelita|Challenge Region|Challenge", SkarrsingerKarmelitaChallengeRegion },
            { "Skarrsinger Karmelita|Corpse Hunter Queen(Clone)|Death", SkarrsingerKarmelitaCorpseControl },
            { "Watcher at the Edge|Coral Warrior Grey|Control", WatcherAtTheEdgeControl },
            { "Watcher at the Edge|Coral Warrior Grey|Battle Music", WatcherAtTheEdgeBattleMusic },
            { "Watcher at the Edge|Corpse Coral Warrior Grey(Clone)|Control", WatcherAtTheEdgeCorpseControl },
            { "Bell Beast|Bone Beast|Control", BellBeast },
            { "Bell Beast|Boss Scene|Return State", BellBeastReturnState },
            { "Bell Beast|Return Battle|Start Return Battle", BellBeastStartReturnBattle },
            { "Bell Beast|Bone Beast Corpse(Clone)|Death", BellBeastCorpseControl },
            { "Lace (Deep Docks)|Lace Boss1|Control", Lace1 },
            { "Lace (Deep Docks)|Corpse Lace1(Clone)|Control", Lace1CorpseControl },
            { "Moorwing|Vampire Gnat|Control", Moorwing },
            { "Moorwing|Tension Range|Control", MoorwingTensionAudio },
            { "Moorwing|Vampire Gnat Corpse(Clone)|Death", MoorwingCorpseControl },
            { "Skull Tyrant|Skull King|Behaviour", SkullTyrant },
            { "Skull Tyrant|Corpse Skull King SkullFragment(Clone)|Death", SkullTyrantCorpseControl },
            { "Skull Tyrant|Audio Loop Tension|FSM", SkullTyrantAudioTension },
            { "Second Sentinel|Song Knight|Control", SecondSentielControl },
            { "Second Sentinel|Boss Scene - To Additive Load|Control", SecondSentielBossSceneControl },
            { "Second Sentinel|Corpse Song Knight(Clone)|Death", SecondSentielCorpseControl },
            { "Voltvyrm|Zap Core Enemy|Control", VoltvyrmControl },
            { "Crust King Khann|Coral King|Control", CrustKingKhanControl },
            { "Crust King Khann|Boss Scene|Control", CrustKingKhanBossSceneControl },
            { "Lost Garmond|Garmond Black Threaded Fighter|Control", LostGarmondControl },
            { "Lost Garmond|Corpse Garmond BlackThreaded(Clone)|Control", LostGarmondCorpseControl },
            { "Lost Lace|Intro Control|Control", LostLaceIntroControl },
            { "Lost Lace|Boss Title|Title Control", LostLaceBossTitle },
            { "Lost Lace|Abyss_Cocoon_Silk|Animate during lace death", LostLaceGrandMother },
            { "Lost Lace|Lost Lace Boss|Control", LostLaceBossControl },
            { "Lost Lace|Lost Lace Boss|Death Control", LostLaceDeathControl },
            { "Lost Lace|door_entry|Control", LostLaceDoorEntryControl },
            { "Lost Lace|Corpse Lost Lace(Clone)|Control", LostLaceCorpseControl },
            { "Palestag|Cloverstag White Boss|Control", PalestagControl },
            { "Palestag|Corpse White Cloverstag(Clone)|Disappear", PalestagCorpseControl },
            { "Plasmified Zango|Blue Assistant|Control", PlasmifiedZango },
            { "Plasmified Zango|Blue Assistant|Phase Control", PlasmifiedZangoPhaseControl },
            { "Forum Battle|Hang Battle Drop Lamp|Drop Control", ForumDropLampControl },
            { "Forum Battle|Start Range|Control", ForumStartRange },
            { "Forum Battle|Song Handmaiden|Control", ForumHandmaidenControl },
            { "Tormented Trobbio|Tormented Trobbio|Control", TormentedTrobbioControl },
            { "Tormented Trobbio|Corpse Tormented Trobbio(Clone)|Control", TormentedTrobbioCorpseControl },
            { "Moss Mother x2|Mossbone Mother A|Control", MossMotherDoubleA },
            { "Moss Mother x2|Mossbone Mother B|Control", MossMotherDoubleB },
            { "Moss Mother x2|Moss Vine Cluster (2)|Control", MossMotherMossVineCluster },
            { "Moss Mother x2|Mossbone Mother Ambient Corpse(Clone)|Death", MossMotherDoubleCorpseControl },
            { "Moss Mother x2|Mossbone Mother B Ambient Corpse(Clone)|Death", MossMotherDoubleCorpseControl },
            { "Moss Mother|Mossbone Mother Corpse(Clone)|Death", MossMotherCorpseControl },
        };

        // бои, где о победе сообщает сама правка (сигнал BossDead)
        public static readonly HashSet<string> Signals = new HashSet<string>
        {
            "Bell Beast", "Bell Eater", "Broodmother", "Clover Dancers", "Cogwork Dancers", "Crawfather", "Crust King Khann", "Disgraced Chef Lugoli", "Father of the Flame", "First Sinner", "Forebrothers Signis & Gron", "Forum Battle", "Garmond & Zaza", "Grand Mother Silk", "Great Conchflies", "Groal the Great", "Gurr the Outcast", "Lace (Cradle)", "Lace (Deep Docks)", "Lost Garmond", "Lost Lace", "Moorwing", "Moss Mother", "Moss Mother x2", "Nyleth", "Palestag", "Phantom", "Pinstress", "Plasmified Zango", "Raging Conchfly", "Savage Beastfly (Chapel)", "Savage Beastfly (Far Fields)", "Second Sentinel", "Shakra", "Shrine Guardian Seth", "Sister Splinter", "Skarrsinger Karmelita", "Skull Tyrant", "The Last Judge", "Tormented Trobbio", "Voltvyrm", "Watcher at the Edge", "Widow"
        };

        // ---- GreatConchfliesDriller
        static bool GreatConchfliesDriller(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k1_1 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            v0 = fsm.GetState("Dormant");
            fsm.GetState("Intro R 1");
            fsm.GetState("Intro G 1");
            v1 = fsm.GetState("Intro R 2");
            v2 = fsm.GetState("Intro G 2");
            k1_1 = fsm.GetState("Intro R 3");
            v3 = fsm.GetState("Intro G 3");
            v4 = fsm.GetState("Roar G");
            v5 = fsm.GetState("Roar R");
            Act<Wait>(v1, 1).time = ((FsmFloat)(0.1f));
            Act<Wait>(v2, 1).time = ((FsmFloat)(0.1f));
            Act<Wait>(k1_1, 2).time = ((FsmFloat)(0f));
            Act<Wait>(v3, 4).time = ((FsmFloat)(0f));
            Act<AnimatePositionTo>(v2, 0).time = ((FsmFloat)(0.1f));
            Act<AnimatePositionTo>(v1, 0).time = ((FsmFloat)(0.1f));
            Act<Wait>(v5, 0).time = ((FsmFloat)(0.1f));
            Act<Wait>(v4, 1).time = ((FsmFloat)(0.1f));
            SetTransitionToState(v0, v2, 0);
            SetTransitionToState(v0, v1, 1);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v4.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- GreatConchfliesBattleScene
        static bool GreatConchfliesBattleScene(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k3_1 = default(FsmState);
            CustomLogicFsm v3 = default(CustomLogicFsm);
            v0 = fsm.GetState("Arena Start");
            v1 = fsm.GetState("Start Pause S");
            k3_1 = fsm.GetState("State");
            v2 = fsm.GetState("Restart Ready");
            Act<Wait>(v1, 0).time = ((FsmFloat)(0f));
            SetTransitionToState(v0, v1, 1);
            SetTransitionToState(k3_1, v2, 1);
            SetTransitionToState(k3_1, v2, 2);
            SetTransitionToState(k3_1, v2, 3);
            v3 = new CustomLogicFsm(fsm, 0f, false);
            v3.action = ((Action<Fsm>)System.Delegate.Combine(v3.action, new Action<Fsm>((Fsm fsm) =>
        {
            GameObject t4_2 = default(GameObject);
            CustomTrigger t4_4 = default(CustomTrigger);
            var d4_1 = fsm.GameObject.transform.position;
            t4_2 = CreateTrigger("Coral_11");
            var d4_3 = t4_2.transform.position;
            t4_2.transform.position = new Vector3(52.6f, 14.5f, 0f);
            t4_4 = t4_2.AddComponent<CustomTrigger>();
            t4_4.fsm = fsm;
            t4_4.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t4_4.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            fsm.FsmComponent.SendEvent("ENTER");
        })));
        })));
            v2.Actions = InsertInArray<FsmStateAction>(v2.Actions, v3, (v2.Actions.Length - 1));
            return true;
        }

        // ---- GreatConchfliesBattleSceneBossAI
        static bool GreatConchfliesBattleSceneBossAI(Fsm fsm)
        {
            FsmState idlePause = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            idlePause = fsm.GetState("Idle Pause");
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm _) =>
        {
            string q7_0 = default(string);
            PhaseHp[] q7_1 = default(PhaseHp[]);
            HealthManager q7_2 = default(HealthManager);
            q7_0 = "Great Conchflies";
            var d7_1 = EnemyHp.enemies[q7_0].hpFullDict[Mode];
            q7_1 = EnemyHp.enemies[q7_0].phases;
            q7_2 = fsm.GetFsmGameObject("Driller A").Value.GetComponent<HealthManager>();
            q7_2.hp = EnemyHp.enemies[q7_0].hpFullDict[Mode];
            Act<IntTestToBool>(idlePause, 1).int2 = ((FsmInt)(q7_1[1].hp));
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, v1.Actions.Length);
            return true;
        }

        // ---- GreatConchfliesCorpseControl
        static bool GreatConchfliesCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            CustomLogicFsm v3 = default(CustomLogicFsm);
            Wait t8_1 = default(Wait);
            Wait v4 = default(Wait);
            FsmState v5 = default(FsmState);
            FsmStateAction[] t8_2 = default(FsmStateAction[]);
            FsmState v6 = default(FsmState);
            FsmStateAction[] t8_3 = default(FsmStateAction[]);
            FsmTransition[] t8_4 = default(FsmTransition[]);
            FsmTransition t8_5 = default(FsmTransition);
            FsmTransition[] t8_6 = default(FsmTransition[]);
            FsmTransition t8_7 = default(FsmTransition);
            v0 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            v2 = fsm.GetState("Land");
            v3 = new CustomLogicFsm(fsm, 0f, false);
            v3.action = ((Action<Fsm>)System.Delegate.Combine(v3.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            t8_1 = new Wait();
            t8_1.time = ((FsmFloat)(waitForBossDeathAnim));
            t8_1.finishEvent = FsmEvent.GetFsmEvent("FINISHED");
            v4 = t8_1;
            v5 = new FsmState(fsm);
            t8_2 = new FsmStateAction[1];
            t8_2[0] = v3;
            v5.Actions = t8_2;
            v6 = new FsmState(fsm);
            t8_3 = new FsmStateAction[1];
            t8_3[0] = v4;
            v6.Actions = t8_3;
            t8_4 = new FsmTransition[1];
            t8_5 = new FsmTransition();
            t8_5.FsmEvent = FsmEvent.GetFsmEvent("FINISHED");
            t8_5.ToFsmState = v5;
            t8_4[0] = t8_5;
            v6.Transitions = t8_4;
            t8_6 = new FsmTransition[1];
            t8_7 = new FsmTransition();
            t8_7.ToFsmState = v6;
            t8_7.FsmEvent = FsmEvent.GetFsmEvent("FINISHED");
            t8_6[0] = t8_7;
            v2.Transitions = t8_6;
            v1.Actions[9].Enabled = false;
            SetTransitionToState(v0, v1, 0);
            return true;
        }

        // ---- LastJudge
        static bool LastJudge(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k10_1 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            CustomLogicFsm v5 = default(CustomLogicFsm);
            ReleaseHeroInputFsm t10_2 = default(ReleaseHeroInputFsm);
            FsmStateAction[] k10_3 = default(FsmStateAction[]);
            ReleaseHeroInputFsm t10_4 = default(ReleaseHeroInputFsm);
            FsmStateAction[] k10_5 = default(FsmStateAction[]);
            CustomLogicFsm v6 = default(CustomLogicFsm);
            FsmState se332_0 = default(FsmState);
            v1 = fsm.GetState("Init");
            k10_1 = fsm.GetState("Intro Roar");
            v2 = fsm.GetState("Intro Fall Antic Q");
            v3 = fsm.GetState("First Idle");
            v4 = fsm.GetState("Idle");
            Act<Wait>(k10_1, 1).time = ((FsmFloat)(0.1f));
            Act<Wait>(v2, 4).time = ((FsmFloat)(0f));
            v5 = new CustomLogicFsm(fsm, 0f, false);
            v5.action = ((Action<Fsm>)System.Delegate.Combine(v5.action, new Action<Fsm>((Fsm fsm) =>
        {
            fsm.FsmComponent.SendEvent("FINISHED");
        })));
            v3.Actions = InsertInArray<FsmStateAction>(v3.Actions, v5, 4);
            k10_3 = v3.Actions;
            t10_2 = new ReleaseHeroInputFsm();
            t10_2.onEnter = true;
            t10_2.reason = "Last Judge: First Idle";
            v3.Actions = InsertInArray<FsmStateAction>(k10_3, t10_2, v3.Actions.Length);
            se332_0 = k10_1;
            if (!((object)(v4) != null)) goto L_e332;
            k10_5 = v4.Actions;
            t10_4 = new ReleaseHeroInputFsm();
            t10_4.onEnter = true;
            t10_4.reason = "Last Judge: Idle";
            v4.Actions = InsertInArray<FsmStateAction>(k10_5, t10_4, v4.Actions.Length);
            L_e332:;
            SetTransitionToState(v3, v4, 0);
            SetTransitionToState(v3, v4, 1);
            v6 = new CustomLogicFsm(fsm, 0f, false);
            v6.action = ((Action<Fsm>)System.Delegate.Combine(v6.action, new Action<Fsm>((Fsm _) =>
        {
            string q12_0 = default(string);
            int q12_1 = default(int);
            PhaseHp[] q12_2 = default(PhaseHp[]);
            HealthManager q12_3 = default(HealthManager);
            q12_0 = "The Last Judge";
            q12_1 = EnemyHp.enemies[q12_0].hpFullDict[Mode];
            q12_2 = EnemyHp.enemies[q12_0].phases;
            q12_3 = fsm.GameObject.GetComponent<HealthManager>();
            q12_3.hp = EnemyHp.enemies[q12_0].hpFullDict[Mode];
            fsm.GetFsmInt("HP").Value = q12_1;
            q12_1 = (q12_1 - q12_2[0].hp);
            fsm.GetFsmInt("HP P2").Value = q12_1;
            q12_1 = (q12_1 - q12_2[1].hp);
            fsm.GetFsmInt("HP P3").Value = q12_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v6, v1.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(se332_0.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- LastJudgeBattleScene
        static bool LastJudgeBattleScene(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k14_1 = default(FsmState);
            k14_1 = fsm.GetState("Init");
            v0 = fsm.GetState("Encountered");
            SetTransitionToState(k14_1, v0, 0);
            SetTransitionToState(k14_1, v0, 2);
            SetTransitionToState(k14_1, v0, 3);
            return true;
        }

        // ---- LastJudgeCorpseControl
        static bool LastJudgeCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            Wait t15_1 = default(Wait);
            Wait v5 = default(Wait);
            FsmState v6 = default(FsmState);
            FsmStateAction[] t15_2 = default(FsmStateAction[]);
            FsmState v7 = default(FsmState);
            FsmStateAction[] t15_3 = default(FsmStateAction[]);
            FsmTransition[] t15_4 = default(FsmTransition[]);
            FsmTransition t15_5 = default(FsmTransition);
            fsm.GetState("Steam 1");
            fsm.GetState("Steam 2");
            v0 = fsm.GetState("Explode");
            v1 = fsm.GetState("Final Blow");
            v2 = fsm.GetState("Land");
            fsm.GetState("Break 1");
            fsm.GetState("Break 2");
            v3 = fsm.GetState("Break 3");
            v4 = new CustomLogicFsm(fsm, 0f, false);
            v4.action = ((Action<Fsm>)System.Delegate.Combine(v4.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            t15_1 = new Wait();
            t15_1.time = ((FsmFloat)(waitForBossDeathAnim));
            t15_1.finishEvent = FsmEvent.GetFsmEvent("FINISHED");
            v5 = t15_1;
            v6 = new FsmState(fsm);
            t15_2 = new FsmStateAction[1];
            t15_2[0] = v4;
            v6.Actions = t15_2;
            v7 = new FsmState(fsm);
            t15_3 = new FsmStateAction[1];
            t15_3[0] = v5;
            v7.Actions = t15_3;
            t15_4 = new FsmTransition[1];
            t15_5 = new FsmTransition();
            t15_5.FsmEvent = FsmEvent.GetFsmEvent("FINISHED");
            t15_5.ToFsmState = v6;
            t15_4[0] = t15_5;
            v7.Transitions = t15_4;
            v3.Actions = InsertInArray<FsmStateAction>(v3.Actions, v4, 0);
            SetTransitionToState(v0, v1, 0);
            v2.Actions = RemoveFromArray<FsmStateAction>(v2.Actions, 6);
            return true;
        }

        // ---- Phantom
        static bool Phantom(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState k17_1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            FsmState v6 = default(FsmState);
            FsmState v7 = default(FsmState);
            FsmState v8 = default(FsmState);
            FsmState v9 = default(FsmState);
            AudioPlayRandomVoiceFromTableV2 v10 = default(AudioPlayRandomVoiceFromTableV2);
            CustomLogicFsm v11 = default(CustomLogicFsm);
            CustomLogicFsm v12 = default(CustomLogicFsm);
            FsmStateAction[] t17_2 = default(FsmStateAction[]);
            CustomLogicFsm v13 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            fsm.GetState("Hornet L");
            fsm.GetState("Hornet R");
            k17_1 = fsm.GetState("Parry Ready");
            fsm.GetState("Parry Facing");
            fsm.GetState("Hornet Face L");
            fsm.GetState("Hornet Face R");
            v2 = fsm.GetState("Clash Cutscene");
            v3 = fsm.GetState("Time Freeze");
            v4 = fsm.GetState("DC Land");
            v5 = fsm.GetState("Cross Slash End");
            v6 = fsm.GetState("Blood Stream");
            v7 = fsm.GetState("Death Steam");
            v8 = fsm.GetState("Death Explode");
            v9 = fsm.GetState("Fade To Black");
            fsm.GetState("End Pause");
            Act<Wait>(v2, 14).time = ((FsmFloat)(0.1f));
            Act<Wait>(v3, 4).time = ((FsmFloat)(0.1f));
            Act<Wait>(v5, 4).time = ((FsmFloat)(0.1f));
            v10 = Act<AudioPlayRandomVoiceFromTableV2>(v7, 1);
            v11 = new CustomLogicFsm(fsm, 0f, false);
            v11.action = ((Action<Fsm>)System.Delegate.Combine(v11.action, new Action<Fsm>((Fsm fsm) =>
        {
            fsm.FsmComponent.SendEvent("PARRY");
        })));
            v12 = new CustomLogicFsm(fsm, 0f, false);
            v12.action = ((Action<Fsm>)System.Delegate.Combine(v12.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            k17_1.Actions = InsertInArray<FsmStateAction>(k17_1.Actions, v11, 0);
            v6.Actions = InsertInArray<FsmStateAction>(v6.Actions, v10, v6.Actions.Length);
            t17_2 = new FsmStateAction[1];
            t17_2[0] = v12;
            v9.Actions = t17_2;
            v4.Actions = RemoveFromArray<FsmStateAction>(v4.Actions, 2);
            v7.Actions = RemoveFromArray<FsmStateAction>(v7.Actions, 4);
            SetTransitionToState(v6, v8, 0);
            v9.Transitions = new FsmTransition[0];
            v13 = new CustomLogicFsm(fsm, 0f, false);
            v13.action = ((Action<Fsm>)System.Delegate.Combine(v13.action, new Action<Fsm>((Fsm _) =>
        {
            string q20_0 = default(string);
            int q20_1 = default(int);
            PhaseHp[] q20_2 = default(PhaseHp[]);
            HealthManager q20_3 = default(HealthManager);
            q20_0 = "Phantom";
            q20_1 = EnemyHp.enemies[q20_0].hpFullDict[Mode];
            q20_2 = EnemyHp.enemies[q20_0].phases;
            q20_3 = fsm.GameObject.GetComponent<HealthManager>();
            q20_3.hp = EnemyHp.enemies[q20_0].hpFullDict[Mode];
            q20_1 = (q20_1 - q20_2[0].hp);
            fsm.GetFsmInt("Dragoon HP").Value = q20_1;
            q20_1 = (q20_1 - q20_2[1].hp);
            fsm.GetFsmInt("Rage HP").Value = q20_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v13, v1.Actions.Length);
            return true;
        }

        // ---- PhantomBossScene
        static bool PhantomBossScene(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState k21_1 = default(FsmState);
            FsmState k21_2 = default(FsmState);
            FsmState v2 = default(FsmState);
            CustomLogicFsm v3 = default(CustomLogicFsm);
            CustomLogicFsm t21_3 = default(CustomLogicFsm);
            List<FsmStateAction> v4 = default(List<FsmStateAction>);
            v0 = fsm.GetState("BG Fog");
            fsm.GetState("FG Antic");
            k21_1 = fsm.GetState("Init");
            k21_2 = fsm.GetState("Enter");
            v1 = fsm.GetState("FG Column");
            v2 = fsm.GetState("Organ Note");
            fsm.GetState("Organ Hit");
            Act<Wait>(v0, 0).time = ((FsmFloat)(0.1f));
            Act<Wait>(k21_2, 3).time = ((FsmFloat)(0f));
            Act<Wait>(v1, 5).time = ((FsmFloat)(0.1f));
            Act<Wait>(v2, 3).time = ((FsmFloat)(0.1f));
            v3 = new CustomLogicFsm(fsm, 0f, false);
            v3.action = ((Action<Fsm>)System.Delegate.Combine(v3.action, new Action<Fsm>((Fsm fsm) =>
        {
            FsmState t22_1 = default(FsmState);
            FindNamedChild q22_0 = default(FindNamedChild);
            FindChild q22_1 = default(FindChild);
            FindChild q22_2 = default(FindChild);
            FindNamedChild q22_3 = default(FindNamedChild);
            GameObject q22_4 = default(GameObject);
            FindChild k22_2 = default(FindChild);
            GameObject q22_5 = default(GameObject);
            GameObject q22_6 = default(GameObject);
            GameObject q22_7 = default(GameObject);
            int q22_8 = default(int);
            t22_1 = fsm.GetState("Init");
            q22_0 = Act<FindNamedChild>(t22_1, 6);
            q22_1 = Act<FindChild>(t22_1, 5);
            q22_2 = Act<FindChild>(t22_1, 4);
            q22_3 = Act<FindNamedChild>(t22_1, 7);
            k22_2 = Act<FindChild>(t22_1, 0);
            q22_4 = q22_0.storeResult.Value;
            var d22_3 = q22_2.storeResult.Value;
            q22_5 = q22_3.storeResult.Value;
            q22_6 = q22_1.storeResult.Value;
            q22_7 = k22_2.storeResult.Value;
            q22_8 = 15;
            q22_5.transform.position = new Vector3((q22_5.transform.position.x + ((float)(q22_8))), q22_5.transform.position.y, q22_5.transform.position.z);
            q22_4.transform.position = new Vector3((q22_4.transform.position.x + ((float)(q22_8))), q22_4.transform.position.y, q22_4.transform.position.z);
            q22_6.transform.position = new Vector3((q22_6.transform.position.x + ((float)(q22_8))), q22_6.transform.position.y, q22_6.transform.position.z);
            q22_7.transform.position = new Vector3((q22_7.transform.position.x + ((float)(q22_8))), q22_7.transform.position.y, q22_7.transform.position.z);
        })));
            t21_3 = new CustomLogicFsm(fsm, 0f, false);
            t21_3.action = ((Action<Fsm>)System.Delegate.Combine(t21_3.action, new Action<Fsm>((Fsm fsm) =>
        {
            fsm.FsmComponent.SendEvent("FINISHED");
        })));
            v4 = System.Linq.Enumerable.ToList<FsmStateAction>(v0.Actions);
            v4.Insert((v4.Count - 1), v3);
            v0.Actions = v4.ToArray();
            k21_1.Actions = RemoveFromArray<FsmStateAction>(k21_1.Actions, 9);
            return true;
        }

        // ---- SavageBeastfly1
        static bool SavageBeastfly1(Fsm fsm)
        {
            Vector3 v1 = default(Vector3);
            FsmState v2 = default(FsmState);
            FsmState k24_1 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            CustomLogicFsm v6 = default(CustomLogicFsm);
            FsmStateAction[] t24_2 = default(FsmStateAction[]);
            FsmTransition[] t24_3 = default(FsmTransition[]);
            FsmTransition t24_4 = default(FsmTransition);
            CustomLogicFsm v7 = default(CustomLogicFsm);
            v1 = fsm.GameObject.transform.position;
            fsm.GameObject.transform.position = new Vector3(61.76f, 39.5f, v1.z);
            fsm.GetState("Init");
            v2 = fsm.GetState("Set HP");
            k24_1 = fsm.GetState("Choice");
            fsm.GetState("Idly Fly Audio?");
            v3 = fsm.GetState("Rematch?");
            v4 = fsm.GetState("Intro Look");
            v5 = fsm.GetState("Intro Roar");
            k24_1.Transitions = RemoveFromArray<FsmTransition>(k24_1.Transitions, 3);
            Act<WaitRandom>(v4, 5).timeMin = ((FsmFloat)(0f));
            Act<WaitRandom>(v4, 5).timeMax = ((FsmFloat)(0f));
            Act<Wait>(v5, 0).time = ((FsmFloat)(0.1f));
            v6 = new CustomLogicFsm(fsm, 0f, false);
            v6.action = ((Action<Fsm>)System.Delegate.Combine(v6.action, new Action<Fsm>((Fsm fsm) =>
        {
            Vector3 q25_0 = default(Vector3);
            GameObject t25_1 = default(GameObject);
            CustomTrigger t25_3 = default(CustomTrigger);
            q25_0 = fsm.GameObject.transform.position;
            t25_1 = CreateTrigger("Ant_19");
            var d25_2 = t25_1.transform.position;
            t25_1.transform.position = new Vector3(43.45f, 39.28f, q25_0.z);
            t25_3 = t25_1.AddComponent<CustomTrigger>();
            t25_3.fsm = fsm;
            t25_3.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t25_3.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            fsm.FsmComponent.SendEvent("TO INTRO LOOK");
        })));
        })));
            t24_2 = new FsmStateAction[1];
            t24_2[0] = v6;
            v3.Actions = t24_2;
            t24_3 = new FsmTransition[1];
            t24_4 = new FsmTransition();
            t24_4.FsmEvent = FsmEvent.GetFsmEvent("TO INTRO LOOK");
            t24_4.ToFsmState = v4;
            t24_3[0] = t24_4;
            v3.Transitions = t24_3;
            v7 = new CustomLogicFsm(fsm, 0f, false);
            v7.action = ((Action<Fsm>)System.Delegate.Combine(v7.action, new Action<Fsm>((Fsm _) =>
        {
            string q27_0 = default(string);
            int q27_1 = default(int);
            PhaseHp[] q27_2 = default(PhaseHp[]);
            HealthManager q27_3 = default(HealthManager);
            System.Collections.IEnumerator q27_4 = default(System.Collections.IEnumerator);
            Transform q27_5 = default(Transform);
            HealthManager q27_6 = default(HealthManager);
            int q27_7 = default(int);
            int q27_8 = default(int);
            int q27_9 = default(int);
            System.IDisposable q27_10 = default(System.IDisposable);
            q27_0 = "Savage Beastfly in Chapel of The Beast";
            q27_1 = EnemyHp.enemies[q27_0].hpFullDict[Mode];
            q27_2 = EnemyHp.enemies[q27_0].phases;
            q27_3 = fsm.GameObject.GetComponent<HealthManager>();
            q27_3.hp = q27_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q27_3, q27_1);
            q27_1 = (q27_1 - q27_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q27_1;
            q27_1 = (q27_1 - q27_2[1].hp);
            fsm.GetFsmInt("P3 HP").Value = q27_1;
            q27_4 = fsm.GameObject.transform.parent.Find("Summon Enemies").GetEnumerator();
            try {
            goto L_26b07;
            L_269bd:;
            q27_5 = ((Transform)q27_4.Current);
            q27_6 = q27_5.GetComponent<HealthManager>();
            if ((q27_3 == null)) goto L_26b07;
            if (!(q27_5.name.StartsWith("Bone Crawler Smn"))) goto L_26a45;
            q27_7 = EnemyHp.enemies["Kilik"].hpFullDict[Mode];
            q27_6.hp = q27_7;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q27_6, q27_7);
            goto L_26b07;
            L_26a45:;
            if (!(q27_5.name.StartsWith("Bone Flyer Smn"))) goto L_26aa7;
            q27_8 = EnemyHp.enemies["Beastfly"].hpFullDict[Mode];
            q27_6.hp = q27_8;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q27_6, q27_8);
            goto L_26b07;
            L_26aa7:;
            if (!(q27_5.name.StartsWith("Bone Circler Vicious Smn"))) goto L_26b07;
            q27_9 = EnemyHp.enemies["Vicious Caranid"].hpFullDict[Mode];
            q27_6.hp = q27_9;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q27_6, q27_9);
            L_26b07:;
            if (q27_4.MoveNext()) goto L_269bd;
            goto L_26b2a;
            } finally {
            q27_10 = (q27_4 as System.IDisposable);
            if (!((object)(q27_10) != null)) goto L_26b29;
            q27_10.Dispose();
            L_26b29:;
            }
            L_26b2a:;
        })));
            v2.Actions = InsertInArray<FsmStateAction>(v2.Actions, v7, v2.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v5.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- SavageBeastfly1BossScene
        static bool SavageBeastfly1BossScene(Fsm fsm)
        {
            fsm.GetState("Init");
            fsm.GetState("Idle").Transitions[1].ToFsmState = null;
            return true;
        }

        // ---- SavageBeastfly1CorpseControl
        static bool SavageBeastfly1CorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            CustomLogicFsm v1 = default(CustomLogicFsm);
            Wait t30_1 = default(Wait);
            Wait v2 = default(Wait);
            FsmState v3 = default(FsmState);
            FsmStateAction[] t30_2 = default(FsmStateAction[]);
            FsmState v4 = default(FsmState);
            FsmStateAction[] t30_3 = default(FsmStateAction[]);
            FsmTransition[] t30_4 = default(FsmTransition[]);
            FsmTransition t30_5 = default(FsmTransition);
            fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v0 = fsm.GetState("Blow");
            fsm.GetState("Land");
            v1 = new CustomLogicFsm(fsm, 0f, false);
            v1.action = ((Action<Fsm>)System.Delegate.Combine(v1.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            t30_1 = new Wait();
            t30_1.time = ((FsmFloat)(waitForBossDeathAnim));
            t30_1.finishEvent = FsmEvent.GetFsmEvent("FINISHED");
            v2 = t30_1;
            v3 = new FsmState(fsm);
            t30_2 = new FsmStateAction[1];
            t30_2[0] = v1;
            v3.Actions = t30_2;
            v4 = new FsmState(fsm);
            t30_3 = new FsmStateAction[1];
            t30_3[0] = v2;
            v4.Actions = t30_3;
            t30_4 = new FsmTransition[1];
            t30_5 = new FsmTransition();
            t30_5.FsmEvent = FsmEvent.GetFsmEvent("FINISHED");
            t30_5.ToFsmState = v3;
            t30_4[0] = t30_5;
            v4.Transitions = t30_4;
            v0.Actions[9].Enabled = false;
            SetTransitionToState(v0, v4, 0);
            return true;
        }

        // ---- SisterSplinter
        static bool SisterSplinter(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k32_1 = default(FsmState);
            FsmState v3 = default(FsmState);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            k32_1 = fsm.GetState("Intro Shake");
            v2 = fsm.GetState("Emerge Antic");
            v3 = fsm.GetState("Roar 4");
            Act<Wait>(k32_1, 1).time = ((FsmFloat)(0f));
            Act<Wait>(v2, 1).time = ((FsmFloat)(0f));
            Act<Wait>(v3, 4).time = ((FsmFloat)(0.1f));
            v4 = new CustomLogicFsm(fsm, 0f, false);
            v4.action = ((Action<Fsm>)System.Delegate.Combine(v4.action, new Action<Fsm>((Fsm _) =>
        {
            string q33_0 = default(string);
            int q33_1 = default(int);
            PhaseHp[] q33_2 = default(PhaseHp[]);
            HealthManager q33_3 = default(HealthManager);
            System.Collections.IEnumerator q33_4 = default(System.Collections.IEnumerator);
            Transform q33_5 = default(Transform);
            HealthManager q33_6 = default(HealthManager);
            int q33_7 = default(int);
            System.IDisposable q33_8 = default(System.IDisposable);
            q33_0 = "Sister Splinter";
            q33_1 = EnemyHp.enemies[q33_0].hpFullDict[Mode];
            q33_2 = EnemyHp.enemies[q33_0].phases;
            q33_3 = fsm.GameObject.GetComponent<HealthManager>();
            q33_3.hp = EnemyHp.enemies[q33_0].hpFullDict[Mode];
            q33_1 = (q33_1 - q33_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q33_1;
            q33_1 = (q33_1 - q33_2[1].hp);
            fsm.GetFsmInt("P3 HP").Value = q33_1;
            q33_4 = fsm.GameObject.transform.parent.Find("Summons").GetEnumerator();
            try {
            goto L_26cac;
            L_26c2c:;
            q33_5 = ((Transform)q33_4.Current);
            q33_6 = q33_5.GetComponent<HealthManager>();
            if ((q33_3 == null)) goto L_26cac;
            if (!(q33_5.name.StartsWith("Stick Insect Flyer"))) goto L_26cac;
            q33_7 = EnemyHp.enemies["Splinterbark"].hpFullDict[Mode];
            q33_6.hp = q33_7;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q33_6, q33_7);
            L_26cac:;
            if (q33_4.MoveNext()) goto L_26c2c;
            goto L_26ccf;
            } finally {
            q33_8 = (q33_4 as System.IDisposable);
            if (!((object)(q33_8) != null)) goto L_26cce;
            q33_8.Dispose();
            L_26cce:;
            }
            L_26ccf:;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v4, v1.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v3.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- SisterSplinterBossScene
        static bool SisterSplinterBossScene(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k35_1 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            k35_1 = fsm.GetState("Init");
            v0 = fsm.GetState("Battle Start");
            v1 = fsm.GetState("Idle");
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BoxCollider2D q36_0 = default(BoxCollider2D);
            q36_0 = Act<FindNamedChild>(fsm.GetState("Init"), 2).storeResult.Value.GetComponent<BoxCollider2D>();
            q36_0.size = new Vector2(26.6f, q36_0.size.y);
        })));
            k35_1.Actions = InsertInArray<FsmStateAction>(k35_1.Actions, v2, 3);
            SetTransitionToState(k35_1, v1, 1);
            SetTransitionToState(v1, v0, 1);
            return true;
        }

        // ---- SisterSplinterApproaches
        static bool SisterSplinterApproaches(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            fsm.GetState("Pause");
            v0 = fsm.GetState("R");
            v1 = fsm.GetState("L");
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            GameObject t38_1 = default(GameObject);
            BoxCollider2D q38_0 = default(BoxCollider2D);
            CustomTrigger t38_2 = default(CustomTrigger);
            t38_1 = new GameObject("TriggerForStartBoss");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(t38_1, UnityEngine.SceneManagement.SceneManager.GetSceneByName("Shellwood_18"));
            t38_1.transform.position = new Vector3(45f, 11f, 0f);
            t38_1.layer = 13;
            q38_0 = t38_1.AddComponent<BoxCollider2D>();
            t38_2 = t38_1.AddComponent<CustomTrigger>();
            t38_2.fsm = fsm;
            q38_0.isTrigger = true;
            q38_0.size = new Vector2(28.3f, 18f);
            t38_2.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t38_2.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            FsmState t39_1 = default(FsmState);
            GameObject q39_0 = default(GameObject);
            GameObject q39_1 = default(GameObject);
            System.Collections.IEnumerator q39_2 = default(System.Collections.IEnumerator);
            GameObject q39_3 = default(GameObject);
            ActivateChildrenOnContact q39_4 = default(ActivateChildrenOnContact);
            System.IDisposable q39_5 = default(System.IDisposable);
            GameObject q39_6 = default(GameObject);
            ActivateChildrenOnContact q39_7 = default(ActivateChildrenOnContact);
            t39_1 = fsm.GetState("Pause");
            q39_0 = Act<FindNamedChild>(t39_1, 0).storeResult.Value;
            q39_1 = Act<FindNamedChild>(t39_1, 1).storeResult.Value;
            q39_2 = q39_0.transform.GetEnumerator();
            try {
            goto L_236db;
            L_23678:;
            q39_3 = ((Transform)q39_2.Current).gameObject;
            if ((q39_3.GetComponent<BoxCollider2D>() == null)) goto L_236db;
            q39_4 = q39_3.GetComponent<ActivateChildrenOnContact>();
            ((UnityEngine.Events.UnityEvent)q39_4.GetType().GetField("onContact", (System.Reflection.BindingFlags)(52)).GetValue(q39_4)).Invoke();
            InvokeMethod.Invoke(q39_4, activateChildOnTrigger, new object[1]);
            L_236db:;
            if (q39_2.MoveNext()) goto L_23678;
            goto L_236f9;
            } finally {
            q39_5 = (q39_2 as System.IDisposable);
            if (!((object)(q39_5) != null)) goto L_236f8;
            q39_5.Dispose();
            L_236f8:;
            }
            L_236f9:;
            q39_2 = q39_1.transform.GetEnumerator();
            try {
            goto L_2376d;
            L_23707:;
            q39_6 = ((Transform)q39_2.Current).gameObject;
            if ((q39_6.GetComponent<BoxCollider2D>() == null)) goto L_2376d;
            q39_7 = q39_6.GetComponent<ActivateChildrenOnContact>();
            ((UnityEngine.Events.UnityEvent)q39_7.GetType().GetField("onContact", (System.Reflection.BindingFlags)(52)).GetValue(q39_7)).Invoke();
            InvokeMethod.Invoke(q39_7, activateChildOnTrigger, new object[1]);
            L_2376d:;
            if (q39_2.MoveNext()) goto L_23707;
            goto L_2378b;
            } finally {
            q39_5 = (q39_2 as System.IDisposable);
            if (!((object)(q39_5) != null)) goto L_2378a;
            q39_5.Dispose();
            L_2378a:;
            }
            L_2378b:;
        })));
        })));
            v0.Actions = InsertInArray<FsmStateAction>(v0.Actions, v2, v0.Actions.Length);
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, v1.Actions.Length);
            return true;
        }

        // ---- SisterSplinterBossReturnScene
        static bool SisterSplinterBossReturnScene(Fsm fsm)
        {
            UnityEngine.Object.Destroy(fsm.GameObject);
            return true;
        }

        // ---- SisterSplinterCorpseControl
        static bool SisterSplinterCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            Wait t41_1 = default(Wait);
            Wait v3 = default(Wait);
            FsmState v4 = default(FsmState);
            FsmStateAction[] t41_2 = default(FsmStateAction[]);
            FsmState v5 = default(FsmState);
            FsmStateAction[] t41_3 = default(FsmStateAction[]);
            FsmTransition[] t41_4 = default(FsmTransition[]);
            FsmTransition t41_5 = default(FsmTransition);
            v0 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            fsm.GetState("Land");
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            t41_1 = new Wait();
            t41_1.time = ((FsmFloat)(waitForBossDeathAnim));
            t41_1.finishEvent = FsmEvent.GetFsmEvent("FINISHED");
            v3 = t41_1;
            v4 = new FsmState(fsm);
            t41_2 = new FsmStateAction[1];
            t41_2[0] = v2;
            v4.Actions = t41_2;
            v5 = new FsmState(fsm);
            t41_3 = new FsmStateAction[1];
            t41_3[0] = v3;
            v5.Actions = t41_3;
            t41_4 = new FsmTransition[1];
            t41_5 = new FsmTransition();
            t41_5.FsmEvent = FsmEvent.GetFsmEvent("FINISHED");
            t41_5.ToFsmState = v4;
            t41_4[0] = t41_5;
            v5.Transitions = t41_4;
            v1.Actions[10].Enabled = false;
            SetTransitionToState(v0, v1, 0);
            SetTransitionToState(v1, v5, 0);
            return true;
        }

        // ---- Widow
        static bool Widow(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k43_1 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            FsmState v6 = default(FsmState);
            FsmState v7 = default(FsmState);
            CustomLogicFsm v8 = default(CustomLogicFsm);
            CustomLogicFsm v9 = default(CustomLogicFsm);
            CustomLogicFsm v10 = default(CustomLogicFsm);
            ReleaseHeroInputFsm t43_2 = default(ReleaseHeroInputFsm);
            FsmStateAction[] k43_3 = default(FsmStateAction[]);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Intro Scream");
            fsm.GetState("Set Rage");
            fsm.GetState("Death Stagger F");
            k43_1 = fsm.GetState("Rage Scream 2");
            v3 = fsm.GetState("Away");
            v4 = fsm.GetState("Hornet Connect");
            v5 = fsm.GetState("Can Bind");
            v6 = fsm.GetState("Final Bind Burst");
            v7 = fsm.GetState("Fade");
            Act<Wait>(v2, 3).time = ((FsmFloat)(0.1f));
            Act<Wait>(k43_1, 1).time = ((FsmFloat)(0.1f));
            Act<Wait>(v3, 1).time = ((FsmFloat)(0.01f));
            v8 = new CustomLogicFsm(fsm, 0f, false);
            v8.action = ((Action<Fsm>)System.Delegate.Combine(v8.action, new Action<Fsm>((Fsm fsm) =>
        {
            fsm.FsmComponent.SendEvent("BIND");
        })));
            v9 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v9.action = ((Action<Fsm>)System.Delegate.Combine(v9.action, new Action<Fsm>((Fsm fsm) =>
        {
            GameCameras.instance.HUDIn();
            PlayerData.instance.disableInventory = false;
            BossDead();
        })));
            v4.Actions = RemoveFromArray<FsmStateAction>(v4.Actions, 10);
            v5.Actions = RemoveFromArray<FsmStateAction>(v5.Actions, 1);
            SetTransitionToState(v5, v6, 0);
            v5.Actions = InsertInArray<FsmStateAction>(v5.Actions, v8, v5.Actions.Length);
            v7.Actions = InsertInArray<FsmStateAction>(v7.Actions, v9, v7.Actions.Length);
            v10 = new CustomLogicFsm(fsm, 0f, false);
            v10.action = ((Action<Fsm>)System.Delegate.Combine(v10.action, new Action<Fsm>((Fsm _) =>
        {
            string q46_0 = default(string);
            int q46_1 = default(int);
            PhaseHp[] q46_2 = default(PhaseHp[]);
            HealthManager q46_3 = default(HealthManager);
            q46_0 = "Widow";
            q46_1 = EnemyHp.enemies[q46_0].hpFullDict[Mode];
            q46_2 = EnemyHp.enemies[q46_0].phases;
            q46_3 = fsm.GameObject.GetComponent<HealthManager>();
            q46_3.hp = EnemyHp.enemies[q46_0].hpFullDict[Mode];
            q46_1 = (q46_1 - q46_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q46_1;
            q46_1 = (q46_1 - q46_2[1].hp);
            fsm.GetFsmInt("P3 HP").Value = q46_1;
            FSMUtility.LocateMyFSM(fsm.GameObject, "Fake Death").Fsm.GetFsmInt("P3 HP").Value = q46_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v10, v1.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v2.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(k43_1.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            k43_3 = v2.Actions;
            t43_2 = new ReleaseHeroInputFsm();
            t43_2.onExit = true;
            t43_2.reason = "Widow: Intro Scream ended";
            v2.Actions = InsertInArray<FsmStateAction>(k43_3, t43_2, v2.Actions.Length);
            ((ClearHeroEffects)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v4.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(ClearHeroEffects) == i.GetType());
        }))).Enabled = false;
            return true;
        }

        // ---- WidowBossScene
        static bool WidowBossScene(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k50_1 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            fsm.GetState("Init");
            k50_1 = fsm.GetState("Spinner Look");
            v0 = fsm.GetState("Spinner Away");
            v1 = fsm.GetState("Check State");
            v2 = fsm.GetState("State 1");
            Act<Wait>(k50_1, 2).time = ((FsmFloat)(0f));
            Act<Wait>(v0, 0).time = ((FsmFloat)(0.01f));
            SetTransitionToState(v1, v2, 0);
            SetTransitionToState(v1, v2, 2);
            return true;
        }

        // ---- WidowLever
        static bool WidowLever(Fsm fsm)
        {
            fsm.GameObject.SetActive(false);
            return true;
        }

        // ---- Broodmother
        static bool Broodmother(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState k52_1 = default(FsmState);
            CustomLogicFsm t52_2 = default(CustomLogicFsm);
            Plugin.PhaseAt(fsm.GetState("Init"), "P2 HP", 375, "Broodmother");   // 475 + 375
            k52_1 = fsm.GetState("Entry Antic");
            v1 = fsm.GetState("Roar");
            fsm.GetState("Dormant");
            Act<Wait>(k52_1, 5).time = ((FsmFloat)(0.01f));
            Act<Wait>(v1, 8).time = ((FsmFloat)(0.1f));
            t52_2 = new CustomLogicFsm(fsm, 0f, false);
            t52_2.action = ((Action<Fsm>)System.Delegate.Combine(t52_2.action, new Action<Fsm>((Fsm _) =>
        {
            string q53_0 = default(string);
            int q53_1 = default(int);
            PhaseHp[] q53_2 = default(PhaseHp[]);
            HealthManager q53_3 = default(HealthManager);
            q53_0 = "Broodmother";
            q53_1 = EnemyHp.enemies[q53_0].hpFullDict[Mode];
            q53_2 = EnemyHp.enemies[q53_0].phases;
            q53_3 = fsm.GameObject.GetComponent<HealthManager>();
            q53_3.hp = EnemyHp.enemies[q53_0].hpFullDict[Mode];
            q53_1 = (q53_1 - q53_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q53_1;
        })));
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v1.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- BroodmotherCorpseControl
        static bool BroodmotherCorpseControl(Fsm fsm)
        {
            FsmState k55_1 = default(FsmState);
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            k55_1 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v0 = fsm.GetState("Blow");
            v1 = fsm.GetState("Land");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v0.Actions[7].Enabled = false;
            SetTransitionToState(k55_1, v0, 0);
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, v1.Actions.Length);
            v1.Transitions = new FsmTransition[0];
            return true;
        }

        // ---- BroodmotherBGControl
        static bool BroodmotherBGControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            CustomLogicFsm v1 = default(CustomLogicFsm);
            v0 = fsm.GetState("Opened");
            v1 = new CustomLogicFsm(fsm, 0f, false);
            v1.action = ((Action<Fsm>)System.Delegate.Combine(v1.action, new Action<Fsm>((Fsm fsm) =>
        {
            BattleScene t58_1 = default(BattleScene);
            Vector3 q58_0 = default(Vector3);
            GameObject t58_2 = default(GameObject);
            CustomTrigger t58_4 = default(CustomTrigger);
            t58_1 = fsm.GameObject.transform.parent.parent.gameObject.GetComponent<BattleScene>();
            t58_1.battleStartPause = 0f;
            t58_1.waves.RemoveRange(0, 3);
            t58_1.waves[0].startDelay = 0f;
            q58_0 = fsm.GameObject.transform.position;
            t58_2 = CreateTrigger("Slab_16b");
            var d58_3 = t58_2.transform.position;
            t58_2.transform.position = new Vector3(q58_0.x, q58_0.y, q58_0.z);
            t58_4 = t58_2.AddComponent<CustomTrigger>();
            t58_4.fsm = fsm;
            t58_4.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t58_4.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            fsm.GameObject.transform.parent.parent.gameObject.GetComponent<BattleScene>().StartBattle();
        })));
        })));
            v0.Actions = InsertInArray<FsmStateAction>(v0.Actions, v1, v0.Actions.Length);
            return true;
        }

        // ---- CogDancersBossScene
        static bool CogDancersBossScene(Fsm fsm)
        {
            FsmState k60_1 = default(FsmState);
            FsmState k60_2 = default(FsmState);
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            fsm.GetState("Init");
            k60_1 = fsm.GetState("Gates Close");
            k60_2 = fsm.GetState("Wait");
            fsm.GetState("Rotation Sequence");
            v0 = fsm.GetState("Check");
            v1 = fsm.GetState("Undefeated");
            Act<Wait>(k60_2, 4).time = ((FsmFloat)(0.1f));
            Act<Wait>(k60_2, 7).time = ((FsmFloat)(0.1f));
            Act<Wait>(k60_1, 2).time = ((FsmFloat)(0.01f));
            SetTransitionToState(v0, v1, 0);
            return true;
        }

        // ---- CogDancersDancerControl
        static bool CogDancersDancerControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            FsmState v6 = default(FsmState);
            FsmState v7 = default(FsmState);
            FsmState v8 = default(FsmState);
            FsmState v9 = default(FsmState);
            FsmState v10 = default(FsmState);
            FsmState k61_1 = default(FsmState);
            FsmState v11 = default(FsmState);
            FsmState v12 = default(FsmState);
            CustomLogicFsm v13 = default(CustomLogicFsm);
            FsmStateAction[] t61_2 = default(FsmStateAction[]);
            List<FsmTransition> v14 = default(List<FsmTransition>);
            FsmTransition t61_3 = default(FsmTransition);
            CustomLogicFsm v15 = default(CustomLogicFsm);
            CustomLogicFsm v16 = default(CustomLogicFsm);
            FsmStateAction[] t61_4 = default(FsmStateAction[]);
            CustomLogicFsm v17 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Dormant");
            v3 = fsm.GetState("Gate Close");
            v4 = fsm.GetState("Beat Start Pause");
            v5 = fsm.GetState("Pendulum Prepare");
            v6 = fsm.GetState("Beat Start");
            v7 = fsm.GetState("Death Pause");
            v8 = fsm.GetState("Return Dancers");
            v9 = fsm.GetState("Dancers Stunned");
            k61_1 = fsm.GetState("Light Open");
            v10 = fsm.GetState("End");
            v11 = fsm.GetState("Windup 4");
            v12 = fsm.GetState("Final Kill");
            Act<EaseFloat>(k61_1, 3).time = ((FsmFloat)(0.01f));
            Act<SendEventByName>(v2, 1).delay = ((FsmFloat)(0.01f));
            Act<Wait>(v3, 2).time = ((FsmFloat)(0.01f));
            Act<WaitBool>(v3, 3).time = ((FsmFloat)(0.01f));
            Act<Wait>(v4, 4).time = ((FsmFloat)(0.01f));
            Act<Wait>(v5, 3).time = ((FsmFloat)(0.01f));
            Act<Wait>(v6, 1).time = ((FsmFloat)(0.01f));
            Act<WaitBool>(v6, 2).time = ((FsmFloat)(0.01f));
            Act<Wait>(v7, 2).time = ((FsmFloat)(0.01f));
            Act<Wait>(v8, 4).time = ((FsmFloat)(0.3f));
            Act<Wait>(v9, 6).time = ((FsmFloat)(0.3f));
            v13 = new CustomLogicFsm(fsm, waitForBossDeathAnim, false);
            v13.action = ((Action<Fsm>)System.Delegate.Combine(v13.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v12.Actions[2].Enabled = false;
            t61_2 = new FsmStateAction[1];
            t61_2[0] = v13;
            v10.Actions = t61_2;
            v3.Actions = RemoveFromArray<FsmStateAction>(v3.Actions, 2);
            v3.Actions = RemoveFromArray<FsmStateAction>(v3.Actions, 2);
            v14 = System.Linq.Enumerable.ToList<FsmTransition>(v11.Transitions);
            t61_3 = new FsmTransition();
            t61_3.FsmEvent = FsmEvent.GetFsmEvent("FINISHED");
            t61_3.ToFsmState = v11;
            v14.Add(t61_3);
            v11.Transitions = v14.ToArray();
            v15 = new CustomLogicFsm(fsm, 0.05f, false);
            v15.action = ((Action<Fsm>)System.Delegate.Combine(v15.action, new Action<Fsm>((Fsm fsm) =>
        {
            fsm.FsmComponent.SendEvent("FINISHED");
        })));
            v16 = new CustomLogicFsm(fsm, 0f, false);
            v16.action = ((Action<Fsm>)System.Delegate.Combine(v16.action, new Action<Fsm>((Fsm fsm) =>
        {
            GameObject t64_1 = default(GameObject);
            CustomTrigger t64_3 = default(CustomTrigger);
            t64_1 = CreateTrigger("Cog_Dancers_boss");
            var d64_2 = t64_1.transform.position;
            t64_1.transform.position = new Vector3(37.14f, 4.6f, 0f);
            t64_3 = t64_1.AddComponent<CustomTrigger>();
            t64_3.fsm = fsm;
            t64_3.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t64_3.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            fsm.FsmComponent.SendEvent("ENTER");
        })));
        })));
            t61_4 = new FsmStateAction[1];
            t61_4[0] = v16;
            v2.Actions = t61_4;
            v11.Actions = InsertInArray<FsmStateAction>(v11.Actions, v15, v11.Actions.Length);
            v17 = new CustomLogicFsm(fsm, 0f, false);
            v17.action = ((Action<Fsm>)System.Delegate.Combine(v17.action, new Action<Fsm>((Fsm _) =>
        {
            string q66_0 = default(string);
            int q66_1 = default(int);
            PhaseHp[] q66_2 = default(PhaseHp[]);
            q66_0 = "Cogwork Dancers";
            q66_1 = EnemyHp.enemies[q66_0].hpFullDict[Mode];
            q66_2 = EnemyHp.enemies[q66_0].phases;
            fsm.GameObject.GetComponent<HealthManager>();
            q66_1 = q66_2[0].hp;
            fsm.GetFsmInt("Phase 1 HP").Value = q66_1;
            q66_1 = q66_2[1].hp;
            fsm.GetFsmInt("Phase 2 HP").Value = q66_1;
            q66_1 = q66_2[2].hp;
            fsm.GetFsmInt("Phase 3 HP").Value = q66_1;
            q66_1 = q66_2[3].hp;
            fsm.GetFsmInt("Phase 4 HP").Value = q66_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v17, 0);
            return true;
        }

        // ---- CogDancersDancerAB
        static bool CogDancersDancerAB(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState k67_1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            FsmState v6 = default(FsmState);
            FsmState v7 = default(FsmState);
            FsmState v8 = default(FsmState);
            FsmState v9 = default(FsmState);
            FsmState k67_2 = default(FsmState);
            fsm.GetState("Init");
            v0 = fsm.GetState("Do Roar");
            v1 = fsm.GetState("Sub Roar");
            k67_1 = fsm.GetState("Death Steam");
            fsm.GetState("Stun Stagger");
            fsm.GetState("Stun Out of Combo");
            v2 = fsm.GetState("Death Stagger");
            v3 = fsm.GetState("Windup");
            v4 = fsm.GetState("Windup OB");
            v5 = fsm.GetState("OB Pause");
            v6 = fsm.GetState("Emerge");
            fsm.GetState("Rest");
            v7 = fsm.GetState("Return To Rest");
            v8 = fsm.GetState("Return 2");
            k67_2 = fsm.GetState("First Windup?");
            v9 = fsm.GetState("First Windup? OB");
            fsm.GetState("Death Blow");
            Act<IntCompare>(k67_2, 0).integer2 = ((FsmInt)(1));
            Act<IntCompare>(v9, 0).integer2 = ((FsmInt)(1));
            Act<SendEventByName>(k67_1, 5).delay = ((FsmFloat)(0f));
            Act<SendEventByName>(v2, 3).delay = ((FsmFloat)(0f));
            Act<SetRandomAudioClipFromTable>(k67_1, 7).delay = ((FsmFloat)(0f));
            Act<AnimatePositionTo>(v7, 7).speed = ((FsmFloat)(1e+01f));
            Act<AnimatePositionTo>(v8, 0).speed = ((FsmFloat)(1e+01f));
            Act<AnimatePositionTo>(v6, 11).speed = ((FsmFloat)(2f));
            Act<Wait>(v0, 3).time = ((FsmFloat)(0.1f));
            Act<Wait>(v1, 2).time = ((FsmFloat)(0.1f));
            Act<Wait>(k67_1, 2).time = ((FsmFloat)(0.4f));
            Act<Wait>(v3, 3).time = ((FsmFloat)(0.1f));
            Act<Wait>(v4, 3).time = ((FsmFloat)(0.1f));
            Act<Wait>(v5, 0).time = ((FsmFloat)(0f));
            k67_1.Actions = RemoveFromArray<FsmStateAction>(k67_1.Actions, 4);
            k67_1.Actions = RemoveFromArray<FsmStateAction>(k67_1.Actions, 3);
            k67_1.Actions = RemoveFromArray<FsmStateAction>(k67_1.Actions, 2);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v0.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- DustChef
        static bool DustChef(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            CustomLogicFsm v3 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            fsm.GetState("Entry Roar");
            Act<Wait>(fsm.GetState("Entry Antic"), 3).time = ((FsmFloat)(0.1f));
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BattleScene t70_1 = default(BattleScene);
            System.Collections.IEnumerator q70_1 = default(System.Collections.IEnumerator);
            Transform q70_2 = default(Transform);
            System.IDisposable q70_3 = default(System.IDisposable);
            GameObject t70_2 = default(GameObject);
            Vector3 q70_0 = default(Vector3);
            CustomTrigger t70_3 = default(CustomTrigger);
            t70_1 = Act<GetGrandParent>(fsm.GetState("Init"), 0).storeResult.Value.GetComponent<BattleScene>();
            t70_1.battleStartPause = 0.25f;
            t70_1.battleStartEventRegister = "BATTLE LOCK";
            t70_1.waves.RemoveAt(0);
            t70_1.waves[0].startDelay = 0f;
            q70_1 = t70_1.gameObject.transform.GetEnumerator();
            try {
            goto L_23b1a;
            L_23ac8:;
            q70_2 = ((Transform)q70_1.Current);
            if (!(q70_2.gameObject.name == "Wave 1")) goto L_23af7;
            q70_2.gameObject.SetActive(false);
            L_23af7:;
            if (!(q70_2.gameObject.name == "Roachkeeper Chef Tiny (2)")) goto L_23b1a;
            q70_2.gameObject.SetActive(false);
            L_23b1a:;
            if (q70_1.MoveNext()) goto L_23ac8;
            goto L_23b35;
            } finally {
            q70_3 = (q70_1 as System.IDisposable);
            if (!((object)(q70_3) != null)) goto L_23b34;
            q70_3.Dispose();
            L_23b34:;
            }
            L_23b35:;
            t70_2 = CreateTrigger("Dust_Chef");
            q70_0 = t70_2.transform.position;
            t70_2.transform.position = new Vector3(42.45f, 39.28f, q70_0.z);
            t70_3 = t70_2.AddComponent<CustomTrigger>();
            t70_3.fsm = fsm;
            t70_3.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t70_3.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            BattleScene k71_1 = default(BattleScene);
            k71_1 = Act<GetGrandParent>(fsm.GetState("Init"), 0).storeResult.Value.GetComponent<BattleScene>();
            PlayMakerFSM.BroadcastEvent("BG CLOSE");
            k71_1.StartBattle();
        })));
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, (v1.Actions.Length - 1));
            v3 = new CustomLogicFsm(fsm, 0f, false);
            v3.action = ((Action<Fsm>)System.Delegate.Combine(v3.action, new Action<Fsm>((Fsm _) =>
        {
            string q72_0 = default(string);
            int q72_1 = default(int);
            PhaseHp[] q72_2 = default(PhaseHp[]);
            HealthManager q72_3 = default(HealthManager);
            q72_0 = "Disgraced Chef Lugoli";
            q72_1 = EnemyHp.enemies[q72_0].hpFullDict[Mode];
            q72_2 = EnemyHp.enemies[q72_0].phases;
            q72_3 = fsm.GameObject.GetComponent<HealthManager>();
            q72_3.hp = q72_1;
            q72_1 = (q72_1 - q72_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q72_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v3, v1.Actions.Length);
            return true;
        }

        // ---- DustChefKitchenGong
        static bool DustChefKitchenGong(Fsm fsm)
        {
            fsm.GameObject.transform.parent.gameObject.SetActive(false);
            return true;
        }

        // ---- DustChefCorpseControl
        static bool DustChefCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            FsmState k74_1 = default(FsmState);
            v0 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            fsm.GetState("Land");
            k74_1 = fsm.GetState("Splash In");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v1.Actions[3].Enabled = false;
            k74_1.Actions[2].Enabled = false;
            SetTransitionToState(v0, v1, 0);
            k74_1.Actions = InsertInArray<FsmStateAction>(k74_1.Actions, v2, 0);
            return true;
        }

        // ---- DustChefGongHitReaction
        static bool DustChefGongHitReaction(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k76_1 = default(FsmState);
            k76_1 = fsm.GetState("Init");
            v0 = fsm.GetState("Wait For Hit");
            SetTransitionToState(k76_1, v0, 1);
            return true;
        }

        // ---- FatherOfFlame
        static bool FatherOfFlame(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            FsmState v6 = default(FsmState);
            FsmState v7 = default(FsmState);
            FsmState v8 = default(FsmState);
            FsmState v9 = default(FsmState);
            CustomLogicFsm v10 = default(CustomLogicFsm);
            FsmStateAction[] t77_1 = default(FsmStateAction[]);
            CustomLogicFsm v11 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Set HP");
            v3 = fsm.GetState("Intro");
            fsm.GetState("Broken Pause");
            v4 = fsm.GetState("Flare Up");
            v5 = fsm.GetState("Body Burn");
            v6 = fsm.GetState("Core Land");
            v7 = fsm.GetState("Core Steam");
            v8 = fsm.GetState("Core Explode");
            v9 = fsm.GetState("Award");
            Act<Wait>(v2, 9).time = ((FsmFloat)(0f));
            Act<Wait>(v3, 3).time = ((FsmFloat)(0.5f));
            Act<Wait>(v3, 6).time = ((FsmFloat)(0.1f));
            Act<Wait>(v3, 17).time = ((FsmFloat)(0.1f));
            Act<Wait>(v3, 20).time = ((FsmFloat)(0.1f));
            Act<Wait>(v4, 11).time = ((FsmFloat)(0.5f));
            v10 = new CustomLogicFsm(fsm, waitForBossDeathAnim, false);
            v10.action = ((Action<Fsm>)System.Delegate.Combine(v10.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v3.Actions[9].Enabled = false;
            v8.Actions[11].Enabled = false;
            v1.Actions = RemoveFromArray<FsmStateAction>(v1.Actions, 40);
            v5.Actions = RemoveFromArray<FsmStateAction>(v5.Actions, 9);
            v6.Actions = RemoveFromArray<FsmStateAction>(v6.Actions, 3);
            v7.Actions = RemoveFromArray<FsmStateAction>(v7.Actions, 4);
            v8.Actions = RemoveFromArray<FsmStateAction>(v8.Actions, 13);
            t77_1 = new FsmStateAction[1];
            t77_1[0] = v10;
            v9.Actions = t77_1;
            v9.Transitions = new FsmTransition[0];
            SetTransitionToState(v1, v2, 1);
            v11 = new CustomLogicFsm(fsm, 0f, false);
            v11.action = ((Action<Fsm>)System.Delegate.Combine(v11.action, new Action<Fsm>((Fsm _) =>
        {
            string q79_0 = default(string);
            PhaseHp[] q79_1 = default(PhaseHp[]);
            int q79_2 = default(int);
            q79_0 = "Father of the Flame";
            var d79_1 = EnemyHp.enemies[q79_0].hpFullDict[Mode];
            q79_1 = EnemyHp.enemies[q79_0].phases;
            fsm.GameObject.GetComponent<HealthManager>();
            FSMUtility.LocateMyFSM(fsm.GetFsmGameObject("Brazier Arm BL").Value, "wisp_brazier_arm").Fsm.GetFsmInt("HP").Value = q79_1[0].hp;
            FSMUtility.LocateMyFSM(fsm.GetFsmGameObject("Brazier Arm TL").Value, "wisp_brazier_arm").Fsm.GetFsmInt("HP").Value = q79_1[1].hp;
            FSMUtility.LocateMyFSM(fsm.GetFsmGameObject("Brazier Arm TR").Value, "wisp_brazier_arm").Fsm.GetFsmInt("HP").Value = q79_1[2].hp;
            FSMUtility.LocateMyFSM(fsm.GetFsmGameObject("Brazier Arm BR").Value, "wisp_brazier_arm").Fsm.GetFsmInt("HP").Value = q79_1[3].hp;
            q79_2 = (((q79_1[0].hp + q79_1[1].hp) + q79_1[2].hp) + q79_1[3].hp);
            fsm.GetFsmInt("Lanterns Total HP").Value = q79_2;
            fsm.GetFsmInt("Lanterns Half HP").Value = q79_1[4].hp;
            FSMUtility.LocateMyFSM(fsm.GameObject, "Take Damage").Fsm.GetFsmInt("HP").Value = q79_1[5].hp;
        })));
            v2.Actions = InsertInArray<FsmStateAction>(v2.Actions, v11, 9);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v3.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- FatherOfFlameGateControl
        static bool FatherOfFlameGateControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k81_1 = default(FsmState);
            k81_1 = fsm.GetState("Pause");
            v0 = fsm.GetState("Close 1");
            SetTransitionToState(k81_1, v0, 0);
            return true;
        }

        // ---- FirstSinner
        static bool FirstSinner(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            FsmState v6 = default(FsmState);
            CustomLogicFsm v7 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            fsm.GetState("Dormant");
            v2 = fsm.GetState("Intro Wave");
            v3 = fsm.GetState("Intro Stand");
            v4 = fsm.GetState("Roar");
            v5 = fsm.GetState("P2 Tele Pause");
            v6 = fsm.GetState("P2 Roar");
            if (((object)(v1) != null)) goto L_10b4c;
            return true;
            L_10b4c:;
            Act<Wait>(v2, 7).time = ((FsmFloat)(0.01f));
            Act<Wait>(v3, 2).time = ((FsmFloat)(0.01f));
            Act<Wait>(v4, 4).time = ((FsmFloat)(0.1f));
            Act<Wait>(v5, 1).time = ((FsmFloat)(0f));
            Act<Wait>(v6, 5).time = ((FsmFloat)(1f));
            v7 = new CustomLogicFsm(fsm, 0f, false);
            v7.action = ((Action<Fsm>)System.Delegate.Combine(v7.action, new Action<Fsm>((Fsm _) =>
        {
            string q83_0 = default(string);
            int q83_1 = default(int);
            PhaseHp[] q83_2 = default(PhaseHp[]);
            HealthManager q83_3 = default(HealthManager);
            q83_0 = "First Sinner";
            q83_1 = EnemyHp.enemies[q83_0].hpFullDict[Mode];
            q83_2 = EnemyHp.enemies[q83_0].phases;
            q83_3 = fsm.GameObject.GetComponent<HealthManager>();
            q83_3.hp = q83_1;
            fsm.GetFsmInt("Bind Heal Amount").Value = ((int)((((float)(q83_1)) * 0.1f)));
            q83_1 = (q83_1 - q83_2[0].hp);
            fsm.GetFsmInt("Can Bind HP").Value = q83_1;
            q83_1 = (q83_1 - q83_2[1].hp);
            fsm.GetFsmInt("P2 HP").Value = q83_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v7, 13);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v4.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- FirstSinnerInspection
        static bool FirstSinnerInspection(Fsm fsm)
        {
            FsmState init = default(FsmState);
            CustomWaitConditionFsm waitEvent = default(CustomWaitConditionFsm);
            FsmState v1 = default(FsmState);
            FsmState k85_1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            FsmTransition[] t85_2 = default(FsmTransition[]);
            FsmTransition t85_3 = default(FsmTransition);
            init = fsm.GetState("Init");
            fsm.GetState("Bind Start");
            fsm.GetState("Blow Start");
            fsm.GetState("Bind");
            v1 = fsm.GetState("Break Out");
            fsm.GetState("Intro Land");
            k85_1 = fsm.GetState("Set Respawn");
            Act<Wait>(v1, 16).time = ((FsmFloat)(0.01f));
            waitEvent = new CustomWaitConditionFsm();
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            GameObject t86_1 = default(GameObject);
            Vector3 q86_0 = default(Vector3);
            CustomTrigger t86_2 = default(CustomTrigger);
            Act<FindChild>(init, 13).storeResult.Value.SetActive(false);
            t86_1 = CreateTrigger("Slab_10b");
            q86_0 = t86_1.transform.position;
            t86_1.transform.position = new Vector3(48.7f, 11f, q86_0.z);
            t86_2 = t86_1.AddComponent<CustomTrigger>();
            t86_2.fsm = fsm;
            t86_2.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t86_2.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            waitEvent.Finish();
        })));
        })));
            init.Actions = InsertInArray<FsmStateAction>(init.Actions, v2, (init.Actions.Length - 1));
            init.Actions = InsertInArray<FsmStateAction>(init.Actions, waitEvent, (init.Actions.Length - 1));
            v1.Actions = RemoveFromArray<FsmStateAction>(v1.Actions, 12);
            k85_1.Actions = RemoveFromArray<FsmStateAction>(k85_1.Actions, 1);
            t85_2 = new FsmTransition[1];
            t85_3 = new FsmTransition();
            t85_3.FsmEvent = FsmEvent.GetFsmEvent("FINISHED");
            t85_3.ToFsmState = v1;
            t85_2[0] = t85_3;
            init.Transitions = t85_2;
            UnityEngine.Object.DestroyImmediate(fsm.FsmComponent.gameObject.GetComponent<PlayMakerNPC>());
            return true;
        }

        // ---- FirstSinnerBossSceneOutro
        static bool FirstSinnerBossSceneOutro(Fsm fsm)
        {
            fsm.GetState("Init");
            Act<Wait>(fsm.GetState("Pause"), 0).time = ((FsmFloat)(0.01f));
            return true;
        }

        // ---- FirstSinnerCorpseControl
        static bool FirstSinnerCorpseControl(Fsm fsm)
        {
            FsmState k89_1 = default(FsmState);
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            FsmStateAction[] t89_2 = default(FsmStateAction[]);
            k89_1 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v0 = fsm.GetState("Blow");
            v1 = fsm.GetState("Activate Spire NPC");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            SetTransitionToState(k89_1, v0, 0);
            v0.Actions = RemoveFromArray<FsmStateAction>(v0.Actions, 6);
            t89_2 = new FsmStateAction[1];
            t89_2[0] = v2;
            v1.Actions = t89_2;
            v1.Transitions = new FsmTransition[0];
            return true;
        }

        // ---- ForebrothersSignisAndGronBossScene
        static bool ForebrothersSignisAndGronBossScene(Fsm fsm)
        {
            FsmState init = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            FsmState k91_1 = default(FsmState);
            init = fsm.GetState("Init");
            v1 = fsm.GetState("Battle Ready");
            k91_1 = fsm.GetState("End Pause");
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            Act<FindNamedChild>(init, 11).storeResult.Value.SetActive(false);
        })));
            k91_1.Actions[5].Enabled = false;
            init.Actions = InsertInArray<FsmStateAction>(init.Actions, v2, (init.Actions.Length - 1));
            SetTransitionToState(init, v1, 1);
            return true;
        }

        // ---- ForebrothersSignisAndGronSlasher
        static bool ForebrothersSignisAndGronSlasher(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            Vector3 v3 = default(Vector3);
            FsmState k93_1 = default(FsmState);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            FsmState k93_2 = default(FsmState);
            CustomLogicFsm v5 = default(CustomLogicFsm);
            CustomLogicFsm v6 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Start Range Check");
            k93_1 = fsm.GetState("Roar");
            v3 = fsm.GameObject.transform.localScale;
            fsm.GameObject.transform.localScale = new Vector3(1f, v3.y, v3.z);
            v4 = new CustomLogicFsm(fsm, 0f, false);
            v4.action = ((Action<Fsm>)System.Delegate.Combine(v4.action, new Action<Fsm>((Fsm fsm) =>
        {
            Vector3 q94_0 = default(Vector3);
            System.Collections.IEnumerator q94_1 = default(System.Collections.IEnumerator);
            Transform q94_2 = default(Transform);
            Vector3 q94_3 = default(Vector3);
            System.IDisposable q94_4 = default(System.IDisposable);
            q94_0 = fsm.GameObject.transform.position;
            fsm.GameObject.transform.position = new Vector3(39f, q94_0.y, q94_0.z);
            q94_1 = fsm.GameObject.transform.GetEnumerator();
            try {
            goto L_23cfa;
            L_23c9e:;
            q94_2 = ((Transform)q94_1.Current);
            if (!(q94_2.gameObject.name == "Start Range")) goto L_23cfa;
            q94_3 = q94_2.gameObject.transform.position;
            q94_2.gameObject.transform.position = new Vector3(27f, q94_3.y, q94_3.z);
            goto L_23d18;
            L_23cfa:;
            if (q94_1.MoveNext()) goto L_23c9e;
            goto L_23d18;
            } finally {
            q94_4 = (q94_1 as System.IDisposable);
            if (!((object)(q94_4) != null)) goto L_23d17;
            q94_4.Dispose();
            L_23d17:;
            }
            L_23d18:;
        })));
            Act<Wait>(k93_1, 4).time = ((FsmFloat)(0.1f));
            SetTransitionToState(v1, v2, 0);
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v4, (v1.Actions.Length - 1));
            fsm.GetState("Death Stagger");
            k93_2 = fsm.GetState("Death Fly");
            fsm.GetState("Lava Burst");
            v5 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v5.action = ((Action<Fsm>)System.Delegate.Combine(v5.action, new Action<Fsm>((Fsm fsm) =>
        {
            System.Collections.IEnumerator q95_0 = default(System.Collections.IEnumerator);
            Transform q95_1 = default(Transform);
            System.IDisposable q95_2 = default(System.IDisposable);
            q95_0 = fsm.GameObject.transform.parent.GetEnumerator();
            try {
            goto L_23d8d;
            L_23d50:;
            q95_1 = ((Transform)q95_0.Current);
            if (!(q95_1.name == "Dock Guard Thrower")) goto L_23d8d;
            if (q95_1.gameObject.GetComponent<HealthManager>().hp >= 1) goto L_23d8b;
            BossDead();
            L_23d8b:;
            goto L_23da8;
            L_23d8d:;
            if (q95_0.MoveNext()) goto L_23d50;
            goto L_23da8;
            } finally {
            q95_2 = (q95_0 as System.IDisposable);
            if (!((object)(q95_2) != null)) goto L_23da7;
            q95_2.Dispose();
            L_23da7:;
            }
            L_23da8:;
        })));
            k93_2.Actions = InsertInArray<FsmStateAction>(k93_2.Actions, v5, 0);
            v6 = new CustomLogicFsm(fsm, 0f, false);
            v6.action = ((Action<Fsm>)System.Delegate.Combine(v6.action, new Action<Fsm>((Fsm _) =>
        {
            string q96_0 = default(string);
            int q96_1 = default(int);
            PhaseHp[] q96_2 = default(PhaseHp[]);
            HealthManager q96_3 = default(HealthManager);
            Transform q96_4 = default(Transform);
            Transform k96_1 = default(Transform);
            System.Collections.IEnumerator q96_5 = default(System.Collections.IEnumerator);
            Transform q96_6 = default(Transform);
            HealthManager q96_7 = default(HealthManager);
            int q96_8 = default(int);
            int q96_9 = default(int);
            System.IDisposable q96_10 = default(System.IDisposable);
            Transform q96_11 = default(Transform);
            HealthManager q96_12 = default(HealthManager);
            int q96_13 = default(int);
            int q96_14 = default(int);
            q96_0 = "Forebrothers_Sigins";
            q96_1 = EnemyHp.enemies[q96_0].hpFullDict[Mode];
            q96_2 = EnemyHp.enemies[q96_0].phases;
            q96_3 = fsm.GameObject.GetComponent<HealthManager>();
            q96_3.hp = q96_1;
            q96_1 = (q96_1 - q96_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q96_1;
            q96_1 = (q96_1 - q96_2[1].hp);
            fsm.GetFsmInt("P3 HP").Value = q96_1;
            q96_1 = (q96_1 - q96_2[2].hp);
            fsm.GetFsmInt("P4 HP").Value = q96_1;
            k96_1 = fsm.GameObject.transform.parent.Find("Minions");
            q96_4 = fsm.GameObject.transform.parent.Find("Minions 2");
            q96_5 = k96_1.GetEnumerator();
            try {
            goto L_27592;
            L_274ad:;
            q96_6 = ((Transform)q96_5.Current);
            q96_7 = q96_6.GetComponent<HealthManager>();
            if ((q96_3 == null)) goto L_27592;
            if (!(q96_6.name.StartsWith("Dock Flyer"))) goto L_27532;
            q96_8 = EnemyHp.enemies["Flintstone Flyer"].hpFullDict[Mode];
            q96_7.hp = q96_8;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q96_7, q96_8);
            goto L_27592;
            L_27532:;
            if (!(q96_6.name.StartsWith("Shield Dockworker"))) goto L_27592;
            q96_9 = EnemyHp.enemies["Smokerock Sifter"].hpFullDict[Mode];
            q96_7.hp = q96_9;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q96_7, q96_9);
            L_27592:;
            if (q96_5.MoveNext()) goto L_274ad;
            goto L_275b5;
            } finally {
            q96_10 = (q96_5 as System.IDisposable);
            if (!((object)(q96_10) != null)) goto L_275b4;
            q96_10.Dispose();
            L_275b4:;
            }
            L_275b5:;
            q96_5 = q96_4.GetEnumerator();
            try {
            goto L_276a8;
            L_275c3:;
            q96_11 = ((Transform)q96_5.Current);
            q96_12 = q96_11.GetComponent<HealthManager>();
            if ((q96_3 == null)) goto L_276a8;
            if (!(q96_11.name.StartsWith("Dock Flyer"))) goto L_27648;
            q96_13 = EnemyHp.enemies["Flintstone Flyer"].hpFullDict[Mode];
            q96_12.hp = q96_13;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q96_12, q96_13);
            goto L_276a8;
            L_27648:;
            if (!(q96_11.name.StartsWith("Shield Dockworker"))) goto L_276a8;
            q96_14 = EnemyHp.enemies["Smokerock Sifter"].hpFullDict[Mode];
            q96_12.hp = q96_14;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q96_12, q96_14);
            L_276a8:;
            if (q96_5.MoveNext()) goto L_275c3;
            goto L_276cb;
            } finally {
            q96_10 = (q96_5 as System.IDisposable);
            if (!((object)(q96_10) != null)) goto L_276ca;
            q96_10.Dispose();
            L_276ca:;
            }
            L_276cb:;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v6, v1.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(k93_1.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- ForebrothersSignisAndGronThrower
        static bool ForebrothersSignisAndGronThrower(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState k98_1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            CustomLogicFsm v3 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            fsm.GetState("Death Stagger");
            k98_1 = fsm.GetState("Death Fly");
            fsm.GetState("Lava Burst");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            System.Collections.IEnumerator q99_0 = default(System.Collections.IEnumerator);
            Transform q99_1 = default(Transform);
            System.IDisposable q99_2 = default(System.IDisposable);
            q99_0 = fsm.GameObject.transform.parent.GetEnumerator();
            try {
            goto L_23e35;
            L_23df8:;
            q99_1 = ((Transform)q99_0.Current);
            if (!(q99_1.name == "Dock Guard Slasher")) goto L_23e35;
            if (q99_1.gameObject.GetComponent<HealthManager>().hp >= 1) goto L_23e33;
            BossDead();
            L_23e33:;
            goto L_23e50;
            L_23e35:;
            if (q99_0.MoveNext()) goto L_23df8;
            goto L_23e50;
            } finally {
            q99_2 = (q99_0 as System.IDisposable);
            if (!((object)(q99_2) != null)) goto L_23e4f;
            q99_2.Dispose();
            L_23e4f:;
            }
            L_23e50:;
        })));
            k98_1.Actions = InsertInArray<FsmStateAction>(k98_1.Actions, v2, 0);
            v3 = new CustomLogicFsm(fsm, 0f, false);
            v3.action = ((Action<Fsm>)System.Delegate.Combine(v3.action, new Action<Fsm>((Fsm _) =>
        {
            string q100_0 = default(string);
            int q100_1 = default(int);
            HealthManager q100_2 = default(HealthManager);
            q100_0 = "Forebrothers_Gron";
            q100_1 = EnemyHp.enemies[q100_0].hpFullDict[Mode];
            var d100_1 = EnemyHp.enemies[q100_0].phases;
            q100_2 = fsm.GameObject.GetComponent<HealthManager>();
            q100_2.hp = q100_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v3, v1.Actions.Length);
            return true;
        }

        // ---- GarmondAndZazaSceneControl
        static bool GarmondAndZazaSceneControl(Fsm fsm)
        {
            CustomLogicFsm v0 = default(CustomLogicFsm);
            FsmState k101_1 = default(FsmState);
            FsmStateAction[] t101_2 = default(FsmStateAction[]);
            k101_1 = fsm.GetState("Idle");
            v0 = new CustomLogicFsm(fsm, 0f, false);
            v0.action = ((Action<Fsm>)System.Delegate.Combine(v0.action, new Action<Fsm>((Fsm fsm) =>
        {
            fsm.FsmComponent.SendEvent("SEEN");
        })));
            t101_2 = new FsmStateAction[1];
            t101_2[0] = v0;
            k101_1.Actions = t101_2;
            return true;
        }

        // ---- GarmondAndZaza
        static bool GarmondAndZaza(Fsm fsm)
        {
            bool started = false;
            bool isBossDeadEventSent = default(bool);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k103_1 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState k103_2 = default(FsmState);
            CustomLogicFsm v5 = default(CustomLogicFsm);
            CustomLogicFsm v6 = default(CustomLogicFsm);
            CustomLogicFsm v7 = default(CustomLogicFsm);
            Type[] t103_3 = default(Type[]);
            GameObject v8 = default(GameObject);
            Type[] t103_4 = default(Type[]);
            GameObject v9 = default(GameObject);
            BoxCollider2D v10 = default(BoxCollider2D);
            BoxCollider2D k103_5 = default(BoxCollider2D);
            v1 = fsm.GetState("Init");
            fsm.GetState("Roar Antic");
            fsm.GetState("Auto Target?");
            fsm.GetState("Appear Range");
            v2 = fsm.GetState("Cit NPC");
            fsm.GetState("Citadel Remeet");
            k103_1 = fsm.GetState("Enemy Roar");
            v3 = fsm.GetState("Setup 1");
            k103_2 = fsm.GetState("Setup 2");
            v4 = fsm.GetState("Death Air");
            fsm.GetState("Death Land");
            Act<Wait>(k103_2, 3).time = ((FsmFloat)(0.001f));
            Act<Wait>(k103_1, 3).time = ((FsmFloat)(0.1f));
            v5 = new CustomLogicFsm(fsm, 0f, false);
            v5.action = ((Action<Fsm>)System.Delegate.Combine(v5.action, new Action<Fsm>((Fsm fsm) =>
        {
            Vector3 q104_0 = default(Vector3);
            GameObject t104_1 = default(GameObject);
            Vector3 q104_1 = default(Vector3);
            CustomTrigger t104_2 = default(CustomTrigger);
            q104_0 = fsm.GameObject.transform.position;
            fsm.GameObject.transform.position = new Vector3(80.4f, q104_0.y, q104_0.z);
            t104_1 = CreateTrigger("Library_09");
            q104_1 = t104_1.transform.position;
            t104_1.transform.position = new Vector3(80.7f, 15f, q104_1.z);
            t104_2 = t104_1.AddComponent<CustomTrigger>();
            t104_2.fsm = fsm;
            t104_2.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t104_2.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            // 0.9.15: бой начат. Если комната выключит и снова включит Гармонда, он продолжит бой, а не начнёт его заново
            started = true;
            fsm.RestartOnEnable = false;
            fsm.FsmComponent.SendEvent("BATTLE START");
        })));
        })));
            isBossDeadEventSent = false;
            v6 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v6.action = ((Action<Fsm>)System.Delegate.Combine(v6.action, new Action<Fsm>((Fsm fsm) =>
        {
            if (!isBossDeadEventSent) goto L_27759;
            return;
            L_27759:;
            BossDead();
            isBossDeadEventSent = true;
        })));
            v2.Actions = InsertInArray<FsmStateAction>(v2.Actions, v5, (v2.Actions.Length - 1));
            v4.Actions = InsertInArray<FsmStateAction>(v4.Actions, v6, 0);
            v3.Actions = RemoveFromArray<FsmStateAction>(v3.Actions, 2);
            v7 = new CustomLogicFsm(fsm, 0f, false);
            v7.action = ((Action<Fsm>)System.Delegate.Combine(v7.action, new Action<Fsm>((Fsm _) =>
        {
            if (started) { Plugin.Log("Fight: Garmond went back to 'Init' in the middle of the fight, his health is kept"); return; }
            string q107_0 = default(string);
            int q107_1 = default(int);
            HealthManager q107_2 = default(HealthManager);
            q107_0 = "Garmond & Zaza";
            q107_1 = EnemyHp.enemies[q107_0].hpFullDict[Mode];
            var d107_1 = EnemyHp.enemies[q107_0].phases;
            q107_2 = fsm.GameObject.GetComponent<HealthManager>();
            q107_2.hp = q107_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q107_2, q107_1);
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v7, v1.Actions.Length);
            // 0.9.15: в игре он бросает бой, когда героини нет в «Spar Unalert Range»: лечится до полного (AddHP healToMax), идёт
            // на место и начинает заново. Так и было после левых шипов. С арены не уйти (стены ниже), поэтому бой не бросает
            SetTransitionToState(fsm.GetState("Check Spar Unalert"), fsm.GetState("Sing Capture?"), 1);
            SetTransitionToState(fsm.GetState("Check Spar Unalert 2"), fsm.GetState("Chase Target"), 1);
            t103_3 = new Type[1];
            t103_3[0] = typeof(BoxCollider2D);
            v8 = new GameObject("Collider1", t103_3);
            t103_4 = new Type[1];
            t103_4[0] = typeof(BoxCollider2D);
            v9 = new GameObject("Collider2", t103_4);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(v8, fsm.GameObject.scene);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(v9, fsm.GameObject.scene);
            v8.transform.position = new Vector3(60.3714f, 16f, -0.1f);
            v9.transform.position = new Vector3(90.1236f, 16f, -0.1f);
            k103_5 = v8.GetComponent<BoxCollider2D>();
            v10 = v9.GetComponent<BoxCollider2D>();
            k103_5.size = new Vector2(1f, 1e+02f);
            v10.size = new Vector2(1f, 1e+02f);
            return true;
        }

        // ---- GarmondAndZazaDestroyNPCComponent
        static bool GarmondAndZazaDestroyNPCComponent(Fsm fsm)
        {
            UnityEngine.Object.Destroy(fsm.GameObject);
            return true;
        }

        // ---- SilkBoss
        static bool SilkBoss(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState k109_1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            CustomLogicFsm v6 = default(CustomLogicFsm);
            k109_1 = fsm.GetState("Init");
            v1 = fsm.GetState("Intro Up");
            v2 = fsm.GetState("Intro Roar");
            v3 = fsm.GetState("Title Up");
            v4 = fsm.GetState("Move Stop");
            v5 = fsm.GetState("Rerise Roar");
            Act<Wait>(k109_1, 8).time = ((FsmFloat)(0f));
            Act<AnimatePositionBy>(v1, 7).time = ((FsmFloat)(0.1f));
            Act<Wait>(v1, 8).time = ((FsmFloat)(0.1f));
            Act<Wait>(v2, 4).time = ((FsmFloat)(0.1f));
            Act<Wait>(v3, 2).time = ((FsmFloat)(0.1f));
            Act<Wait>(v4, 1).time = ((FsmFloat)(0f));
            v6 = new CustomLogicFsm(fsm, 0f, false);
            v6.action = ((Action<Fsm>)System.Delegate.Combine(v6.action, new Action<Fsm>((Fsm _) =>
        {
            tk2dSpriteAnimator t110_1 = default(tk2dSpriteAnimator);
            t110_1 = fsm.GameObject.GetComponent<tk2dSpriteAnimator>();
            t110_1.ClipFps = (t110_1.ClipFps * 4f);
        })));
            v5.Actions = InsertInArray<FsmStateAction>(v5.Actions, v6, v5.Actions.Length);
            AddSilkBossAttackPrepareWatchdog(fsm);
            return true;
        }

        // ---- SilkBossIntroSequence
        static bool SilkBossIntroSequence(Fsm fsm)
        {
            FsmState init = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k111_1 = default(FsmState);
            FsmState v3 = default(FsmState);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            init = fsm.GetState("Init");
            v1 = fsm.GetState("Wait For Beat End");
            fsm.GetState("Burst Anim");
            k111_1 = fsm.GetState("Ready Wait");
            v2 = fsm.GetState("Intro Shake");
            v3 = fsm.GetState("Quick Start");
            Act<SendEventByName>(v1, 1).delay = ((FsmFloat)(0f));
            Act<Wait>(k111_1, 1).time = ((FsmFloat)(0.1f));
            Act<Wait>(v2, 1).time = ((FsmFloat)(0.1f));
            v4 = new CustomLogicFsm(fsm, 0f, false);
            v4.action = ((Action<Fsm>)System.Delegate.Combine(v4.action, new Action<Fsm>((Fsm fsm) =>
        {
            GameObject t112_1 = default(GameObject);
            t112_1 = Act<FindNamedChild>(init, 5).storeResult.Value;
            SetAnimatorSpeed(t112_1, 1e+01f);
            t112_1.SetActive(false);
        })));
            init.Actions = InsertInArray<FsmStateAction>(init.Actions, v4, init.Actions.Length);
            v1.Actions = RemoveFromArray<FsmStateAction>(v1.Actions, 2);
            SetTransitionToState(v1, v3, 0);
            return true;
        }

        // ---- SilkBossTitleControl
        static bool SilkBossTitleControl(Fsm fsm)
        {
            fsm.GetState("Init");
            Act<Wait>(fsm.GetState("Title Up"), 1).time = ((FsmFloat)(0.1f));
            return true;
        }

        // ---- SilkBossPhaseControl
        static bool SilkBossPhaseControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k114_1 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            CustomLogicFsm v5 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Stagger Pause");
            fsm.GetState("Stagger Fall");
            k114_1 = fsm.GetState("Stagger Hit");
            fsm.GetState("Rubble M");
            fsm.GetState("Rubble Sides");
            v3 = fsm.GetState("Death Hit");
            v4 = fsm.GetState("Start Death Sequence");
            Act<Wait>(v2, 1).time = ((FsmFloat)(0.1f));
            Act<Wait>(k114_1, 14).time = ((FsmFloat)(0f));
            v5 = new CustomLogicFsm(fsm, 0f, false);
            v5.action = ((Action<Fsm>)System.Delegate.Combine(v5.action, new Action<Fsm>((Fsm _) =>
        {
            string q115_0 = default(string);
            int q115_1 = default(int);
            PhaseHp[] q115_2 = default(PhaseHp[]);
            HealthManager q115_3 = default(HealthManager);
            q115_0 = "Grand Mother Silk";
            q115_1 = EnemyHp.enemies[q115_0].hpFullDict[Mode];
            q115_2 = EnemyHp.enemies[q115_0].phases;
            q115_3 = fsm.GameObject.GetComponent<HealthManager>();
            q115_3.hp = q115_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q115_3, q115_1);
            q115_1 = q115_2[0].hp;
            fsm.GetFsmInt("P1 HP").Value = q115_1;
            q115_1 = q115_2[1].hp;
            fsm.GetFsmInt("P2 HP").Value = q115_1;
            q115_1 = q115_2[2].hp;
            fsm.GetFsmInt("P3 HP").Value = q115_1;
            q115_1 = q115_2[3].hp;
            fsm.GetFsmInt("P4 HP").Value = q115_1;
            q115_1 = q115_2[4].hp;
            fsm.GetFsmInt("P5 HP").Value = q115_1;
            q115_1 = q115_2[5].hp;
            fsm.GetFsmInt("P6 HP").Value = q115_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v5, v1.Actions.Length);
            SetTransitionToState(v3, v4, 0);
            return true;
        }

        // ---- SilkBossChallengeControl
        static bool SilkBossChallengeControl(Fsm fsm)
        {
            FsmState k116_1 = default(FsmState);
            FsmState v0 = default(FsmState);
            FsmTransition[] t116_2 = default(FsmTransition[]);
            FsmTransition t116_3 = default(FsmTransition);
            CustomLogicFsm v1 = default(CustomLogicFsm);
            fsm.GetState("Init");
            k116_1 = fsm.GetState("Idle");
            fsm.GetState("Hornet Voice");
            v0 = fsm.GetState("In Region");
            fsm.GetState("Straight Back?");
            t116_2 = new FsmTransition[1];
            t116_3 = new FsmTransition();
            t116_3.FsmEvent = FsmEvent.GetFsmEvent("START CHALLENGE MOD");
            t116_3.ToFsmState = v0;
            t116_2[0] = t116_3;
            k116_1.Transitions = t116_2;
            v1 = new CustomLogicFsm(fsm, 0f, false);
            v1.action = ((Action<Fsm>)System.Delegate.Combine(v1.action, new Action<Fsm>((Fsm fsm) =>
        {
            fsm.FsmComponent.SendEvent("SPECIAL CHALLENGE");
        })));
            v0.Actions[1] = v1;
            return true;
        }

        // ---- SilkBossDeathSequence
        static bool SilkBossDeathSequence(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            FsmState v6 = default(FsmState);
            FsmState v7 = default(FsmState);
            FsmState v8 = default(FsmState);
            FsmState v9 = default(FsmState);
            FsmState k118_1 = default(FsmState);
            FsmState v10 = default(FsmState);
            FsmState k118_2 = default(FsmState);
            CustomLogicFsm v11 = default(CustomLogicFsm);
            CustomLogicFsm v12 = default(CustomLogicFsm);
            CustomLogicFsm v13 = default(CustomLogicFsm);
            fsm.GetState("Init");
            v0 = fsm.GetState("Death Slashes Up");
            fsm.GetState("Death Start");
            v1 = fsm.GetState("Bind Or Needolin");
            fsm.GetState("Ready 1");
            v2 = fsm.GetState("Ready 2");
            v3 = fsm.GetState("Ready 3");
            v4 = fsm.GetState("Ready 4");
            fsm.GetState("Bind 1");
            fsm.GetState("Bind 2");
            fsm.GetState("Bind 3");
            fsm.GetState("Bind 4");
            v5 = fsm.GetState("Bind Burst 1");
            v6 = fsm.GetState("Bind Burst 2");
            v7 = fsm.GetState("Bind Burst 3");
            v8 = fsm.GetState("Bind Burst 4");
            k118_1 = fsm.GetState("Final Bind");
            v9 = fsm.GetState("To Bind 2");
            k118_2 = fsm.GetState("Hornet Attach");
            v10 = fsm.GetState("Pre Bindable");
            Act<Wait>(k118_2, 1).time = ((FsmFloat)(0f));
            Act<SendEventToRegister>(v6, 12).eventName = ((FsmString)(""));
            Act<SendEventToRegister>(v7, 10).eventName = ((FsmString)(""));
            Act<SendEventToRegister>(v8, 12).eventName = ((FsmString)(""));
            Act<SendEventToRegister>(v6, 14).eventName = ((FsmString)(""));
            Act<SendEventToRegister>(k118_1, 9).eventName = ((FsmString)(""));
            v10.Actions[1].Enabled = false;
            v10.Actions[2].Enabled = false;
            v11 = new CustomLogicFsm(fsm, 0f, false);
            v11.action = ((Action<Fsm>)System.Delegate.Combine(v11.action, new Action<Fsm>((Fsm fsm) =>
        {
            fsm.FsmComponent.SendEvent("BIND");
        })));
            v12 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v12.action = ((Action<Fsm>)System.Delegate.Combine(v12.action, new Action<Fsm>((Fsm fsm) =>
        {
            PlayerData.instance.disableInventory = false;
            BossDead();
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v11, v1.Actions.Length);
            v2.Actions = InsertInArray<FsmStateAction>(v2.Actions, v11, v2.Actions.Length);
            v3.Actions = InsertInArray<FsmStateAction>(v3.Actions, v11, v3.Actions.Length);
            v4.Actions = InsertInArray<FsmStateAction>(v4.Actions, v11, v4.Actions.Length);
            k118_1.Actions = InsertInArray<FsmStateAction>(k118_1.Actions, v12, 0);
            v5.Actions = RemoveFromArray<FsmStateAction>(v5.Actions, 10);
            v6.Actions = RemoveFromArray<FsmStateAction>(v6.Actions, 11);
            v7.Actions = RemoveFromArray<FsmStateAction>(v7.Actions, 9);
            v8.Actions = RemoveFromArray<FsmStateAction>(v8.Actions, 11);
            v5.Actions = RemoveFromArray<FsmStateAction>(v5.Actions, 5);
            v6.Actions = RemoveFromArray<FsmStateAction>(v6.Actions, 6);
            v7.Actions = RemoveFromArray<FsmStateAction>(v7.Actions, 5);
            v8.Actions = RemoveFromArray<FsmStateAction>(v8.Actions, 7);
            v0.Actions = RemoveFromArray<FsmStateAction>(v0.Actions, 20);
            v9.Actions = RemoveFromArray<FsmStateAction>(v9.Actions, 10);
            k118_1.Transitions = new FsmTransition[0];
            v13 = new CustomLogicFsm(fsm, 0f, false);
            v13.action = ((Action<Fsm>)System.Delegate.Combine(v13.action, new Action<Fsm>((Fsm fsm) =>
        {
            ToolItemManager.SetActiveState((ToolsActiveStates)(0));
        })));
            k118_1.Actions = InsertInArray<FsmStateAction>(k118_1.Actions, v13, 0);
            return true;
        }

        // ---- GroalTheGreat
        static bool GroalTheGreat(Fsm fsm)
        {
            FsmState init = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k122_1 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            FsmState v6 = default(FsmState);
            CustomLogicFsm v7 = default(CustomLogicFsm);
            CustomLogicFsm v8 = default(CustomLogicFsm);
            CustomLogicFsm v9 = default(CustomLogicFsm);
            CustomLogicFsm v10 = default(CustomLogicFsm);
            init = fsm.GetState("Init");
            fsm.GetState("Fake Battle End");
            v1 = fsm.GetState("Entry Antic");
            k122_1 = fsm.GetState("Entry Roar");
            v2 = fsm.GetState("Dormant");
            v3 = fsm.GetState("Chomp");
            v4 = fsm.GetState("Death Hit");
            v5 = fsm.GetState("Vomit Hornet");
            v6 = fsm.GetState("Blow");
            Act<Wait>(k122_1, 2).time = ((FsmFloat)(0.1f));
            Act<Wait>(v1, 1).time = ((FsmFloat)(0.01f));
            v7 = new CustomLogicFsm(fsm, 0f, false);
            v7.action = ((Action<Fsm>)System.Delegate.Combine(v7.action, new Action<Fsm>((Fsm fsm) =>
        {
            GameObject t123_1 = default(GameObject);
            BattleScene q123_0 = default(BattleScene);
            BoxCollider2D q123_1 = default(BoxCollider2D);
            GameObject t123_3 = default(GameObject);
            CustomTrigger t123_5 = default(CustomTrigger);
            t123_1 = Act<GetGrandparent>(init, 5).storeResult.Value;
            q123_0 = t123_1.GetComponent<BattleScene>();
            q123_1 = t123_1.GetComponent<BoxCollider2D>();
            q123_0.battleStartPause = 0.25f;
            q123_0.waves.RemoveRange(0, 5);
            q123_1.size = new Vector2(29.5f, q123_1.size.y);
            var d123_2 = fsm.GameObject.transform.position;
            t123_3 = CreateTrigger("Shadow_18");
            var d123_4 = t123_3.transform.position;
            t123_3.transform.position = new Vector3(55.8f, 10.8f, 0f);
            t123_5 = t123_3.AddComponent<CustomTrigger>();
            t123_5.fsm = fsm;
            t123_5.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t123_5.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            fsm.GameObject.transform.parent.parent.gameObject.GetComponent<BattleScene>().StartBattle();
        })));
        })));
            v8 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v8.action = ((Action<Fsm>)System.Delegate.Combine(v8.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v9 = new CustomLogicFsm(fsm, 0f, false);
            v9.action = ((Action<Fsm>)System.Delegate.Combine(v9.action, new Action<Fsm>((Fsm _) =>
        {
            PlayerData q126_0 = default(PlayerData);
            if (!(Mode == "Ascended")) goto L_27bac;
            q126_0 = PlayerData.instance;
            if ((q126_0.health + q126_0.healthBlue) > 2) goto L_27bac;
            fsm.FsmComponent.SendEvent("UNGRAB");
            L_27bac:;
            if (!(Mode == "Radiant")) goto L_27bd2;
            fsm.FsmComponent.SendEvent("UNGRAB");
            L_27bd2:;
        })));
            v6.Actions[8].Enabled = false;
            init.Actions = InsertInArray<FsmStateAction>(init.Actions, v7, (init.Actions.Length - 1));
            v6.Actions = InsertInArray<FsmStateAction>(v6.Actions, v8, 0);
            v3.Actions = InsertInArray<FsmStateAction>(v3.Actions, v9, 0);
            SetTransitionToState(v2, v1, 0);
            SetTransitionToState(v4, v5, 0);
            v6.Transitions = new FsmTransition[0];
            v10 = new CustomLogicFsm(fsm, 0f, false);
            v10.action = ((Action<Fsm>)System.Delegate.Combine(v10.action, new Action<Fsm>((Fsm _) =>
        {
            string q127_0 = default(string);
            int q127_1 = default(int);
            PhaseHp[] q127_2 = default(PhaseHp[]);
            HealthManager q127_3 = default(HealthManager);
            q127_0 = "Groal the Great";
            q127_1 = EnemyHp.enemies[q127_0].hpFullDict[Mode];
            q127_2 = EnemyHp.enemies[q127_0].phases;
            q127_3 = fsm.GameObject.GetComponent<HealthManager>();
            q127_3.hp = q127_1;
            q127_1 = (q127_1 - q127_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q127_1;
        })));
            init.Actions = InsertInArray<FsmStateAction>(init.Actions, v10, init.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(k122_1.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- GroalTheGreatCloseGate
        static bool GroalTheGreatCloseGate(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k129_1 = default(FsmState);
            k129_1 = fsm.GetState("Pause");
            v0 = fsm.GetState("Close 1");
            SetTransitionToState(k129_1, v0, 0);
            return true;
        }

        // ---- Lace2door_cutsceneEndLaceTower
        static bool Lace2door_cutsceneEndLaceTower(Fsm fsm)
        {
            fsm.GameObject.SetActive(false);
            return true;
        }

        // ---- Lace2BossControl
        static bool Lace2BossControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmTransition[] t131_1 = default(FsmTransition[]);
            FsmTransition t131_2 = default(FsmTransition);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Start Battle Wait");
            v3 = fsm.GetState("Start Battle");
            t131_1 = new FsmTransition[1];
            t131_2 = new FsmTransition();
            t131_2.FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            t131_2.ToFsmState = v3;
            t131_1[0] = t131_2;
            v2.Transitions = t131_1;
            SetTransitionToState(v1, v2, 1);
            v4 = new CustomLogicFsm(fsm, 0f, false);
            v4.action = ((Action<Fsm>)System.Delegate.Combine(v4.action, new Action<Fsm>((Fsm _) =>
        {
            string q132_0 = default(string);
            int q132_1 = default(int);
            PhaseHp[] q132_2 = default(PhaseHp[]);
            HealthManager q132_3 = default(HealthManager);
            q132_0 = "Lace in the Cradle";
            q132_1 = EnemyHp.enemies[q132_0].hpFullDict[Mode];
            q132_2 = EnemyHp.enemies[q132_0].phases;
            q132_3 = fsm.GameObject.GetComponent<HealthManager>();
            q132_3.hp = q132_1;
            q132_1 = (q132_1 - q132_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q132_1;
            q132_1 = (q132_1 - q132_2[1].hp);
            fsm.GetFsmInt("P3 HP").Value = q132_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v4, 8);
            return true;
        }

        // ---- Lace2CorpseControl
        static bool Lace2CorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            FsmState k133_1 = default(FsmState);
            v0 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            fsm.GetState("Set Talk Pos");
            k133_1 = fsm.GetState("Land");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            SetTransitionToState(v0, v1, 0);
            k133_1.Actions = InsertInArray<FsmStateAction>(k133_1.Actions, v2, 0);
            k133_1.Transitions = new FsmTransition[0];
            return true;
        }

        // ---- Lace2ReturnCorpseDeactivate
        static bool Lace2ReturnCorpseDeactivate(Fsm fsm)
        {
            fsm.GameObject.SetActive(false);
            return true;
        }

        // ---- Lace2RightGate
        static bool Lace2RightGate(Fsm fsm)
        {
            fsm.GetState("Init").Transitions = new FsmTransition[0];
            fsm.GameObject.GetComponent<Gate>().ForceClose();
            return true;
        }

        // ---- RagingConchfly
        static bool RagingConchfly(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k137_1 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            CustomLogicFsm v6 = default(CustomLogicFsm);
            FsmTransition[] t137_2 = default(FsmTransition[]);
            FsmTransition t137_3 = default(FsmTransition);
            Vector3 v7 = default(Vector3);
            CustomLogicFsm v8 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Dormant");
            k137_1 = fsm.GetState("Start Pause");
            v3 = fsm.GetState("Intro L");
            v4 = fsm.GetState("Intro 2");
            v5 = fsm.GetState("Roar");
            Act<Wait>(k137_1, 0).time = ((FsmFloat)(0f));
            Act<Wait>(v3, 11).time = ((FsmFloat)(0.2f));
            Act<AnimatePositionBy>(v4, 4).time = ((FsmFloat)(0.01f));
            Act<AnimatePositionBy>(v3, 9).time = ((FsmFloat)(0.01f));
            Act<Wait>(v5, 1).time = ((FsmFloat)(0.1f));
            v6 = new CustomLogicFsm(fsm, 0f, false);
            v6.action = ((Action<Fsm>)System.Delegate.Combine(v6.action, new Action<Fsm>((Fsm fsm) =>
        {
            BattleScene battleSceneComponent = default(BattleScene);
            GameObject q138_1 = default(GameObject);
            GameObject t138_1 = default(GameObject);
            CustomTrigger t138_3 = default(CustomTrigger);
            q138_1 = fsm.GameObject.transform.parent.parent.gameObject;
            battleSceneComponent = q138_1.GetComponent<BattleScene>();
            q138_1.GetComponent<BoxCollider2D>();
            battleSceneComponent.battleStartPause = 0f;
            Plugin.self.StartCoroutine(Plugin.WakeIfAsleep(fsm, battleSceneComponent, "Dormant"));   // FightFixes.cs
            t138_1 = CreateTrigger("Coral_27");
            var d138_2 = t138_1.transform.position;
            t138_1.transform.position = new Vector3(18.09f, 39f, 0f);
            t138_3 = t138_1.AddComponent<CustomTrigger>();
            t138_3.fsm = fsm;
            t138_3.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t138_3.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            battleSceneComponent.StartBattle();
        })));
        })));
            v2.Actions = InsertInArray<FsmStateAction>(v2.Actions, v6, v2.Actions.Length);
            t137_2 = new FsmTransition[1];
            t137_3 = new FsmTransition();
            t137_3.FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            t137_3.ToFsmState = v2;
            t137_2[0] = t137_3;
            v1.Transitions = t137_2;
            v7 = fsm.GameObject.transform.position;
            fsm.GameObject.transform.position = new Vector3((v7.x + 3f), v7.y, v7.z);
            v8 = new CustomLogicFsm(fsm, 0f, false);
            v8.action = ((Action<Fsm>)System.Delegate.Combine(v8.action, new Action<Fsm>((Fsm _) =>
        {
            string q140_0 = default(string);
            int q140_1 = default(int);
            PhaseHp[] q140_2 = default(PhaseHp[]);
            HealthManager q140_3 = default(HealthManager);
            q140_0 = "Raging Conchfly";
            q140_1 = EnemyHp.enemies[q140_0].hpFullDict[Mode];
            q140_2 = EnemyHp.enemies[q140_0].phases;
            q140_3 = fsm.GameObject.GetComponent<HealthManager>();
            q140_3.hp = q140_1;
            q140_1 = (q140_1 - q140_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q140_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v8, v1.Actions.Length);
            // 0.9.15: сигнал старта рассылается один раз; если босс его не застал, он узнаёт о приходе героини сам
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, new Plugin.WhenHeroArrived { fsm = fsm, sendEvent = StartEvent }, v1.Actions.Length);
            return true;
        }

        // ---- RagingConchflyCorpseControl
        static bool RagingConchflyCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            FsmState k141_1 = default(FsmState);
            v0 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            k141_1 = fsm.GetState("Land");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v1.Actions[9].Enabled = false;
            k141_1.Actions[5].Enabled = false;
            SetTransitionToState(v0, v1, 0);
            k141_1.Actions = InsertInArray<FsmStateAction>(k141_1.Actions, v2, 0);
            return true;
        }

        // ---- SavageBeastfly2
        static bool SavageBeastfly2(Fsm fsm)
        {
            System.Collections.IEnumerator v5 = default(System.Collections.IEnumerator);
            Transform v6 = default(Transform);
            Vector3 v7 = default(Vector3);
            System.IDisposable v8 = default(System.IDisposable);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k143_1 = default(FsmState);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            v5 = fsm.GameObject.transform.GetEnumerator();
            try {
            goto L_12865;
            L_1281a:;
            v6 = ((Transform)v5.Current);
            if (!(v6.name == "Wake Range")) goto L_12865;
            v7 = v6.position;
            v6.position = new Vector3(77.5f, v7.y, v7.z);
            goto L_12885;
            L_12865:;
            if (v5.MoveNext()) goto L_1281a;
            goto L_12885;
            } finally {
            v8 = (v5 as System.IDisposable);
            if (!((object)(v8) != null)) goto L_12884;
            v8.Dispose();
            L_12884:;
            }
            L_12885:;
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Set HP");
            k143_1 = fsm.GetState("Rematch Pause");
            v3 = fsm.GetState("Entry Antic");
            fsm.GetState("Rematch Roar");
            Act<Wait>(v1, 12).time = ((FsmFloat)(0f));
            Act<Wait>(k143_1, 2).time = ((FsmFloat)(0f));
            Act<Wait>(v3, 6).time = ((FsmFloat)(0.1f));
            v4 = new CustomLogicFsm(fsm, 0f, false);
            v4.action = ((Action<Fsm>)System.Delegate.Combine(v4.action, new Action<Fsm>((Fsm _) =>
        {
            string q144_0 = default(string);
            int q144_1 = default(int);
            PhaseHp[] q144_2 = default(PhaseHp[]);
            HealthManager q144_3 = default(HealthManager);
            System.Collections.IEnumerator q144_4 = default(System.Collections.IEnumerator);
            Transform q144_5 = default(Transform);
            HealthManager q144_6 = default(HealthManager);
            int q144_7 = default(int);
            System.IDisposable q144_8 = default(System.IDisposable);
            q144_0 = "Savage Beastfly in Far Fields";
            q144_1 = EnemyHp.enemies[q144_0].hpFullDict[Mode];
            q144_2 = EnemyHp.enemies[q144_0].phases;
            q144_3 = fsm.GameObject.GetComponent<HealthManager>();
            q144_3.hp = q144_1;
            q144_1 = (q144_1 - q144_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q144_1;
            q144_1 = (q144_1 - q144_2[1].hp);
            fsm.GetFsmInt("P3 HP").Value = q144_1;
            q144_4 = fsm.GameObject.transform.parent.parent.parent.Find("Summon Enemies").GetEnumerator();
            try {
            goto L_24995;
            L_24915:;
            q144_5 = ((Transform)q144_4.Current);
            q144_6 = q144_5.GetComponent<HealthManager>();
            if ((q144_3 == null)) goto L_24995;
            if (!(q144_5.name.StartsWith("Bone Spitter"))) goto L_24995;
            q144_7 = EnemyHp.enemies["Tarmite"].hpFullDict[Mode];
            q144_6.hp = q144_7;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q144_6, q144_7);
            L_24995:;
            if (q144_4.MoveNext()) goto L_24915;
            goto L_249b8;
            } finally {
            q144_8 = (q144_4 as System.IDisposable);
            if (!((object)(q144_8) != null)) goto L_249b7;
            q144_8.Dispose();
            L_249b7:;
            }
            L_249b8:;
        })));
            v2.Actions = InsertInArray<FsmStateAction>(v2.Actions, v4, v2.Actions.Length);
            return true;
        }

        // ---- SavageBeastfly2CorpseControl
        static bool SavageBeastfly2CorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            CustomLogicFsm v1 = default(CustomLogicFsm);
            fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v0 = fsm.GetState("Blow");
            v1 = new CustomLogicFsm(fsm, waitForBossDeathAnim, false);
            v1.action = ((Action<Fsm>)System.Delegate.Combine(v1.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v0.Actions[11].Enabled = false;
            v0.Actions = InsertInArray<FsmStateAction>(v0.Actions, v1, v0.Actions.Length);
            return true;
        }

        // ---- ShakraAttackEnemies
        static bool ShakraAttackEnemies(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k147_1 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            FsmState v6 = default(FsmState);
            FsmState v7 = default(FsmState);
            FsmState v8 = default(FsmState);
            FsmState v9 = default(FsmState);
            FsmState k147_2 = default(FsmState);
            FsmState v10 = default(FsmState);
            CustomLogicFsm v11 = default(CustomLogicFsm);
            CustomLogicFsm v12 = default(CustomLogicFsm);
            CustomLogicFsm v13 = default(CustomLogicFsm);
            FsmTransition[] t147_3 = default(FsmTransition[]);
            FsmTransition t147_4 = default(FsmTransition);
            CustomLogicFsm v14 = default(CustomLogicFsm);
            Type[] t147_5 = default(Type[]);
            GameObject v15 = default(GameObject);
            Type[] t147_6 = default(Type[]);
            GameObject v16 = default(GameObject);
            BoxCollider2D v17 = default(BoxCollider2D);
            BoxCollider2D k147_7 = default(BoxCollider2D);
            v1 = fsm.GetState("Init");
            fsm.GetState("Idle");
            v2 = fsm.GetState("Reset");
            k147_1 = fsm.GetState("Start Away Pause");
            v3 = fsm.GetState("Call Pause");
            v4 = fsm.GetState("Start Away");
            v5 = fsm.GetState("Mapper Enter");
            v6 = fsm.GetState("Battle Cry Start");
            v7 = fsm.GetState("Battle Cry 1");
            v8 = fsm.GetState("Set Fighting Hero");
            v9 = fsm.GetState("End Battle");
            fsm.GetState("Defeat Start");
            k147_2 = fsm.GetState("Defeat Land");
            fsm.GetState("Defeat Shout 1");
            v10 = fsm.GetState("Defeat Shout 2");
            v11 = new CustomLogicFsm(fsm, 0f, false);
            v11.action = ((Action<Fsm>)System.Delegate.Combine(v11.action, new Action<Fsm>((Fsm fsm) =>
        {
            fsm.FsmComponent.SendEvent("FINISHED");
        })));
            v12 = new CustomLogicFsm(fsm, 0f, false);
            v12.action = ((Action<Fsm>)System.Delegate.Combine(v12.action, new Action<Fsm>((Fsm fsm) =>
        {
            Vector3 q149_0 = default(Vector3);
            GameObject t149_1 = default(GameObject);
            CustomTrigger t149_3 = default(CustomTrigger);
            q149_0 = fsm.GameObject.transform.position;
            t149_1 = CreateTrigger("Greymoor_08_Mapper");
            var d149_2 = t149_1.transform.position;
            t149_1.transform.position = new Vector3(q149_0.x, q149_0.y, q149_0.z);
            t149_3 = t149_1.AddComponent<CustomTrigger>();
            t149_3.fsm = fsm;
            t149_3.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t149_3.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            fsm.FsmComponent.SendEvent("MAPPER CALL");
        })));
        })));
            v13 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v13.action = ((Action<Fsm>)System.Delegate.Combine(v13.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            k147_2.Actions = RemoveFromArray<FsmStateAction>(k147_2.Actions, 5);
            v10.Actions = RemoveFromArray<FsmStateAction>(v10.Actions, 3);
            v5.Actions = InsertInArray<FsmStateAction>(v5.Actions, v11, 1);
            k147_2.Actions = InsertInArray<FsmStateAction>(k147_2.Actions, v13, 0);
            v4.Actions = InsertInArray<FsmStateAction>(v4.Actions, v12, v4.Actions.Length);
            Act<Wait>(v1, 38).time = ((FsmFloat)(0f));
            Act<Wait>(k147_1, 0).time = ((FsmFloat)(0f));
            Act<Wait>(v3, 0).time = ((FsmFloat)(0f));
            SetTransitionToState(v4, v5, 0);
            SetTransitionToState(v5, v2, 0);
            SetTransitionToState(v2, v8, 0);
            SetTransitionToState(v6, v7, 1);
            t147_3 = new FsmTransition[1];
            t147_4 = new FsmTransition();
            t147_4.FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            t147_4.ToFsmState = v4;
            t147_3[0] = t147_4;
            k147_1.Transitions = t147_3;
            v10.Transitions = new FsmTransition[0];
            v9.Actions = new FsmStateAction[0];
            v9.Transitions = new FsmTransition[0];
            v14 = new CustomLogicFsm(fsm, 0f, false);
            v14.action = ((Action<Fsm>)System.Delegate.Combine(v14.action, new Action<Fsm>((Fsm _) =>
        {
            string q152_0 = default(string);
            int q152_1 = default(int);
            HealthManager q152_2 = default(HealthManager);
            q152_0 = "Shakra";
            q152_1 = EnemyHp.enemies[q152_0].hpFullDict[Mode];
            var d152_1 = EnemyHp.enemies[q152_0].phases;
            q152_2 = fsm.GameObject.GetComponent<HealthManager>();
            q152_2.hp = q152_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q152_2, q152_1);
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v14, (v1.Actions.Length - 1));
            t147_5 = new Type[1];
            t147_5[0] = typeof(BoxCollider2D);
            v15 = new GameObject("Collider1", t147_5);
            t147_6 = new Type[1];
            t147_6[0] = typeof(BoxCollider2D);
            v16 = new GameObject("Collider2", t147_6);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(v15, fsm.GameObject.scene);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(v16, fsm.GameObject.scene);
            v15.transform.position = new Vector3(104.465f, 16f, -0.1f);
            v16.transform.position = new Vector3(7.571f, 16f, -0.1f);
            k147_7 = v15.GetComponent<BoxCollider2D>();
            v17 = v16.GetComponent<BoxCollider2D>();
            k147_7.size = new Vector2(1f, 1e+02f);
            v17.size = new Vector2(1f, 1e+02f);
            return true;
        }

        // ---- ShakraCallPole
        static bool ShakraCallPole(Fsm fsm)
        {
            fsm.GameObject.SetActive(false);
            return true;
        }

        // ---- BellEaterControl
        static bool BellEaterControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState k154_1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k154_2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            FsmState v6 = default(FsmState);
            FsmState v7 = default(FsmState);
            FsmState v8 = default(FsmState);
            FsmState v9 = default(FsmState);
            FsmState v10 = default(FsmState);
            FsmState v11 = default(FsmState);
            FsmState v12 = default(FsmState);
            CustomLogicFsm v13 = default(CustomLogicFsm);
            FsmTransition[] t154_3 = default(FsmTransition[]);
            FsmTransition t154_4 = default(FsmTransition);
            CustomLogicFsm v14 = default(CustomLogicFsm);
            fsm.GetState("Init");
            k154_1 = fsm.GetState("Dormant");
            v1 = fsm.GetState("Set HP");
            k154_2 = fsm.GetState("Body R Up");
            v2 = fsm.GetState("Intro Cam");
            v3 = fsm.GetState("Body L Down");
            v4 = fsm.GetState("Intro Roar");
            v5 = fsm.GetState("Death Pause");
            v6 = fsm.GetState("Death Head Antic");
            v7 = fsm.GetState("Death Head Roar");
            v8 = fsm.GetState("Bellbeast Jumps In");
            v9 = fsm.GetState("Bell Beast Connect");
            v10 = fsm.GetState("Yank Wall L");
            v11 = fsm.GetState("Shake Sequence");
            v12 = fsm.GetState("Spit Head Out");
            Act<Wait>(k154_2, 11).time = ((FsmFloat)(0.01f));
            Act<Wait>(v2, 0).time = ((FsmFloat)(0.01f));
            Act<Wait>(v3, 6).time = ((FsmFloat)(0.01f));
            Act<Wait>(v4, 3).time = ((FsmFloat)(0.1f));
            Act<Wait>(v4, 3).time = ((FsmFloat)(0.1f));
            Act<Wait>(v5, 0).time = ((FsmFloat)(0f));
            Act<Wait>(v6, 5).time = ((FsmFloat)(0f));
            Act<Wait>(v7, 1).time = ((FsmFloat)(0.1f));
            Act<Wait>(v8, 8).time = ((FsmFloat)(0.5f));
            Act<Wait>(v9, 9).time = ((FsmFloat)(0.1f));
            Act<Wait>(v10, 1).time = ((FsmFloat)(0.1f));
            v13 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v13.action = ((Action<Fsm>)System.Delegate.Combine(v13.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v12.Actions = InsertInArray<FsmStateAction>(v12.Actions, v13, 0);
            v11.Actions = RemoveFromArray<FsmStateAction>(v11.Actions, 33);
            v11.Actions = RemoveFromArray<FsmStateAction>(v11.Actions, 23);
            v11.Actions = RemoveFromArray<FsmStateAction>(v11.Actions, 13);
            v11.Actions = RemoveFromArray<FsmStateAction>(v11.Actions, 3);
            t154_3 = new FsmTransition[1];
            t154_4 = new FsmTransition();
            t154_4.FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            t154_4.ToFsmState = v1;
            t154_3[0] = t154_4;
            k154_1.Transitions = t154_3;
            v12.Transitions = new FsmTransition[0];
            v14 = new CustomLogicFsm(fsm, 0f, false);
            v14.action = ((Action<Fsm>)System.Delegate.Combine(v14.action, new Action<Fsm>((Fsm _) =>
        {
            string q156_0 = default(string);
            int q156_1 = default(int);
            PhaseHp[] q156_2 = default(PhaseHp[]);
            GameObject q156_3 = default(GameObject);
            HealthManager q156_4 = default(HealthManager);
            GameObject k156_1 = default(GameObject);
            HealthManager q156_5 = default(HealthManager);
            int t156_2 = default(int);
            FsmInt k156_3 = default(FsmInt);
            int q156_7 = default(int);
            int q156_6 = default(int);
            q156_0 = "Bell Eater";
            q156_1 = EnemyHp.enemies[q156_0].hpFullDict[Mode];
            q156_2 = EnemyHp.enemies[q156_0].phases;
            fsm.GameObject.GetComponent<HealthManager>();
            q156_3 = fsm.GetFsmGameObject("Head").Value;
            k156_1 = fsm.GetFsmGameObject("Butt").Value;
            q156_4 = q156_3.GetComponent<HealthManager>();
            q156_5 = k156_1.GetComponent<HealthManager>();
            q156_4.hp = q156_2[0].hp;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q156_4, q156_2[0].hp);
            q156_5.hp = q156_2[1].hp;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q156_5, q156_2[1].hp);
            fsm.GetFsmInt("P1 HP").Value = q156_1;
            fsm.GetFsmInt("Head HP").Value = q156_2[0].hp;
            fsm.GetFsmInt("Butt HP").Value = q156_2[1].hp;
            k156_3 = fsm.GetFsmInt("Total HP");
            t156_2 = (q156_2[0].hp + q156_2[1].hp);
            q156_7 = t156_2;
            k156_3.Value = t156_2;
            q156_6 = q156_7;
            q156_6 = (q156_6 - q156_2[2].hp);
            fsm.GetFsmInt("P1 HP").Value = q156_6;
            q156_6 = (q156_6 - q156_2[3].hp);
            fsm.GetFsmInt("P2 HP").Value = q156_6;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v14, v1.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v4.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- CloverDancersDancerAB
        static bool CloverDancersDancerAB(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k158_1 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            fsm.GetState("Init");
            k158_1 = fsm.GetState("Clover Roar");
            v0 = fsm.GetState("Clover Sub Roar");
            v1 = fsm.GetState("C Roar");
            v2 = fsm.GetState("C Roar 2");
            Act<Wait>(k158_1, 0).time = ((FsmFloat)(0.1f));
            Act<Wait>(v0, 2).time = ((FsmFloat)(0.05f));
            Act<Wait>(v1, 2).time = ((FsmFloat)((Act<Wait>(v1, 2).time.Value / 5f)));
            Act<Wait>(v2, 4).time = ((FsmFloat)((Act<Wait>(v2, 4).time.Value / 5f)));
            return true;
        }

        // ---- CloverDancersGreenPrinceBossNPC
        static bool CloverDancersGreenPrinceBossNPC(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k159_1 = default(FsmState);
            fsm.GetState("Init");
            k159_1 = fsm.GetState("Encountered?");
            v0 = fsm.GetState("Encountered Start");
            Act<Wait>(v0, 2).time = ((FsmFloat)(0.01f));
            SetTransitionToState(k159_1, v0, 0);
            return true;
        }

        // ---- CloverDancersDancerControl
        static bool CloverDancersDancerControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k160_1 = default(FsmState);
            CustomLogicFsm v3 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            fsm.GetState("Dormant");
            fsm.GetState("Gate Close");
            fsm.GetState("Beat Start Pause");
            fsm.GetState("Pendulum Prepare");
            fsm.GetState("Beat Start");
            fsm.GetState("Death Pause");
            k160_1 = fsm.GetState("Return Dancers");
            v2 = fsm.GetState("Dancers Stunned");
            Act<Wait>(k160_1, 4).time = ((FsmFloat)(0.3f));
            Act<Wait>(v2, 6).time = ((FsmFloat)(0.3f));
            v3 = new CustomLogicFsm(fsm, 0f, false);
            v3.action = ((Action<Fsm>)System.Delegate.Combine(v3.action, new Action<Fsm>((Fsm _) =>
        {
            string q161_0 = default(string);
            int q161_1 = default(int);
            PhaseHp[] q161_2 = default(PhaseHp[]);
            HealthManager q161_3 = default(HealthManager);
            HealthManager q161_4 = default(HealthManager);
            q161_0 = "Clover Dancers";
            q161_1 = EnemyHp.enemies[q161_0].hpFullDict[Mode];
            q161_2 = EnemyHp.enemies[q161_0].phases;
            fsm.GameObject.GetComponent<HealthManager>();
            q161_3 = fsm.GetFsmGameObject("Dancer A").Value.GetComponent<HealthManager>();
            q161_4 = fsm.GetFsmGameObject("Dancer B").Value.GetComponent<HealthManager>();
            q161_3.hp = q161_2[0].hp;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q161_3, q161_2[0].hp);
            q161_4.hp = q161_2[0].hp;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q161_4, q161_2[0].hp);
            q161_1 = q161_2[0].hp;
            fsm.GetFsmInt("Phase 1 HP").Value = q161_1;
            q161_1 = q161_2[1].hp;
            fsm.GetFsmInt("Phase 2 HP").Value = q161_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v3, v1.Actions.Length);
            return true;
        }

        // ---- CloverDancersCorpseControl
        static bool CloverDancersCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            FsmState k162_1 = default(FsmState);
            v0 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            k162_1 = fsm.GetState("Land");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            k162_1.Actions = InsertInArray<FsmStateAction>(k162_1.Actions, v2, 0);
            SetTransitionToState(v0, v1, 0);
            k162_1.Transitions = new FsmTransition[0];
            return true;
        }

        // ---- CrawfatherControl
        static bool CrawfatherControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k164_1 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState k164_2 = default(FsmState);
            FsmState v5 = default(FsmState);
            FsmState v6 = default(FsmState);
            AnimateXPositionTo t164_3 = default(AnimateXPositionTo);
            FsmOwnerDefault t164_4 = default(FsmOwnerDefault);
            AnimateXPositionTo v7 = default(AnimateXPositionTo);
            CustomLogicFsm v8 = default(CustomLogicFsm);
            CustomLogicFsm v9 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Emerge Announce");
            k164_1 = fsm.GetState("Emerge");
            v3 = fsm.GetState("Flap Down");
            v4 = fsm.GetState("BG Idle");
            k164_2 = fsm.GetState("BG Roar");
            fsm.GetState("BG Peck 1");
            v5 = fsm.GetState("BG Peck End");
            v6 = fsm.GetState("Roar");
            Act<Wait>(v2, 2).time = ((FsmFloat)(0f));
            Act<Wait>(v6, 3).time = ((FsmFloat)(0.1f));
            t164_3 = new AnimateXPositionTo();
            t164_4 = new FsmOwnerDefault();
            t164_4.GameObject = ((FsmGameObject)(fsm.GameObject));
            t164_3.GameObject = t164_4;
            t164_3.ToValue = ((FsmFloat)((fsm.GameObject.transform.position.x + 6.5f)));
            t164_3.localSpace = false;
            t164_3.time = ((FsmFloat)(0.4f));
            t164_3.easeType = (EaseFsmAction.EaseType)(4);
            t164_3.delay = ((FsmFloat)(0f));
            t164_3.reverse = ((FsmBool)(false));
            t164_3.speed = ((FsmFloat)(1f));
            t164_3.realTime = false;
            t164_3.BlocksFinish = true;
            v7 = t164_3;
            v8 = new CustomLogicFsm(fsm, 0f, false);
            v8.action = ((Action<Fsm>)System.Delegate.Combine(v8.action, new Action<Fsm>((Fsm fsm) =>
        {
            if (fsm.GameObject.transform.position.x <= HeroController.instance.gameObject.transform.position.x) goto L_24271;
            fsm.GameObject.transform.localScale = new Vector3(-1f, 1f, 1f);
            return;
            L_24271:;
            fsm.GameObject.transform.localScale = new Vector3(1f, 1f, 1f);
        })));
            k164_2.Transitions[0].FsmEvent.Name = "FINISHED";
            k164_1.Actions = InsertInArray<FsmStateAction>(k164_1.Actions, v7, 5);
            v3.Actions = InsertInArray<FsmStateAction>(v3.Actions, v8, 0);
            SetTransitionToState(v5, v2, 0);
            v4.Transitions = RemoveFromArray<FsmTransition>(v4.Transitions, 1);
            v9 = new CustomLogicFsm(fsm, 0f, false);
            v9.action = ((Action<Fsm>)System.Delegate.Combine(v9.action, new Action<Fsm>((Fsm _) =>
        {
            string q166_0 = default(string);
            int q166_1 = default(int);
            PhaseHp[] q166_2 = default(PhaseHp[]);
            HealthManager q166_3 = default(HealthManager);
            Transform q166_4 = default(Transform);
            Transform k166_1 = default(Transform);
            Transform q166_5 = default(Transform);
            int q166_6 = default(int);
            System.Collections.IEnumerator q166_9 = default(System.Collections.IEnumerator);
            HealthManager q166_10 = default(HealthManager);
            System.IDisposable q166_11 = default(System.IDisposable);
            int q166_7 = default(int);
            HealthManager q166_12 = default(HealthManager);
            int q166_8 = default(int);
            HealthManager q166_13 = default(HealthManager);
            q166_0 = "Crawfather";
            q166_1 = EnemyHp.enemies[q166_0].hpFullDict[Mode];
            q166_2 = EnemyHp.enemies[q166_0].phases;
            q166_3 = fsm.GameObject.GetComponent<HealthManager>();
            q166_3.hp = q166_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q166_3, q166_1);
            q166_1 = (q166_1 - q166_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q166_1;
            k166_1 = fsm.GetFsmGameObject("Pin Wielder").Value.transform;
            q166_4 = fsm.GetFsmGameObject("Dagger").Value.transform;
            q166_5 = fsm.GetFsmGameObject("Tinies").Value.transform;
            q166_6 = EnemyHp.enemies["Pin Wielder Craw"].hpFullDict[Mode];
            q166_9 = k166_1.GetEnumerator();
            try {
            goto L_2518f;
            L_25140:;
            q166_10 = ((Transform)q166_9.Current).gameObject.GetComponent<HealthManager>();
            if (!(q166_10 != null)) goto L_2518f;
            q166_10.hp = q166_6;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q166_10, q166_6);
            L_2518f:;
            if (q166_9.MoveNext()) goto L_25140;
            goto L_251af;
            } finally {
            q166_11 = (q166_9 as System.IDisposable);
            if (!((object)(q166_11) != null)) goto L_251ae;
            q166_11.Dispose();
            L_251ae:;
            }
            L_251af:;
            q166_7 = EnemyHp.enemies["Dagger Craw"].hpFullDict[Mode];
            q166_9 = q166_4.GetEnumerator();
            try {
            goto L_25229;
            L_251da:;
            q166_12 = ((Transform)q166_9.Current).gameObject.GetComponent<HealthManager>();
            if (!(q166_12 != null)) goto L_25229;
            q166_12.hp = q166_7;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q166_12, q166_7);
            L_25229:;
            if (q166_9.MoveNext()) goto L_251da;
            goto L_25249;
            } finally {
            q166_11 = (q166_9 as System.IDisposable);
            if (!((object)(q166_11) != null)) goto L_25248;
            q166_11.Dispose();
            L_25248:;
            }
            L_25249:;
            q166_8 = EnemyHp.enemies["Tinie Craw"].hpFullDict[Mode];
            q166_9 = q166_5.GetEnumerator();
            try {
            goto L_252c3;
            L_25274:;
            q166_13 = ((Transform)q166_9.Current).gameObject.GetComponent<HealthManager>();
            if (!(q166_13 != null)) goto L_252c3;
            q166_13.hp = q166_8;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q166_13, q166_8);
            L_252c3:;
            if (q166_9.MoveNext()) goto L_25274;
            goto L_252e3;
            } finally {
            q166_11 = (q166_9 as System.IDisposable);
            if (!((object)(q166_11) != null)) goto L_252e2;
            q166_11.Dispose();
            L_252e2:;
            }
            L_252e3:;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v9, v1.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v6.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- CrawfatherBattleStart
        static bool CrawfatherBattleStart(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k168_1 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k168_2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            CustomLogicFsm v5 = default(CustomLogicFsm);
            FsmTransition[] t168_3 = default(FsmTransition[]);
            FsmTransition t168_4 = default(FsmTransition);
            k168_1 = fsm.GetState("Init");
            v0 = fsm.GetState("Idle");
            v1 = fsm.GetState("Enter");
            k168_2 = fsm.GetState("Start Wipe Audio");
            v2 = fsm.GetState("Lights Up");
            v3 = fsm.GetState("Crowd Roar");
            v4 = fsm.GetState("Crowd Idle");
            Act<Wait>(v1, 3).time = ((FsmFloat)(0f));
            Act<Wait>(k168_2, 1).time = ((FsmFloat)(0f));
            Act<SendEventToRegisterDelay>(v2, 8).delay = ((FsmFloat)(0f));
            Act<EaseSpriteColor>(v2, 2).time = ((FsmFloat)(0.001f));
            Act<EaseFloat>(v2, 4).time = ((FsmFloat)(0.001f));
            Act<Wait>(v2, 6).time = ((FsmFloat)(0.01f));
            Act<Wait>(v3, 4).time = ((FsmFloat)(0f));
            Act<Wait>(v4, 1).time = ((FsmFloat)(0.05f));
            v5 = new CustomLogicFsm(fsm, 0f, false);
            v5.action = ((Action<Fsm>)System.Delegate.Combine(v5.action, new Action<Fsm>((Fsm fsm) =>
        {
            BattleScene t169_1 = default(BattleScene);
            List<BattleWave> q169_0 = default(List<BattleWave>);
            BattleWave q169_1 = default(BattleWave);
            List<BattleWave> t169_2 = default(List<BattleWave>);
            t169_1 = fsm.GameObject.transform.parent.gameObject.GetComponent<BattleScene>();
            t169_1.battleStartPause = 0.25f;
            q169_0 = t169_1.waves;
            q169_1 = q169_0[(q169_0.Count - 1)];
            t169_2 = new List<BattleWave>();
            t169_2.Add(q169_0[(q169_0.Count - 1)]);
            t169_1.waves = t169_2;
            q169_1.startDelay = 0f;
            fsm.FsmComponent.SendEvent("ENTER");
        })));
            v0.Actions = InsertInArray<FsmStateAction>(v0.Actions, v5, 0);
            t168_3 = new FsmTransition[1];
            t168_4 = new FsmTransition();
            t168_4.FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            t168_4.ToFsmState = v0;
            t168_3[0] = t168_4;
            k168_1.Transitions = t168_3;
            SetTransitionToState(v0, v1, 1);
            v2.Actions = RemoveFromArray<FsmStateAction>(v2.Actions, 8);
            v2.Actions = RemoveFromArray<FsmStateAction>(v2.Actions, 7);
            v4.Actions = RemoveFromArray<FsmStateAction>(v4.Actions, 1);
            return true;
        }

        // ---- CrawfatherCorpseControl
        static bool CrawfatherCorpseControl(Fsm fsm)
        {
            FsmState k170_1 = default(FsmState);
            FsmState v0 = default(FsmState);
            CustomLogicFsm v1 = default(CustomLogicFsm);
            FsmState k170_2 = default(FsmState);
            k170_1 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v0 = fsm.GetState("Blow");
            k170_2 = fsm.GetState("Land");
            v1 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v1.action = ((Action<Fsm>)System.Delegate.Combine(v1.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v0.Actions[6].Enabled = false;
            k170_2.Actions = InsertInArray<FsmStateAction>(k170_2.Actions, v1, 0);
            SetTransitionToState(k170_1, v0, 0);
            return true;
        }

        // ---- GurrTheOutcastControl
        static bool GurrTheOutcastControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            FsmState v6 = default(FsmState);
            FsmState k172_1 = default(FsmState);
            CustomLogicFsm v7 = default(CustomLogicFsm);
            CustomLogicFsm v8 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Set HPs");
            v3 = fsm.GetState("Pos Choice");
            v4 = fsm.GetState("Pos 2");
            v5 = fsm.GetState("Ambush Antic");
            fsm.GetState("Burst Out");
            k172_1 = fsm.GetState("Intro Roar");
            v6 = fsm.GetState("Hiding");
            Act<Wait>(v5, 2).time = ((FsmFloat)(0.01f));
            Act<Wait>(k172_1, 3).time = ((FsmFloat)(0.1f));
            v7 = new CustomLogicFsm(fsm, 0f, false);
            v7.action = ((Action<Fsm>)System.Delegate.Combine(v7.action, new Action<Fsm>((Fsm fsm) =>
        {
            Vector3 q173_0 = default(Vector3);
            GameObject t173_1 = default(GameObject);
            CustomTrigger t173_3 = default(CustomTrigger);
            q173_0 = fsm.GameObject.transform.position;
            t173_1 = CreateTrigger("Bone_East_18b");
            var d173_2 = t173_1.transform.position;
            t173_1.transform.position = new Vector3((q173_0.x - 1e+01f), (q173_0.y - 5f), q173_0.z);
            t173_3 = t173_1.AddComponent<CustomTrigger>();
            t173_3.fsm = fsm;
            t173_3.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t173_3.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            PlayMakerFSM.BroadcastEvent("BG CLOSE");
            fsm.FsmComponent.SendEvent("START");
        })));
        })));
            v6.Actions = InsertInArray<FsmStateAction>(v6.Actions, v7, 0);
            v1.Actions = RemoveFromArray<FsmStateAction>(v1.Actions, 4);
            SetTransitionToState(v3, v4, 0);
            SetTransitionToState(v3, v4, 2);
            v8 = new CustomLogicFsm(fsm, 0f, false);
            v8.action = ((Action<Fsm>)System.Delegate.Combine(v8.action, new Action<Fsm>((Fsm _) =>
        {
            string q175_0 = default(string);
            int q175_1 = default(int);
            PhaseHp[] q175_2 = default(PhaseHp[]);
            HealthManager q175_3 = default(HealthManager);
            q175_0 = "Gurr the Outcast";
            q175_1 = EnemyHp.enemies[q175_0].hpFullDict[Mode];
            q175_2 = EnemyHp.enemies[q175_0].phases;
            q175_3 = fsm.GameObject.GetComponent<HealthManager>();
            q175_3.hp = q175_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q175_3, q175_1);
            fsm.GetFsmInt("HP").Value = q175_1;
            q175_1 = (q175_1 - q175_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q175_1;
            q175_1 = (q175_1 - q175_2[1].hp);
            fsm.GetFsmInt("Rage HP").Value = q175_1;
        })));
            v2.Actions = InsertInArray<FsmStateAction>(v2.Actions, v8, v2.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(k172_1.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- GurrTheOutcastTrapBenchControl
        static bool GurrTheOutcastTrapBenchControl(Fsm fsm)
        {
            UnityEngine.Object.Destroy(fsm.GameObject);
            return true;
        }

        // ---- GurrTheOutcastBossSceneControl
        static bool GurrTheOutcastBossSceneControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k178_1 = default(FsmState);
            FsmTransition[] t178_2 = default(FsmTransition[]);
            FsmTransition t178_3 = default(FsmTransition);
            v0 = fsm.GetState("Init");
            v1 = fsm.GetState("Encountered");
            k178_1 = fsm.GetState("Idle");
            v2 = fsm.GetState("Gate Sfx");
            SetTransitionToState(v0, v1, 0);
            SetTransitionToState(v0, v1, 2);
            t178_2 = new FsmTransition[1];
            t178_3 = new FsmTransition();
            t178_3.FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            t178_3.ToFsmState = v2;
            t178_2[0] = t178_3;
            k178_1.Transitions = t178_2;
            return true;
        }

        // ---- GurrTheOutcastCorpseControl
        static bool GurrTheOutcastCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            FsmState k179_1 = default(FsmState);
            v0 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            k179_1 = fsm.GetState("Land");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v1.Actions[11].Enabled = false;
            k179_1.Actions = InsertInArray<FsmStateAction>(k179_1.Actions, v2, 0);
            SetTransitionToState(v0, v1, 0);
            k179_1.Transitions = new FsmTransition[0];
            return true;
        }

        // ---- NylethBossSceneControl
        static bool NylethBossSceneControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k181_1 = default(FsmState);
            FsmTransition[] t181_2 = default(FsmTransition[]);
            FsmTransition t181_3 = default(FsmTransition);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            v0 = fsm.GetState("Init");
            v1 = fsm.GetState("Unencountered");
            v2 = fsm.GetState("Scream");
            k181_1 = fsm.GetState("Floor Break");
            v3 = fsm.GetState("Roof Up");
            Act<Wait>(v2, 9).time = ((FsmFloat)(0.1f));
            Act<Wait>(k181_1, 8).time = ((FsmFloat)(0.3f));
            Act<Wait>(v3, 6).time = ((FsmFloat)(0f));
            SetTransitionToState(v0, v1, 2);
            t181_2 = new FsmTransition[1];
            t181_3 = new FsmTransition();
            t181_3.FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            t181_3.ToFsmState = v2;
            t181_2[0] = t181_3;
            v1.Transitions = t181_2;
            v4 = new CustomLogicFsm(fsm, 0f, false);
            v4.action = ((Action<Fsm>)System.Delegate.Combine(v4.action, new Action<Fsm>((Fsm fsm) =>
        {
            fsm.Variables.FindFsmGameObject("Terrain Intro").Value.SetActive(false);
        })));
            v0.Actions = InsertInArray<FsmStateAction>(v0.Actions, v4, 5);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v2.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- NylethControl
        static bool NylethControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm _) =>
        {
            string q185_0 = default(string);
            int q185_1 = default(int);
            PhaseHp[] q185_2 = default(PhaseHp[]);
            HealthManager q185_3 = default(HealthManager);
            q185_0 = "Nyleth";
            q185_1 = EnemyHp.enemies[q185_0].hpFullDict[Mode];
            q185_2 = EnemyHp.enemies[q185_0].phases;
            q185_3 = fsm.GameObject.GetComponent<HealthManager>();
            q185_3.hp = q185_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q185_3, q185_1);
            q185_1 = (q185_1 - q185_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q185_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, v1.Actions.Length);
            return true;
        }

        // ---- NylethCorpseControl
        static bool NylethCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            FsmState k186_1 = default(FsmState);
            v0 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            k186_1 = fsm.GetState("Land");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, 0);
            SetTransitionToState(v0, v1, 0);
            k186_1.Transitions = new FsmTransition[0];
            return true;
        }

        // ---- PinstressBossControl
        static bool PinstressBossControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k188_1 = default(FsmState);
            FsmState v4 = default(FsmState);
            CustomLogicFsm v5 = default(CustomLogicFsm);
            CustomLogicFsm v6 = default(CustomLogicFsm);
            GameObject v7 = default(GameObject);
            GameObject v8 = default(GameObject);
            GameObject v9 = default(GameObject);
            BoxCollider2D v10 = default(BoxCollider2D);
            BoxCollider2D v11 = default(BoxCollider2D);
            BoxCollider2D v12 = default(BoxCollider2D);
            DamageHero k188_2 = default(DamageHero);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Roar Antic");
            k188_1 = fsm.GetState("Roar");
            v3 = fsm.GetState("Recover");
            v4 = fsm.GetState("Recover End");
            fsm.GetState("Ground Tele Return");
            Act<Wait>(k188_1, 4).time = ((FsmFloat)(0.1f));
            Act<Wait>(v3, 1).time = ((FsmFloat)(0f));
            v5 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v5.action = ((Action<Fsm>)System.Delegate.Combine(v5.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v4.Actions = InsertInArray<FsmStateAction>(v4.Actions, v5, 0);
            v4.Actions = RemoveFromArray<FsmStateAction>(v4.Actions, 5);
            v4.Actions = RemoveFromArray<FsmStateAction>(v4.Actions, 4);
            v2.Actions = RemoveFromArray<FsmStateAction>(v2.Actions, 3);
            v4.Transitions = new FsmTransition[0];
            v6 = new CustomLogicFsm(fsm, 0f, false);
            v6.action = ((Action<Fsm>)System.Delegate.Combine(v6.action, new Action<Fsm>((Fsm _) =>
        {
            string q190_0 = default(string);
            int q190_1 = default(int);
            PhaseHp[] q190_2 = default(PhaseHp[]);
            HealthManager q190_3 = default(HealthManager);
            q190_0 = "Pinstress";
            q190_1 = EnemyHp.enemies[q190_0].hpFullDict[Mode];
            q190_2 = EnemyHp.enemies[q190_0].phases;
            q190_3 = fsm.GameObject.GetComponent<HealthManager>();
            q190_3.hp = q190_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q190_3, q190_1);
            q190_1 = (q190_1 - q190_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q190_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v6, v1.Actions.Length);
            v7 = new GameObject("Collider1");
            v8 = new GameObject("Collider2");
            v9 = new GameObject("DamageCollider1");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(v7, fsm.GameObject.scene);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(v8, fsm.GameObject.scene);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(v9, fsm.GameObject.scene);
            v7.transform.position = new Vector3(35.2f, 103f, -0.1f);
            v8.transform.position = new Vector3(59f, 95f, -0.1f);
            v9.transform.position = new Vector3(53.086f, 8e+01f, -0.1f);
            v9.layer = 22;
            v10 = v7.AddComponent<BoxCollider2D>();
            v11 = v8.AddComponent<BoxCollider2D>();
            v12 = v9.AddComponent<BoxCollider2D>();
            k188_2 = v9.AddComponent<DamageHero>();
            v10.size = new Vector2(1e+02f, 1f);
            v11.size = new Vector2(1f, 1e+02f);
            v12.size = new Vector2(1e+02f, 1f);
            k188_2.hazardType = (GlobalEnums.HazardType)(2);
            k188_2.OnDamagedHero = new UnityEngine.Events.UnityEvent();
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(k188_1.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- PinstressControl
        static bool PinstressControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k192_1 = default(FsmState);
            fsm.GetState("Pause");
            k192_1 = fsm.GetState("Check");
            v0 = fsm.GetState("Pinstress");
            SetTransitionToState(k192_1, v0, 1);
            return true;
        }

        // ---- PinstressNPCControl
        static bool PinstressNPCControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState k193_1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            fsm.GetState("Init");
            v0 = fsm.GetState("Snow Sleep");
            k193_1 = fsm.GetState("Wake 3");
            v1 = fsm.GetState("Battle Start");
            Act<Wait>(k193_1, 3).time = ((FsmFloat)(0f));
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            Vector3 q194_0 = default(Vector3);
            GameObject t194_1 = default(GameObject);
            CustomTrigger t194_3 = default(CustomTrigger);
            q194_0 = fsm.GameObject.transform.position;
            t194_1 = CreateTrigger("Peak_07");
            var d194_2 = t194_1.transform.position;
            t194_1.transform.position = new Vector3(q194_0.x, q194_0.y, q194_0.z);
            t194_3 = t194_1.AddComponent<CustomTrigger>();
            t194_3.fsm = fsm;
            t194_3.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t194_3.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            fsm.FsmComponent.SendEvent("TEST");
        })));
        })));
            UnityEngine.Object.Destroy(fsm.FsmComponent.gameObject.GetComponent<PlayMakerNPC>());
            v0.Actions = InsertInArray<FsmStateAction>(v0.Actions, v2, v0.Actions.Length);
            SetTransitionToState(k193_1, v1, 0);
            return true;
        }

        // ---- SethControl
        static bool SethControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k196_1 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmTransition[] t196_2 = default(FsmTransition[]);
            FsmTransition t196_3 = default(FsmTransition);
            GameObject t196_4 = default(GameObject);
            fsm.GetState("Init");
            k196_1 = fsm.GetState("Dormant");
            v0 = fsm.GetState("Wake Antic");
            v1 = fsm.GetState("Roar");
            Act<Wait>(v1, 6).time = ((FsmFloat)(0.1f));
            t196_2 = new FsmTransition[1];
            t196_3 = new FsmTransition();
            t196_3.FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            t196_3.ToFsmState = v0;
            t196_2[0] = t196_3;
            k196_1.Transitions = t196_2;
            t196_4 = new GameObject("Collider1");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(t196_4, fsm.GameObject.scene);
            // слой 8 (земля) и толще: стену слоя 0 Сет проскакивал рывком и застревал в выходе right1 (x 182)
            t196_4.layer = 8;
            t196_4.transform.position = new Vector3(181f, 7f, -0.1f);
            t196_4.AddComponent<BoxCollider2D>().size = new Vector2(3f, 1e+02f);
            t196_4.AddComponent<NonSlider>();
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v1.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- SethPhaseControl
        static bool SethPhaseControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm _) =>
        {
            string q199_0 = default(string);
            int q199_1 = default(int);
            PhaseHp[] q199_2 = default(PhaseHp[]);
            HealthManager q199_3 = default(HealthManager);
            q199_0 = "Shrine Guardian Seth";
            q199_1 = EnemyHp.enemies[q199_0].hpFullDict[Mode];
            q199_2 = EnemyHp.enemies[q199_0].phases;
            q199_3 = fsm.GameObject.GetComponent<HealthManager>();
            q199_3.hp = q199_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q199_3, q199_1);
            q199_1 = (q199_1 - q199_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q199_1;
            q199_1 = (q199_1 - q199_2[1].hp);
            fsm.GetFsmInt("P3 HP").Value = q199_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, v1.Actions.Length);
            return true;
        }

        // ---- SethCorpseControl
        static bool SethCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            FsmState k200_1 = default(FsmState);
            v0 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            k200_1 = fsm.GetState("Splash In");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            k200_1.Actions = InsertInArray<FsmStateAction>(k200_1.Actions, v2, 0);
            SetTransitionToState(v0, v1, 0);
            k200_1.Transitions = new FsmTransition[0];
            return true;
        }

        // ---- SkarrsingerKarmelitaBossControl
        static bool SkarrsingerKarmelitaBossControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState k202_1 = default(FsmState);
            FsmState v5 = default(FsmState);
            CustomLogicFsm v6 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Challenge Pause");
            v3 = fsm.GetState("Launch In Antic");
            k202_1 = fsm.GetState("Entry Pos");
            v4 = fsm.GetState("Enter R");
            v5 = fsm.GetState("Roar");
            Act<Wait>(v2, 1).time = ((FsmFloat)(0f));
            Act<Wait>(v5, 5).time = ((FsmFloat)(0.1f));
            SetTransitionToState(v2, v3, 0);
            SetTransitionToState(k202_1, v4, 0);
            v6 = new CustomLogicFsm(fsm, 0f, false);
            v6.action = ((Action<Fsm>)System.Delegate.Combine(v6.action, new Action<Fsm>((Fsm _) =>
        {
            string q203_0 = default(string);
            int q203_1 = default(int);
            PhaseHp[] q203_2 = default(PhaseHp[]);
            HealthManager q203_3 = default(HealthManager);
            q203_0 = "Skarrsinger Karmelita";
            q203_1 = EnemyHp.enemies[q203_0].hpFullDict[Mode];
            q203_2 = EnemyHp.enemies[q203_0].phases;
            q203_3 = fsm.GameObject.GetComponent<HealthManager>();
            q203_3.hp = q203_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q203_3, q203_1);
            q203_1 = (q203_1 - q203_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q203_1;
            q203_1 = (q203_1 - q203_2[1].hp);
            fsm.GetFsmInt("P3 HP").Value = q203_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v6, v1.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v5.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- SkarrsingerKarmelitaChallengeRegion
        static bool SkarrsingerKarmelitaChallengeRegion(Fsm fsm)
        {
            FsmState k205_1 = default(FsmState);
            FsmState v0 = default(FsmState);
            fsm.GetState("Init");
            k205_1 = fsm.GetState("Idle");
            fsm.GetState("In Region");
            v0 = fsm.GetState("Hornet Voice");
            Act<Wait>(fsm.GetState("Challenge 2"), 1).time = ((FsmFloat)(0f));
            SetTransitionToState(k205_1, v0, 0);
            return true;
        }

        // ---- SkarrsingerKarmelitaCorpseControl
        static bool SkarrsingerKarmelitaCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            FsmState k206_1 = default(FsmState);
            v0 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            k206_1 = fsm.GetState("Land");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            k206_1.Actions = InsertInArray<FsmStateAction>(k206_1.Actions, v2, 0);
            SetTransitionToState(v0, v1, 0);
            k206_1.Transitions = new FsmTransition[0];
            return true;
        }

        // ---- WatcherAtTheEdgeControl
        static bool WatcherAtTheEdgeControl(Fsm fsm)
        {
            Vector3 v1 = default(Vector3);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k208_1 = default(FsmState);
            FsmState k208_2 = default(FsmState);
            FsmState v4 = default(FsmState);
            Wait v5 = default(Wait);
            CustomLogicFsm v6 = default(CustomLogicFsm);
            CustomLogicFsm v7 = default(CustomLogicFsm);
            Type[] t208_3 = default(Type[]);
            GameObject t208_4 = default(GameObject);
            v1 = fsm.GameObject.transform.position;
            fsm.GameObject.transform.position = new Vector3((v1.x + 1e+01f), v1.y, v1.z);
            v2 = fsm.GetState("Init");
            k208_1 = fsm.GetState("Start State");
            v3 = fsm.GetState("Sleep");
            k208_2 = fsm.GetState("Wake Antic");
            fsm.GetState("Wake Roar 1");
            v4 = fsm.GetState("Wake Roar 2");
            Act<Wait>(k208_2, 2).time = ((FsmFloat)(0.1f));
            v5 = Act<Wait>(v4, 5);
            v5.time = ((FsmFloat)(0.1f));
            v4.Actions = InsertInArray<FsmStateAction>(v4.Actions, v5, v4.Actions.Length);
            v4.Actions = RemoveFromArray<FsmStateAction>(v4.Actions, 5);
            SetTransitionToState(k208_1, v3, 1);
            SetTransitionToState(k208_1, v3, 2);
            v6 = new CustomLogicFsm(fsm, 0f, false);
            v6.action = ((Action<Fsm>)System.Delegate.Combine(v6.action, new Action<Fsm>((Fsm fsm) =>
        {
            Vector3 q209_0 = default(Vector3);
            GameObject t209_1 = default(GameObject);
            CustomTrigger t209_3 = default(CustomTrigger);
            q209_0 = fsm.GameObject.transform.position;
            t209_1 = CreateTrigger("Coral_39");
            var d209_2 = t209_1.transform.position;
            t209_1.transform.position = new Vector3(q209_0.x, q209_0.y, q209_0.z);
            t209_3 = t209_1.AddComponent<CustomTrigger>();
            t209_3.fsm = fsm;
            t209_3.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t209_3.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            fsm.FsmComponent.SendEvent("WAKE");
        })));
        })));
            v3.Actions = InsertInArray<FsmStateAction>(v3.Actions, v6, v3.Actions.Length);
            v7 = new CustomLogicFsm(fsm, 0f, false);
            v7.action = ((Action<Fsm>)System.Delegate.Combine(v7.action, new Action<Fsm>((Fsm _) =>
        {
            string q211_0 = default(string);
            int q211_1 = default(int);
            PhaseHp[] q211_2 = default(PhaseHp[]);
            HealthManager q211_3 = default(HealthManager);
            q211_0 = "Watcher at the Edge";
            q211_1 = EnemyHp.enemies[q211_0].hpFullDict[Mode];
            q211_2 = EnemyHp.enemies[q211_0].phases;
            q211_3 = fsm.GameObject.GetComponent<HealthManager>();
            q211_3.hp = q211_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q211_3, q211_1);
            q211_1 = (q211_1 - q211_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q211_1;
        })));
            v2.Actions = InsertInArray<FsmStateAction>(v2.Actions, v7, v2.Actions.Length);
            t208_3 = new Type[1];
            t208_3[0] = typeof(BoxCollider2D);
            t208_4 = new GameObject("Collider1", t208_3);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(t208_4, fsm.GameObject.scene);
            t208_4.transform.position = new Vector3(174.5f, 8f, -0.1f);
            t208_4.GetComponent<BoxCollider2D>().size = new Vector2(1f, 1e+02f);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v4.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- WatcherAtTheEdgeBattleMusic
        static bool WatcherAtTheEdgeBattleMusic(Fsm fsm)
        {
            FsmState k213_1 = default(FsmState);
            FsmState v0 = default(FsmState);
            k213_1 = fsm.GetState("State 1");
            fsm.GetState("Music Pause");
            v0 = fsm.GetState("Music");
            Act<TransitionToAudioSnapshot>(v0, 1).transitionTime = ((FsmFloat)(0.5f));
            SetTransitionToState(k213_1, v0, 0);
            return true;
        }

        // ---- WatcherAtTheEdgeCorpseControl
        static bool WatcherAtTheEdgeCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k214_1 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k214_2 = default(FsmState);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            k214_1 = fsm.GetState("Land");
            v0 = fsm.GetState("Eaten");
            fsm.GetState("Roar Antic");
            v1 = fsm.GetState("Roar");
            v2 = fsm.GetState("Crust Pause");
            fsm.GetState("Crust Up");
            k214_2 = fsm.GetState("Fade Away");
            v3 = fsm.GetState("Drop Sword");
            Act<Wait>(v1, 0).time = ((FsmFloat)(0.1f));
            Act<Wait>(k214_2, 2).time = ((FsmFloat)(0.1f));
            Act<Wait>(k214_1, 7).time = ((FsmFloat)(0.1f));
            v4 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v4.action = ((Action<Fsm>)System.Delegate.Combine(v4.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v3.Actions = InsertInArray<FsmStateAction>(v3.Actions, v4, 0);
            v0.Actions = InsertInArray<FsmStateAction>(v0.Actions, v4, 0);
            v2.Actions = RemoveFromArray<FsmStateAction>(v2.Actions, 0);
            return true;
        }

        // ---- BellBeast
        static bool BellBeast(Fsm fsm)
        {
            FsmState k216_1 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            k216_1 = fsm.GetState("Submerged Init");
            fsm.GetState("Emerge Antic C");
            v1 = fsm.GetState("Init");
            Act<Wait>(k216_1, 5).time = ((FsmFloat)(0.1f));
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm _) =>
        {
            string q217_0 = default(string);
            int q217_1 = default(int);
            PhaseHp[] q217_2 = default(PhaseHp[]);
            q217_0 = "Bell Beast";
            q217_1 = EnemyHp.enemies[q217_0].hpFullDict[Mode];
            q217_2 = EnemyHp.enemies[q217_0].phases;
            fsm.GameObject.GetComponent<HealthManager>().hp = EnemyHp.enemies[q217_0].hpFullDict[Mode];
            q217_1 = (q217_1 - q217_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q217_1;
            q217_1 = (q217_1 - q217_2[1].hp);
            fsm.GetFsmInt("Rage HP").Value = q217_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, v1.Actions.Length);
            return true;
        }

        // ---- BellBeastReturnState
        static bool BellBeastReturnState(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k218_1 = default(FsmState);
            k218_1 = fsm.GetState("Init");
            v0 = fsm.GetState("Set Return State");
            SetTransitionToState(k218_1, v0, 0);
            return true;
        }

        // ---- BellBeastStartReturnBattle
        static bool BellBeastStartReturnBattle(Fsm fsm)
        {
            FsmState k219_1 = default(FsmState);
            fsm.GetState("Init");
            k219_1 = fsm.GetState("Scene Setup");
            Act<Wait>(fsm.GetState("Start Battle"), 1).time = ((FsmFloat)(0.5f));
            k219_1.Actions = RemoveFromArray<FsmStateAction>(k219_1.Actions, 4);
            return true;
        }

        // ---- BellBeastCorpseControl
        static bool BellBeastCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            Wait t220_1 = default(Wait);
            Wait v3 = default(Wait);
            FsmState v4 = default(FsmState);
            FsmStateAction[] t220_2 = default(FsmStateAction[]);
            FsmState v5 = default(FsmState);
            FsmStateAction[] t220_3 = default(FsmStateAction[]);
            FsmTransition[] t220_4 = default(FsmTransition[]);
            FsmTransition t220_5 = default(FsmTransition);
            v0 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            fsm.GetState("State 1");
            Act<Wait>(v1, 1).time = ((FsmFloat)(0.1f));
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            t220_1 = new Wait();
            t220_1.time = ((FsmFloat)(waitForBossDeathAnim));
            t220_1.finishEvent = FsmEvent.GetFsmEvent("FINISHED");
            v3 = t220_1;
            v4 = new FsmState(fsm);
            t220_2 = new FsmStateAction[1];
            t220_2[0] = v2;
            v4.Actions = t220_2;
            v5 = new FsmState(fsm);
            t220_3 = new FsmStateAction[1];
            t220_3[0] = v3;
            v5.Actions = t220_3;
            t220_4 = new FsmTransition[1];
            t220_5 = new FsmTransition();
            t220_5.FsmEvent = FsmEvent.GetFsmEvent("FINISHED");
            t220_5.ToFsmState = v4;
            t220_4[0] = t220_5;
            v5.Transitions = t220_4;
            v1.Transitions[0].ToFsmState = v5;
            v1.Transitions[0].FsmEvent = FsmEvent.GetFsmEvent("FINISHED");
            SetTransitionToState(v0, v1, 0);
            return true;
        }

        // ---- Lace1
        static bool Lace1(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState t222_1 = default(FsmState);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Encountered?");
            v3 = fsm.GetState("Refight");
            t222_1 = fsm.GetState("Dormant");
            t222_1.Actions[3].Enabled = false;
            SetTransitionToState(v2, v3, 0);
            t222_1.Transitions[0].FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            LaceStartsFromBlock(fsm);   // удар до сигнала старта больше не оставляет её в вечном парировании (FightFixes.cs)
            v4 = new CustomLogicFsm(fsm, 0f, false);
            v4.action = ((Action<Fsm>)System.Delegate.Combine(v4.action, new Action<Fsm>((Fsm _) =>
        {
            string q223_0 = default(string);
            int q223_1 = default(int);
            PhaseHp[] q223_2 = default(PhaseHp[]);
            HealthManager q223_3 = default(HealthManager);
            q223_0 = "Lace in Deep Docks";
            q223_1 = EnemyHp.enemies[q223_0].hpFullDict[Mode];
            q223_2 = EnemyHp.enemies[q223_0].phases;
            q223_3 = fsm.GameObject.GetComponent<HealthManager>();
            q223_3.hp = EnemyHp.enemies[q223_0].hpFullDict[Mode];
            q223_1 = (q223_1 - q223_2[0].hp);
            fsm.GetFsmInt("Rage HP").Value = q223_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v4, v1.Actions.Length);
            return true;
        }

        // ---- Lace1CorpseControl
        static bool Lace1CorpseControl(Fsm fsm)
        {
            FsmState k224_1 = default(FsmState);
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState k224_2 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            FsmStateAction[] t224_3 = default(FsmStateAction[]);
            k224_1 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v0 = fsm.GetState("Blow");
            k224_2 = fsm.GetState("Land");
            v1 = fsm.GetState("Jump Antic");
            Act<Wait>(k224_2, 3).time = ((FsmFloat)(1f));
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            SetTransitionToState(k224_1, v0, 0);
            t224_3 = new FsmStateAction[1];
            t224_3[0] = v2;
            v1.Actions = t224_3;
            v1.Transitions = new FsmTransition[0];
            return true;
        }

        // ---- Moorwing
        static bool Moorwing(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            Type[] t226_1 = default(Type[]);
            GameObject t226_2 = default(GameObject);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Roar");
            v3 = fsm.GetState("Quick Roar");
            Act<Wait>(v2, 2).time = ((FsmFloat)(0.1f));
            Act<Wait>(v3, 0).time = ((FsmFloat)(0.1f));
            v4 = new CustomLogicFsm(fsm, 0f, false);
            v4.action = ((Action<Fsm>)System.Delegate.Combine(v4.action, new Action<Fsm>((Fsm _) =>
        {
            string q227_0 = default(string);
            int q227_1 = default(int);
            PhaseHp[] q227_2 = default(PhaseHp[]);
            HealthManager q227_3 = default(HealthManager);
            q227_0 = "Moorwing";
            q227_1 = EnemyHp.enemies[q227_0].hpFullDict[Mode];
            q227_2 = EnemyHp.enemies[q227_0].phases;
            q227_3 = fsm.GameObject.GetComponent<HealthManager>();
            q227_3.hp = EnemyHp.enemies[q227_0].hpFullDict[Mode];
            q227_1 = (q227_1 - q227_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q227_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v4, v1.Actions.Length);
            t226_1 = new Type[1];
            t226_1[0] = typeof(BoxCollider2D);
            t226_2 = new GameObject("Collider1", t226_1);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(t226_2, fsm.GameObject.scene);
            t226_2.transform.position = new Vector3(104.465f, 16f, -0.1f);
            t226_2.GetComponent<BoxCollider2D>().size = new Vector2(1f, 1e+02f);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v2.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- MoorwingTensionAudio
        static bool MoorwingTensionAudio(Fsm fsm)
        {
            UnityEngine.Object.Destroy(fsm.FsmComponent);
            return true;
        }

        // ---- MoorwingCorpseControl
        static bool MoorwingCorpseControl(Fsm fsm)
        {
            bool bossDeadSent = default(bool);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            CustomLogicFsm v5 = default(CustomLogicFsm);
            Wait t230_1 = default(Wait);
            Wait v6 = default(Wait);
            FsmState v7 = default(FsmState);
            FsmStateAction[] t230_2 = default(FsmStateAction[]);
            FsmState v8 = default(FsmState);
            FsmStateAction[] t230_3 = default(FsmStateAction[]);
            FsmTransition[] t230_4 = default(FsmTransition[]);
            FsmTransition t230_5 = default(FsmTransition);
            FsmTransition[] t230_6 = default(FsmTransition[]);
            FsmTransition t230_7 = default(FsmTransition);
            CustomLogicFsm v9 = default(CustomLogicFsm);
            v1 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v2 = fsm.GetState("Blow");
            v3 = fsm.GetState("Land");
            fsm.GetState("Land Check");
            v4 = fsm.GetState("Fall");
            v5 = new CustomLogicFsm(fsm, 0f, false);
            bossDeadSent = false;
            v5.action = ((Action<Fsm>)System.Delegate.Combine(v5.action, new Action<Fsm>((Fsm fsm) =>
        {
            if (!bossDeadSent) goto L_26797;
            return;
            L_26797:;
            bossDeadSent = true;
            BossDead();
        })));
            t230_1 = new Wait();
            t230_1.time = ((FsmFloat)(waitForBossDeathAnim));
            t230_1.finishEvent = FsmEvent.GetFsmEvent("FINISHED");
            v6 = t230_1;
            v7 = new FsmState(fsm);
            t230_2 = new FsmStateAction[1];
            t230_2[0] = v5;
            v7.Actions = t230_2;
            v8 = new FsmState(fsm);
            t230_3 = new FsmStateAction[1];
            t230_3[0] = v6;
            v8.Actions = t230_3;
            t230_4 = new FsmTransition[1];
            t230_5 = new FsmTransition();
            t230_5.FsmEvent = FsmEvent.GetFsmEvent("FINISHED");
            t230_5.ToFsmState = v7;
            t230_4[0] = t230_5;
            v8.Transitions = t230_4;
            t230_6 = new FsmTransition[1];
            t230_7 = new FsmTransition();
            t230_7.ToFsmState = v8;
            t230_7.FsmEvent = FsmEvent.GetFsmEvent("FINISHED");
            t230_6[0] = t230_7;
            v3.Transitions = t230_6;
            v2.Actions[5].Enabled = false;
            v9 = new CustomLogicFsm(fsm, (waitForBossDeathAnim + 3.5f), true);
            v9.action = ((Action<Fsm>)System.Delegate.Combine(v9.action, new Action<Fsm>((Fsm _) =>
        {
            GopBossScene q232_0 = default(GopBossScene);
            BepInEx.Logging.ManualLogSource s267fe_0 = default(BepInEx.Logging.ManualLogSource);
            if (!bossDeadSent) goto L_267c1;
            return;
            L_267c1:;
            if (!InSequence) goto L_267cf;
            if (!HeroDead) goto L_267d0;
            L_267cf:;
            return;
            L_267d0:;
            q232_0 = CurrentScene;
            if (!((object)(q232_0) != null)) goto L_267eb;
            if (!(q232_0.bossName != "Moorwing")) goto L_267ec;
            L_267eb:;
            return;
            L_267ec:;
            bossDeadSent = true;
            s267fe_0 = GopLog;
            if (((object)(GopLog) != null)) goto L_267fe;
            goto L_26808;
            L_267fe:;
            s267fe_0.LogInfo("Moorwing: the corpse did not land, sending the boss-dead signal by the fail-safe");
            L_26808:;
            BossDead();
        })));
            v2.Actions = InsertInArray<FsmStateAction>(v2.Actions, v9, v2.Actions.Length);
            SetTransitionToState(v1, v2, 0);
            SetTransitionToState(v2, v4, 0);
            SetTransitionToState(v3, v8, 0);
            return true;
        }

        // ---- SkullTyrant
        static bool SkullTyrant(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k233_1 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            CustomLogicFsm v6 = default(CustomLogicFsm);
            CustomLogicFsm v7 = default(CustomLogicFsm);
            GameObject t233_2 = default(GameObject);
            v1 = fsm.GetState("Init");
            k233_1 = fsm.GetState("State Check");
            v2 = fsm.GetState("In Roof");
            v3 = fsm.GetState("Wake Roar");
            v4 = fsm.GetState("Rewake Pause");
            v5 = fsm.GetState("Rewake Antic");
            Act<Wait>(v3, 4).time = ((FsmFloat)(0.1f));
            Act<Wait>(v4, 1).time = ((FsmFloat)(0f));
            Act<Wait>(v5, 1).time = ((FsmFloat)(0.1f));
            v6 = new CustomLogicFsm(fsm, 0f, false);
            v6.action = ((Action<Fsm>)System.Delegate.Combine(v6.action, new Action<Fsm>((Fsm fsm) =>
        {
            fsm.FsmComponent.SendEvent("WOKEN");
        })));
            SetTransitionToState(k233_1, v2, 0);
            SetTransitionToState(k233_1, v2, 2);
            SetTransitionToState(k233_1, v2, 3);
            k233_1.Actions = InsertInArray<FsmStateAction>(k233_1.Actions, v6, 4);
            v7 = new CustomLogicFsm(fsm, 0f, false);
            v7.action = ((Action<Fsm>)System.Delegate.Combine(v7.action, new Action<Fsm>((Fsm _) =>
        {
            string q235_0 = default(string);
            HealthManager q235_1 = default(HealthManager);
            q235_0 = "Skull Tyrant";
            var d235_1 = EnemyHp.enemies[q235_0].hpFullDict[Mode];
            var d235_2 = EnemyHp.enemies[q235_0].phases;
            q235_1 = fsm.GameObject.GetComponent<HealthManager>();
            q235_1.hp = EnemyHp.enemies[q235_0].hpFullDict[Mode];
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v7, v1.Actions.Length);
            t233_2 = ((GameObject)UnityEngine.Object.Instantiate(((GameObject)BundleResource("Black")), fsm.GameObject.scene));
            t233_2.AddComponent<BoxCollider2D>();
            t233_2.layer = 8;
            t233_2.AddComponent<NonSlider>();   // за невидимую стену нельзя цепляться
            t233_2.transform.position = new Vector3(24.2221f, 15f, -0.3f);
            t233_2.transform.localScale = new Vector3(25.2948f, 31.931f, 1f);
            t233_2.GetComponent<MeshRenderer>().enabled = false;
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v3.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- SkullTyrantCorpseControl
        static bool SkullTyrantCorpseControl(Fsm fsm)
        {
            FsmState k237_1 = default(FsmState);
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            k237_1 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v0 = fsm.GetState("Blow");
            v1 = fsm.GetState("Land");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v0.Actions[6].Enabled = false;
            SetTransitionToState(k237_1, v0, 0);
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, (v1.Actions.Length - 1));
            return true;
        }

        // ---- SkullTyrantAudioTension
        static bool SkullTyrantAudioTension(Fsm fsm)
        {
            fsm.FsmComponent.gameObject.SetActive(false);
            return true;
        }

        // ---- SecondSentielControl
        static bool SecondSentielControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k240_1 = default(FsmState);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Encountered");
            k240_1 = fsm.GetState("Enc Wake");
            v3 = fsm.GetState("Become Active");
            Act<Wait>(k240_1, 3).time = ((FsmFloat)(0f));
            Act<Wait>(v3, 2).time = ((FsmFloat)(0.01f));
            SetTransitionToState(v1, v2, 1);
            SetTransitionToState(v1, v2, 2);
            v4 = new CustomLogicFsm(fsm, 0f, false);
            v4.action = ((Action<Fsm>)System.Delegate.Combine(v4.action, new Action<Fsm>((Fsm _) =>
        {
            string q241_0 = default(string);
            int q241_1 = default(int);
            PhaseHp[] q241_2 = default(PhaseHp[]);
            HealthManager q241_3 = default(HealthManager);
            q241_0 = "Second Sentiel";
            q241_1 = EnemyHp.enemies[q241_0].hpFullDict[Mode];
            q241_2 = EnemyHp.enemies[q241_0].phases;
            q241_3 = fsm.GameObject.GetComponent<HealthManager>();
            q241_3.hp = q241_1;
            q241_1 = (q241_1 - q241_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q241_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v4, (v1.Actions.Length - 1));
            return true;
        }

        // ---- SecondSentielBossSceneControl
        static bool SecondSentielBossSceneControl(Fsm fsm)
        {
            FsmState k242_1 = default(FsmState);
            FsmState v0 = default(FsmState);
            FsmTransition[] t242_2 = default(FsmTransition[]);
            FsmTransition t242_3 = default(FsmTransition);
            fsm.GetState("Init");
            k242_1 = fsm.GetState("Idle");
            fsm.GetState("Arena Start");
            v0 = fsm.GetState("Skip Arena");
            t242_2 = new FsmTransition[1];
            t242_3 = new FsmTransition();
            t242_3.FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            t242_3.ToFsmState = v0;
            t242_2[0] = t242_3;
            k242_1.Transitions = t242_2;
            return true;
        }

        // ---- SecondSentielCorpseControl
        static bool SecondSentielCorpseControl(Fsm fsm)
        {
            FsmState k243_1 = default(FsmState);
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            k243_1 = fsm.GetState("Death Hit");
            fsm.GetState("Steam");
            v0 = fsm.GetState("Blow");
            v1 = fsm.GetState("Land");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, v1.Actions.Length);
            SetTransitionToState(k243_1, v0, 0);
            v1.Transitions = new FsmTransition[0];
            return true;
        }

        // ---- VoltvyrmControl
        static bool VoltvyrmControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k245_1 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k245_2 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            CustomLogicFsm v6 = default(CustomLogicFsm);
            FsmTransition[] t245_3 = default(FsmTransition[]);
            FsmTransition t245_4 = default(FsmTransition);
            CustomLogicFsm v7 = default(CustomLogicFsm);
            CustomLogicFsm v8 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            k245_1 = fsm.GetState("Dormant");
            v2 = fsm.GetState("Intro Pause");
            k245_2 = fsm.GetState("Intro Antic");
            v3 = fsm.GetState("Roar");
            v4 = fsm.GetState("Death Hit");
            v5 = fsm.GetState("Blow");
            Act<Wait>(v2, 0).time = ((FsmFloat)(0f));
            Act<Wait>(k245_2, 1).time = ((FsmFloat)(0f));
            Act<Wait>(v3, 13).time = ((FsmFloat)(0.1f));
            v6 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v6.action = ((Action<Fsm>)System.Delegate.Combine(v6.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v5.Actions[10].Enabled = false;
            SetTransitionToState(v4, v5, 0);
            v5.Actions = InsertInArray<FsmStateAction>(v5.Actions, v6, 0);
            v5.Transitions = new FsmTransition[0];
            t245_3 = new FsmTransition[1];
            t245_4 = new FsmTransition();
            t245_4.FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            t245_4.ToFsmState = v2;
            t245_3[0] = t245_4;
            k245_1.Transitions = t245_3;
            v7 = new CustomLogicFsm(fsm, 0f, false);
            v7.action = ((Action<Fsm>)System.Delegate.Combine(v7.action, new Action<Fsm>((Fsm _) =>
        {
            GameObject t247_1 = default(GameObject);
            t247_1 = fsm.GameObject.transform.parent.transform.Find("Tendrils").gameObject;
            UnityEngine.Object.Destroy(t247_1.GetComponent<DeactivateIfPlayerdataTrue>());
            t247_1.SetActive(true);
        })));
            v8 = new CustomLogicFsm(fsm, 0f, false);
            v8.action = ((Action<Fsm>)System.Delegate.Combine(v8.action, new Action<Fsm>((Fsm _) =>
        {
            string q248_0 = default(string);
            int q248_1 = default(int);
            PhaseHp[] q248_2 = default(PhaseHp[]);
            HealthManager q248_3 = default(HealthManager);
            q248_0 = "Voltvyrm";
            q248_1 = EnemyHp.enemies[q248_0].hpFullDict[Mode];
            q248_2 = EnemyHp.enemies[q248_0].phases;
            q248_3 = fsm.GameObject.GetComponent<HealthManager>();
            q248_3.hp = q248_1;
            q248_1 = (q248_1 - q248_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q248_1;
            q248_1 = (q248_1 - q248_2[1].hp);
            fsm.GetFsmInt("P3 HP").Value = q248_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v8, v1.Actions.Length);
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v7, v1.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v3.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- CrustKingKhanControl
        static bool CrustKingKhanControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            FsmState v6 = default(FsmState);
            FsmState v7 = default(FsmState);
            FsmState v8 = default(FsmState);
            FsmState k250_1 = default(FsmState);
            FsmState k250_2 = default(FsmState);
            FsmState k250_3 = default(FsmState);
            CustomLogicFsm v9 = default(CustomLogicFsm);
            CustomLogicFsm v10 = default(CustomLogicFsm);
            CustomLogicFsm v11 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = fsm.GetState("Dormant");
            v3 = fsm.GetState("Start Pos");
            v4 = fsm.GetState("Intro Roar");
            fsm.GetState("Refight Pos");
            fsm.GetState("Refight Antic");
            v5 = fsm.GetState("Air Roar");
            v6 = fsm.GetState("Death Stagger");
            v7 = fsm.GetState("Death Fall");
            k250_1 = fsm.GetState("Get Item");
            k250_2 = fsm.GetState("Grab Idle");
            k250_3 = fsm.GetState("Yank");
            v8 = fsm.GetState("Hornet Land");
            fsm.GetState("Final Rumble");
            Act<Wait>(v4, 8).time = ((FsmFloat)(0.1f));
            Act<Wait>(v5, 8).time = ((FsmFloat)(0.1f));
            Act<IntCompare>(k250_3, 2).integer2 = ((FsmInt)(2));
            v9 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v9.action = ((Action<Fsm>)System.Delegate.Combine(v9.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v10 = new CustomLogicFsm(fsm, 0f, false);
            v10.action = ((Action<Fsm>)System.Delegate.Combine(v10.action, new Action<Fsm>((Fsm fsm) =>
        {
            fsm.FsmComponent.SendEvent("YANK");
        })));
            SetTransitionToState(v2, v3, 1);
            SetTransitionToState(v6, v7, 0);
            v8.Actions = InsertInArray<FsmStateAction>(v8.Actions, v9, 0);
            k250_2.Actions = InsertInArray<FsmStateAction>(k250_2.Actions, v10, 0);
            k250_1.Actions = RemoveFromArray<FsmStateAction>(k250_1.Actions, 1);
            v11 = new CustomLogicFsm(fsm, 0f, false);
            v11.action = ((Action<Fsm>)System.Delegate.Combine(v11.action, new Action<Fsm>((Fsm _) =>
        {
            string q253_0 = default(string);
            int q253_1 = default(int);
            PhaseHp[] q253_2 = default(PhaseHp[]);
            HealthManager q253_3 = default(HealthManager);
            q253_0 = "Crust King Khann";
            q253_1 = EnemyHp.enemies[q253_0].hpFullDict[Mode];
            q253_2 = EnemyHp.enemies[q253_0].phases;
            q253_3 = fsm.GameObject.GetComponent<HealthManager>();
            q253_3.hp = q253_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q253_3, q253_1);
            fsm.GetFsmInt("HP").Value = q253_1;
            q253_1 = (q253_1 - q253_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q253_1;
            q253_1 = (q253_1 - q253_2[1].hp);
            fsm.GetFsmInt("P3 HP").Value = q253_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v11, v1.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v4.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- CrustKingKhanBossSceneControl
        static bool CrustKingKhanBossSceneControl(Fsm fsm)
        {
            FsmState init = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState k255_1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            Type[] t255_2 = default(Type[]);
            GameObject t255_3 = default(GameObject);
            init = fsm.GetState("Init");
            k255_1 = fsm.GetState("Enter");
            v1 = fsm.GetState("Pre Intro Roar");
            fsm.GetState("Encountered Pause");
            v2 = fsm.GetState("Throne Rumble");
            v3 = fsm.GetState("Spears Up");
            Act<Wait>(k255_1, 3).time = ((FsmFloat)(0.01f));
            Act<Wait>(v1, 2).time = ((FsmFloat)(0.01f));
            Act<Wait>(v2, 1).time = ((FsmFloat)(0.1f));
            Act<Wait>(v3, 1).time = ((FsmFloat)(0.1f));
            Act<AudioPlayerOneShotSingle>(v2, 3).delay = ((FsmFloat)(0f));
            v4 = new CustomLogicFsm(fsm, 0f, false);
            v4.action = ((Action<Fsm>)System.Delegate.Combine(v4.action, new Action<Fsm>((Fsm fsm) =>
        {
            Act<FindNamedChild>(init, 3).storeResult.Value.SetActive(false);
        })));
            init.Actions = InsertInArray<FsmStateAction>(init.Actions, v4, (init.Actions.Length - 1));
            SetTransitionToState(k255_1, v2, 0);
            SetTransitionToState(k255_1, v2, 1);
            t255_2 = new Type[1];
            t255_2[0] = typeof(BoxCollider2D);
            t255_3 = new GameObject("Collider1", t255_2);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(t255_3, fsm.GameObject.scene);
            t255_3.transform.position = new Vector3(21f, 253f, -0.1f);
            t255_3.GetComponent<BoxCollider2D>().size = new Vector2(1e+02f, 1f);
            t255_3.layer = 8;
            return true;
        }

        // ---- LostGarmondControl
        static bool LostGarmondControl(Fsm fsm)
        {
            Vector3 v1 = default(Vector3);
            GameObject k257_1 = default(GameObject);
            FsmState v2 = default(FsmState);
            FsmState k257_2 = default(FsmState);
            CustomLogicFsm v3 = default(CustomLogicFsm);
            k257_1 = fsm.GameObject;
            v1 = fsm.GameObject.transform.position;
            k257_1.transform.position = new Vector3((v1.x + 12f), v1.y, v1.z);
            k257_1.transform.localScale = new Vector3(1f, 1f, 1f);
            v2 = fsm.GetState("Init");
            k257_2 = fsm.GetState("Intro Roar");
            Act<Wait>(fsm.GetState("Sting"), 2).time = ((FsmFloat)(0.01f));
            v3 = new CustomLogicFsm(fsm, 0f, false);
            v3.action = ((Action<Fsm>)System.Delegate.Combine(v3.action, new Action<Fsm>((Fsm _) =>
        {
            string q258_0 = default(string);
            int q258_1 = default(int);
            HealthManager q258_2 = default(HealthManager);
            q258_0 = "Lost Garmond";
            q258_1 = EnemyHp.enemies[q258_0].hpFullDict[Mode];
            var d258_1 = EnemyHp.enemies[q258_0].phases;
            q258_2 = fsm.GameObject.GetComponent<HealthManager>();
            q258_2.hp = q258_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q258_2, q258_1);
        })));
            v2.Actions = InsertInArray<FsmStateAction>(v2.Actions, v3, v2.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(k257_2.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- LostGarmondCorpseControl
        static bool LostGarmondCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k260_1 = default(FsmState);
            CustomLogicFsm v3 = default(CustomLogicFsm);
            v0 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            k260_1 = fsm.GetState("Land");
            v2 = fsm.GetState("Activate NPC");
            v1.Actions[5].Enabled = false;
            v3 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v3.action = ((Action<Fsm>)System.Delegate.Combine(v3.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            k260_1.Actions = InsertInArray<FsmStateAction>(k260_1.Actions, v3, 0);
            v2.Actions = new FsmStateAction[0];
            SetTransitionToState(v0, v1, 0);
            v2.Transitions = new FsmTransition[0];
            return true;
        }

        // ---- LostLaceIntroControl
        static bool LostLaceIntroControl(Fsm fsm)
        {
            FsmState init = default(FsmState);
            int laceAppearSpeed = default(int);
            FsmState v1 = default(FsmState);
            FsmState k262_1 = default(FsmState);
            FsmState v2 = default(FsmState);
            CustomLogicFsm v3 = default(CustomLogicFsm);
            PlayerData.instance.EncounteredLostLace = true;
            init = fsm.GetState("Init");
            fsm.GetState("Encountered");
            v1 = fsm.GetState("Lace Re-emerge");
            fsm.GetState("Check Encountered");
            k262_1 = fsm.GetState("Lace Roar");
            fsm.GetState("Silk Scream");
            v2 = fsm.GetState("Title Up");
            laceAppearSpeed = 17;
            Act<Wait>(v1, 11).time = ((FsmFloat)((Act<Wait>(v1, 11).time.Value / ((float)(laceAppearSpeed)))));
            Act<Wait>(k262_1, 4).time = ((FsmFloat)(0.1f));
            Act<Wait>(v2, 0).time = ((FsmFloat)(0.01f));
            SetTransitionToState(k262_1, v2, 0);
            v3 = new CustomLogicFsm(fsm, 0f, false);
            v3.action = ((Action<Fsm>)System.Delegate.Combine(v3.action, new Action<Fsm>((Fsm fsm) =>
        {
            SetAnimatorSpeed(Act<FindNamedChild>(init, 5).storeResult.Value, ((float)(laceAppearSpeed)));
        })));
            init.Actions = InsertInArray<FsmStateAction>(init.Actions, v3, (init.Actions.Length - 1));
            // 0.9.15: в игре героиню держит вход door_entry, а мод входит не через него, и на крике можно было ходить.
            // Держим от появления Лейс; отпускает сама игра в «Begin Battle» (RegainControl, StartAnimationControlToIdle)
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, new FsmCall { Run = () => Plugin.HoldHeroForLace(fsm) }, 0);
            return true;
        }

        // ---- LostLaceBossTitle
        static bool LostLaceBossTitle(Fsm fsm)
        {
            fsm.GetState("Init");
            Act<Wait>(fsm.GetState("Title Up"), 1).time = ((FsmFloat)(0.5f));
            return true;
        }

        // ---- LostLaceGrandMother
        static bool LostLaceGrandMother(Fsm fsm)
        {
            fsm.GameObject.SetActive(false);
            return true;
        }

        // ---- LostLaceBossControl
        static bool LostLaceBossControl(Fsm fsm)
        {
            FsmState init = default(FsmState);
            int laceAppearSpeed = default(int);
            CustomLogicFsm customActionSpeedUpAnimation = default(CustomLogicFsm);
            FsmState k266_1 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k266_2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmStateAction[] t266_3 = default(FsmStateAction[]);
            CustomLogicFsm v5 = default(CustomLogicFsm);
            init = fsm.GetState("Init");
            k266_1 = fsm.GetState("Stop");
            fsm.GetState("Mid Cocoon Break");
            fsm.GetState("Lock End");
            fsm.GetState("Silk Scream");
            v1 = fsm.GetState("Silk Fall");
            fsm.GetState("Abyss Wave Start Init");
            k266_2 = fsm.GetState("Set Roar Pos");
            v2 = fsm.GetState("Wave Pause");
            v3 = fsm.GetState("Antic Wave");
            v4 = fsm.GetState("P3 Roar");
            laceAppearSpeed = 9;
            Act<Wait>(k266_2, 5).time = ((FsmFloat)(0f));
            Act<Wait>(v2, 3).time = ((FsmFloat)(0f));
            Act<Wait>(v3, 5).time = ((FsmFloat)((Act<Wait>(v3, 5).time.Value / ((float)(laceAppearSpeed)))));
            Act<Wait>(v4, 5).time = ((FsmFloat)(0.5f));
            SetTransitionToState(k266_1, v1, 0);
            customActionSpeedUpAnimation = new CustomLogicFsm(fsm, 0f, false);
            customActionSpeedUpAnimation.action = ((Action<Fsm>)System.Delegate.Combine(customActionSpeedUpAnimation.action, new Action<Fsm>((Fsm fsm) =>
        {
            SetAnimatorSpeed(Act<FindNamedChild>(init, 42).storeResult.Value.transform.GetChild(0).gameObject, ((float)(laceAppearSpeed)));
            customActionSpeedUpAnimation.Finish();
        })));
            init.Actions = InsertInArray<FsmStateAction>(init.Actions, customActionSpeedUpAnimation, (init.Actions.Length - 1));
            t266_3 = new FsmStateAction[1];
            t266_3[0] = v1.Actions[0];
            v1.Actions = t266_3;
            v2.Actions = RemoveFromArray<FsmStateAction>(v2.Actions, 2);
            v5 = new CustomLogicFsm(fsm, 0f, false);
            v5.action = ((Action<Fsm>)System.Delegate.Combine(v5.action, new Action<Fsm>((Fsm _) =>
        {
            string q268_0 = default(string);
            int q268_1 = default(int);
            PhaseHp[] q268_2 = default(PhaseHp[]);
            HealthManager q268_3 = default(HealthManager);
            q268_0 = "Lost Lace";
            q268_1 = EnemyHp.enemies[q268_0].hpFullDict[Mode];
            q268_2 = EnemyHp.enemies[q268_0].phases;
            q268_3 = fsm.GameObject.GetComponent<HealthManager>();
            q268_3.hp = q268_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q268_3, q268_1);
            q268_1 = (q268_1 - q268_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q268_1;
            q268_1 = (q268_1 - q268_2[1].hp);
            fsm.GetFsmInt("P3 HP").Value = q268_1;
            q268_1 = (q268_1 - q268_2[2].hp);
            fsm.GetFsmInt("P4 HP").Value = q268_1;
        })));
            init.Actions = InsertInArray<FsmStateAction>(init.Actions, v5, init.Actions.Length);
            return true;
        }

        // ---- LostLaceDeathControl
        static bool LostLaceDeathControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            Act<Wait>(fsm.GetState("Mid Death Splash"), 8).time = ((FsmFloat)(0.2f));
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm _) =>
        {
            string q270_0 = default(string);
            int q270_1 = default(int);
            PhaseHp[] q270_2 = default(PhaseHp[]);
            HealthManager q270_3 = default(HealthManager);
            q270_0 = "Lost Lace";
            q270_1 = EnemyHp.enemies[q270_0].hpFullDict[Mode];
            q270_2 = EnemyHp.enemies[q270_0].phases;
            q270_3 = fsm.GameObject.GetComponent<HealthManager>();
            q270_3.hp = q270_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q270_3, q270_1);
            q270_1 = (q270_1 - q270_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q270_1;
            q270_1 = (q270_1 - q270_2[1].hp);
            fsm.GetFsmInt("P3 HP").Value = q270_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, v1.Actions.Length);
            return true;
        }

        // ---- LostLaceDoorEntryControl
        static bool LostLaceDoorEntryControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k271_1 = default(FsmState);
            FsmState v1 = default(FsmState);
            k271_1 = fsm.GetState("Init");
            v0 = fsm.GetState("Fall In");
            v1 = fsm.GetState("Land");
            Act<Wait>(k271_1, 19).time = ((FsmFloat)(0f));
            v0.Actions = RemoveFromArray<FsmStateAction>(v0.Actions, 7);
            v1.Actions = RemoveFromArray<FsmStateAction>(v1.Actions, 1);
            v1.Actions = RemoveFromArray<FsmStateAction>(v1.Actions, 1);
            v1.Actions = RemoveFromArray<FsmStateAction>(v1.Actions, 2);
            return true;
        }

        // ---- LostLaceCorpseControl
        static bool LostLaceCorpseControl(Fsm fsm)
        {
            CustomLogicFsm customActionSendEvent = default(CustomLogicFsm);
            FsmState v1 = default(FsmState);
            FsmState k272_1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            k272_1 = fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            fsm.GetState("Air");
            fsm.GetState("Splash In");
            v2 = fsm.GetState("End");
            v3 = fsm.GetState("Stagger");
            Act<Wait>(k272_1, 1).time = ((FsmFloat)(0.01f));
            customActionSendEvent = new CustomLogicFsm(fsm, 0f, false);
            customActionSendEvent.action = ((Action<Fsm>)System.Delegate.Combine(customActionSendEvent.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
            customActionSendEvent.Finish();
        })));
            v2.Actions = InsertInArray<FsmStateAction>(v2.Actions, customActionSendEvent, 0);
            SetTransitionToState(v3, v1, 0);
            return true;
        }

        // ---- PalestagControl
        static bool PalestagControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState k274_1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            fsm.GameObject.transform.localScale = new Vector3(1f, 1f, 1f);
            v1 = fsm.GetState("Init");
            k274_1 = fsm.GetState("Roar");
            fsm.GetState("Rest").Transitions[0].FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            Act<Wait>(k274_1, 11).time = ((FsmFloat)(0.1f));
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm _) =>
        {
            string q275_0 = default(string);
            int q275_1 = default(int);
            PhaseHp[] q275_2 = default(PhaseHp[]);
            HealthManager q275_3 = default(HealthManager);
            q275_0 = "Palestag";
            q275_1 = EnemyHp.enemies[q275_0].hpFullDict[Mode];
            q275_2 = EnemyHp.enemies[q275_0].phases;
            q275_3 = fsm.GameObject.GetComponent<HealthManager>();
            q275_3.hp = q275_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q275_3, q275_1);
            q275_1 = q275_2[0].hp;
            fsm.GetFsmInt("P2 HP").Value = q275_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, v1.Actions.Length);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(k274_1.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- PalestagCorpseControl
        static bool PalestagCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            FsmState k277_1 = default(FsmState);
            v0 = fsm.GetState("Stagger");
            fsm.GetState("Steam");
            v1 = fsm.GetState("Blow");
            k277_1 = fsm.GetState("Disappear");
            v2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, 0);
            SetTransitionToState(v0, v1, 0);
            k277_1.Actions = RemoveFromArray<FsmStateAction>(k277_1.Actions, 6);
            k277_1.Actions = RemoveFromArray<FsmStateAction>(k277_1.Actions, 5);
            return true;
        }

        // ---- PlasmifiedZango
        static bool PlasmifiedZango(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k279_1 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            Vector3 v5 = default(Vector3);
            Type[] t279_2 = default(Type[]);
            GameObject t279_3 = default(GameObject);
            k279_1 = fsm.GetState("Init");
            v0 = fsm.GetState("Roar");
            v1 = fsm.GetState("Rest");
            v2 = fsm.GetState("Walk Slow");
            v3 = fsm.GetState("Record Journal Kill");
            Act<Wait>(v0, 5).time = ((FsmFloat)(0.1f));
            Act<SetScale>(v1, 1).x = ((FsmFloat)(-1f));
            Act<WalkLeftRight>(v2, 0).startLeft = ((FsmBool)(true));
            v4 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v4.action = ((Action<Fsm>)System.Delegate.Combine(v4.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            SetTransitionToState(k279_1, v1, 1);
            v3.Actions = InsertInArray<FsmStateAction>(v3.Actions, v4, 0);
            // Последнюю порцию плазмия можно откачать: игра убирает Занго без нуля здоровья, и бой не заканчивался.
            // Состояние Extract Kill теперь тоже считается победой.
            FsmState drained = fsm.GetState("Extract Kill");
            CustomLogicFsm drainedEnd = new CustomLogicFsm(fsm, 0f, false);
            drainedEnd.action = ((Action<Fsm>)System.Delegate.Combine(drainedEnd.action, new Action<Fsm>((Fsm _) => { BossDead(); })));
            drained.Actions = InsertInArray<FsmStateAction>(drained.Actions, drainedEnd, 0);
            v5 = fsm.GameObject.transform.position;
            fsm.GameObject.transform.position = new Vector3((v5.x + 1e+01f), v5.y, v5.z);
            t279_2 = new Type[1];
            t279_2[0] = typeof(BoxCollider2D);
            t279_3 = new GameObject("Collider1", t279_2);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(t279_3, fsm.GameObject.scene);
            t279_3.transform.position = new Vector3(40.5f, 8f, -0.1f);
            t279_3.GetComponent<BoxCollider2D>().size = new Vector2(1f, 1e+02f);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v0.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- PlasmifiedZangoPhaseControl
        static bool PlasmifiedZangoPhaseControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm _) =>
        {
            string q283_0 = default(string);
            int q283_1 = default(int);
            PhaseHp[] q283_2 = default(PhaseHp[]);
            HealthManager q283_3 = default(HealthManager);
            LifebloodState q283_4 = default(LifebloodState);
            q283_0 = "Plasmified Zango";
            q283_1 = EnemyHp.enemies[q283_0].hpFullDict[Mode];
            q283_2 = EnemyHp.enemies[q283_0].phases;
            q283_3 = fsm.GameObject.GetComponent<HealthManager>();
            q283_3.hp = q283_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q283_3, q283_1);
            q283_4 = fsm.GameObject.GetComponent<LifebloodState>();
            typeof(LifebloodState).GetField("maxHP", (System.Reflection.BindingFlags)(36)).SetValue(q283_4, q283_1);
            fsm.GetFsmInt("Init HP").Value = q283_1;
            q283_1 = (q283_1 - q283_2[0].hp);
            fsm.GetFsmInt("P2 HP").Value = q283_1;
            q283_1 = (q283_1 - q283_2[1].hp);
            fsm.GetFsmInt("P3 HP").Value = q283_1;
            q283_1 = (q283_1 - q283_2[2].hp);
            fsm.GetFsmInt("P4 HP").Value = q283_1;
            q283_1 = (q283_1 - q283_2[3].hp);
            fsm.GetFsmInt("P5 HP").Value = q283_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, v1.Actions.Length);
            return true;
        }

        // ---- ForumDropLampControl
        static bool ForumDropLampControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k284_1 = default(FsmState);
            k284_1 = fsm.GetState("Idle");
            v0 = fsm.GetState("Wait 1");
            k284_1.Actions[0].Enabled = false;
            k284_1.Actions[1].Enabled = false;
            SetTransitionToState(k284_1, v0, 0);
            return true;
        }

        // ---- ForumStartRange
        static bool ForumStartRange(Fsm fsm)
        {
            BattleScene bossScene = default(BattleScene);
            FsmState v1 = default(FsmState);
            FsmState k285_1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            CustomLogicFsm t285_2 = default(CustomLogicFsm);
            Transform v4 = default(Transform);
            Transform v5 = default(Transform);
            fsm.GetState("Pause");
            k285_1 = fsm.GetState("Tension?");
            v1 = fsm.GetState("Idle");
            v2 = fsm.GetState("State");
            v3 = fsm.GetState("Woken");
            k285_1.Actions[1].Enabled = false;
            k285_1.Actions[2].Enabled = false;
            k285_1.Actions[3].Enabled = false;
            t285_2 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            t285_2.action = ((Action<Fsm>)System.Delegate.Combine(t285_2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            bossScene = fsm.GameObject.transform.parent.GetComponent<BattleScene>();
            bossScene.setPDBoolOnEnd = "";
            bossScene.battleStartPause = 0f;
            bossScene.battleEndPause = 5f;
            fsm.FsmComponent.StartCoroutine(WaitForEndBattle(bossScene));
            v4 = bossScene.transform.Find("Shakra Fighter");
            v5 = bossScene.transform.Find("Garmond Fighter");
            if (!(v4 != null)) goto L_17160;
            v4.gameObject.SetActive(false);
            L_17160:;
            if (!(v5 != null)) goto L_17177;
            v5.gameObject.SetActive(false);
            L_17177:;
            SetTransitionToState(v2, v3, 1);
            v1.Transitions[0].FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            return true;
        }

        // ---- ForumHandmaidenControl
        static bool ForumHandmaidenControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k287_1 = default(FsmState);
            k287_1 = fsm.GetState("Burned?");
            v0 = fsm.GetState("Wake");
            SetTransitionToState(k287_1, v0, 1);
            return true;
        }

        // ---- TormentedTrobbioControl
        static bool TormentedTrobbioControl(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k288_1 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState k288_2 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState k288_3 = default(FsmState);
            FsmTransition[] t288_4 = default(FsmTransition[]);
            FsmTransition t288_5 = default(FsmTransition);
            CustomLogicFsm v5 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            k288_1 = fsm.GetState("Wait");
            v2 = fsm.GetState("State");
            v3 = fsm.GetState("Start Pause");
            k288_2 = fsm.GetState("Fog Start");
            fsm.GetState("Drum Fade");
            k288_3 = fsm.GetState("Trobbio Rise");
            v4 = fsm.GetState("Rise End");
            Act<ConvertBoolToFloat>(k288_3, 6).falseValue = ((FsmFloat)(0.3f));
            Act<ConvertBoolToFloat>(k288_3, 6).trueValue = ((FsmFloat)(0.3f));
            Act<ConvertBoolToFloat>(k288_2, 6).falseValue = ((FsmFloat)(0f));
            Act<ConvertBoolToFloat>(k288_2, 6).trueValue = ((FsmFloat)(0f));
            Act<FadeAudio>(k288_2, 1).time = ((FsmFloat)(0.2f));
            Act<ConvertBoolToFloat>(v4, 1).trueValue = ((FsmFloat)(0f));
            Act<ConvertBoolToFloat>(v4, 1).falseValue = ((FsmFloat)(0f));
            v3.Actions = RemoveFromArray<FsmStateAction>(v3.Actions, 0);
            v4.Actions = RemoveFromArray<FsmStateAction>(v4.Actions, 3);
            SetTransitionToState(v2, v3, 0);
            t288_4 = new FsmTransition[1];
            t288_5 = new FsmTransition();
            t288_5.FsmEvent = FsmEvent.GetFsmEvent(StartEvent);
            t288_5.ToFsmState = v2;
            t288_4[0] = t288_5;
            k288_1.Transitions = t288_4;
            v5 = new CustomLogicFsm(fsm, 0f, false);
            v5.action = ((Action<Fsm>)System.Delegate.Combine(v5.action, new Action<Fsm>((Fsm _) =>
        {
            string q289_0 = default(string);
            int q289_1 = default(int);
            PhaseHp[] q289_2 = default(PhaseHp[]);
            HealthManager q289_3 = default(HealthManager);
            q289_0 = "Tormented Trobbio";
            q289_1 = EnemyHp.enemies[q289_0].hpFullDict[Mode];
            q289_2 = EnemyHp.enemies[q289_0].phases;
            q289_3 = fsm.GameObject.GetComponent<HealthManager>();
            q289_3.hp = q289_1;
            typeof(HealthManager).GetField("initHp", (System.Reflection.BindingFlags)(36)).SetValue(q289_3, q289_1);
            q289_1 = (q289_1 - q289_2[0].hp);
            fsm.GetFsmInt("CrossFlash HP").Value = q289_1;
            q289_1 = (q289_1 - q289_2[1].hp);
            fsm.GetFsmInt("P2 HP").Value = q289_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v5, v1.Actions.Length);
            return true;
        }

        // ---- TormentedTrobbioCorpseControl
        static bool TormentedTrobbioCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState v3 = default(FsmState);
            FsmState v4 = default(FsmState);
            FsmState v5 = default(FsmState);
            float v6 = default(float);
            FsmState k290_1 = default(FsmState);
            CustomLogicFsm v7 = default(CustomLogicFsm);
            v0 = fsm.GetState("Stagger");
            v1 = fsm.GetState("Blow");
            fsm.GetState("Do Spin");
            v2 = fsm.GetState("Interactable");
            fsm.GetState("Death Pose 2");
            v3 = fsm.GetState("Death Stream");
            v4 = fsm.GetState("Leave Shake");
            v5 = fsm.GetState("Leave");
            k290_1 = fsm.GetState("Leave End");
            v6 = 3f;
            Act<Wait>(v3, 4).time = ((FsmFloat)((Act<Wait>(v3, 4).time.Value / v6)));
            Act<Wait>(v4, 1).time = ((FsmFloat)((Act<Wait>(v4, 1).time.Value / v6)));
            Act<AnimatePositionBy>(v5, 0).time = ((FsmFloat)((Act<AnimatePositionBy>(v5, 0).time.Value / v6)));
            Act<Wait>(k290_1, 5).time = ((FsmFloat)(0.1f));
            v7 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v7.action = ((Action<Fsm>)System.Delegate.Combine(v7.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            k290_1.Actions = InsertInArray<FsmStateAction>(k290_1.Actions, v7, 0);
            k290_1.Actions = RemoveFromArray<FsmStateAction>(k290_1.Actions, 7);
            k290_1.Actions = RemoveFromArray<FsmStateAction>(k290_1.Actions, 6);
            v2.Actions = RemoveFromArray<FsmStateAction>(v2.Actions, 3);
            SetTransitionToState(v0, v1, 0);
            k290_1.Transitions = new FsmTransition[0];
            return true;
        }

        // ---- MossMotherDoubleA
        static bool MossMotherDoubleA(Fsm fsm)
        {
            FsmState returnIn2 = default(FsmState);
            FsmState v1 = default(FsmState);
            FsmState v2 = default(FsmState);
            FsmState k292_1 = default(FsmState);
            FsmState k292_2 = default(FsmState);
            FsmState v3 = default(FsmState);
            CustomLogicFsm v4 = default(CustomLogicFsm);
            CustomLogicFsm v5 = default(CustomLogicFsm);
            CustomLogicFsm v6 = default(CustomLogicFsm);
            CustomLogicFsm v7 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            fsm.GetState("Dormant");
            fsm.GetState("Return Ready");
            v2 = fsm.GetState("Return Ready 2");
            k292_1 = fsm.GetState("Return Pause 2");
            k292_2 = fsm.GetState("Return Antic 2");
            returnIn2 = fsm.GetState("Return In 2");
            fsm.GetState("Return Antic");
            v3 = fsm.GetState("Roar");
            fsm.GetState("Return In");
            fsm.GetState("Return Pause");
            Act<Wait>(v3, 6).time = ((FsmFloat)(0.01f));
            Act<Wait>(k292_2, 0).time = ((FsmFloat)(0f));
            Act<Wait>(k292_1, 0).time = ((FsmFloat)(0f));
            v4 = new CustomLogicFsm(fsm, 0f, false);
            v4.action = new Action<Fsm>((Fsm fsm) =>
        {
            fsm.GameObject.transform.Find("Cocoon").gameObject.SetActive(false);
        });
            v5 = new CustomLogicFsm(fsm, 0f, false);
            v5.action = new Action<Fsm>((Fsm fsm) =>
        {
            Vector2 q294_0 = default(Vector2);
            Vector3 q294_1 = default(Vector3);
            Vector3 q294_2 = default(Vector3);
            q294_0 = Act<SetPosition2D>(returnIn2, 3).Vector.Value;
            q294_1 = fsm.GameObject.transform.position;
            fsm.GameObject.transform.position = new Vector3(21.87f, q294_0.y, q294_1.z);
            q294_2 = fsm.GameObject.transform.localScale;
            fsm.GameObject.transform.localScale = new Vector3(-1f, q294_2.y, q294_2.z);
        });
            v6 = new CustomLogicFsm(fsm, 0f, false);
            v6.action = ((Action<Fsm>)System.Delegate.Combine(v6.action, new Action<Fsm>((Fsm fsm) =>
        {
            BattleScene battleSceneComponent = default(BattleScene);
            Vector3 q295_1 = default(Vector3);
            GameObject q295_2 = default(GameObject);
            GameObject t295_1 = default(GameObject);
            CustomTrigger t295_3 = default(CustomTrigger);
            q295_1 = fsm.GameObject.transform.position;
            q295_2 = fsm.GameObject.transform.parent.parent.gameObject;
            battleSceneComponent = q295_2.GetComponent<BattleScene>();
            battleSceneComponent.battleStartPause = 0f;
            t295_1 = CreateTrigger("Weave_03");
            var d295_2 = t295_1.transform.position;
            t295_1.transform.position = new Vector3(q295_1.x, 2e+01f, q295_1.z);
            t295_3 = t295_1.AddComponent<CustomTrigger>();
            t295_3.fsm = fsm;
            t295_3.action = ((Action<Fsm,FsmStateAction>)System.Delegate.Combine(t295_3.action, new Action<Fsm,FsmStateAction>((Fsm fsm, FsmStateAction fsmAction) =>
        {
            battleSceneComponent.StartBattle();
        })));
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v4, (v1.Actions.Length - 1));
            v2.Actions = InsertInArray<FsmStateAction>(v2.Actions, v6, v2.Actions.Length);
            returnIn2.Actions = InsertInArray<FsmStateAction>(returnIn2.Actions, v5, 4);
            v7 = new CustomLogicFsm(fsm, 0f, false);
            v7.action = ((Action<Fsm>)System.Delegate.Combine(v7.action, new Action<Fsm>((Fsm _) =>
        {
            string q297_0 = default(string);
            int q297_1 = default(int);
            PhaseHp[] q297_2 = default(PhaseHp[]);
            q297_0 = "Moss Mother Double 1";
            q297_1 = EnemyHp.enemies[q297_0].hpFullDict[Mode];
            q297_2 = EnemyHp.enemies[q297_0].phases;
            fsm.GameObject.GetComponent<HealthManager>().hp = EnemyHp.enemies[q297_0].hpFullDict[Mode];
            fsm.GetFsmInt("HP").Value = q297_1;
            q297_1 = (q297_1 - q297_2[0].hp);
            fsm.GetFsmInt("HP P2").Value = q297_1;
            q297_1 = (q297_1 - q297_2[1].hp);
            fsm.GetFsmInt("HP Call Buddy").Value = q297_1;
            q297_1 = (q297_1 - q297_2[2].hp);
            fsm.GetFsmInt("HP Half").Value = q297_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v7, v1.Actions.Length);
            SetTransitionToState(v1, v2, 0);
            ((StartRoarEmitter)System.Linq.Enumerable.FirstOrDefault<FsmStateAction>(v3.Actions, new Func<FsmStateAction,bool>((FsmStateAction i) =>
        {
            return (typeof(StartRoarEmitter) == i.GetType());
        }))).roarBurst = ((FsmBool)(true));
            return true;
        }

        // ---- MossMotherDoubleB
        static bool MossMotherDoubleB(Fsm fsm)
        {
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            CustomLogicFsm v3 = default(CustomLogicFsm);
            v1 = fsm.GetState("Init");
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            System.Collections.IEnumerator q300_0 = default(System.Collections.IEnumerator);
            Transform q300_1 = default(Transform);
            System.IDisposable q300_2 = default(System.IDisposable);
            q300_0 = fsm.GameObject.transform.GetEnumerator();
            try {
            goto L_2302a;
            L_22fff:;
            q300_1 = ((Transform)q300_0.Current);
            if (!(q300_1.name == "Mossbone Mother Ambient Corpse(Clone)")) goto L_2302a;
            q300_1.name = "Mossbone Mother B Ambient Corpse(Clone)";
            goto L_23045;
            L_2302a:;
            if (q300_0.MoveNext()) goto L_22fff;
            goto L_23045;
            } finally {
            q300_2 = (q300_0 as System.IDisposable);
            if (!((object)(q300_2) != null)) goto L_23044;
            q300_2.Dispose();
            L_23044:;
            }
            L_23045:;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v2, (v1.Actions.Length - 1));
            v3 = new CustomLogicFsm(fsm, 0f, false);
            v3.action = ((Action<Fsm>)System.Delegate.Combine(v3.action, new Action<Fsm>((Fsm _) =>
        {
            string q301_0 = default(string);
            int q301_1 = default(int);
            PhaseHp[] q301_2 = default(PhaseHp[]);
            q301_0 = "Moss Mother Double 2";
            q301_1 = EnemyHp.enemies[q301_0].hpFullDict[Mode];
            q301_2 = EnemyHp.enemies[q301_0].phases;
            fsm.GameObject.GetComponent<HealthManager>().hp = EnemyHp.enemies[q301_0].hpFullDict[Mode];
            fsm.GetFsmInt("HP").Value = q301_1;
            q301_1 = (q301_1 - q301_2[0].hp);
            fsm.GetFsmInt("HP P2").Value = q301_1;
            q301_1 = (q301_1 - q301_2[1].hp);
            fsm.GetFsmInt("HP Call Buddy").Value = q301_1;
            q301_1 = (q301_1 - q301_2[2].hp);
            fsm.GetFsmInt("HP Half").Value = q301_1;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v3, v1.Actions.Length);
            return true;
        }

        // ---- MossMotherMossVineCluster
        static bool MossMotherMossVineCluster(Fsm fsm)
        {
            fsm.GameObject.SetActive(false);
            return true;
        }

        // ---- MossMotherDoubleCorpseControl
        static bool MossMotherDoubleCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState v1 = default(FsmState);
            int v2 = default(int);
            Transform k303_1 = default(Transform);
            System.Collections.IEnumerator v4 = default(System.Collections.IEnumerator);
            System.IDisposable v5 = default(System.IDisposable);
            CustomLogicFsm v3 = default(CustomLogicFsm);
            fsm.GetState("Steam");
            v0 = fsm.GetState("Blow");
            fsm.GetState("Blow 2");
            fsm.GetState("Wait Frame");
            v1 = fsm.GetState("Stagger");
            k303_1 = GameObject.Find("Bosses").transform;
            v2 = 0;
            v4 = k303_1.GetEnumerator();
            try {
            goto L_d19a;
            L_d17e:;
            if (!((Transform)v4.Current).gameObject.activeSelf) goto L_d19a;
            // тело появляется раньше, чем игра убирает саму мать, поэтому считаем только живых: после общего удара
            // в комнате ещё обе, сигнала о победе не было, и бой кончался по запасному сроку в 15 с
            if (!((Transform)v4.Current).TryGetComponent<HealthManager>(out var mother) || mother.hp <= 0) goto L_d19a;
            v2 = (v2 + 1);
            L_d19a:;
            if (v4.MoveNext()) goto L_d17e;
            goto L_d1ba;
            } finally {
            v5 = (v4 as System.IDisposable);
            if (!((object)(v5) != null)) goto L_d1b9;
            v5.Dispose();
            L_d1b9:;
            }
            L_d1ba:;
            if (v2 == 0) goto L_d1c0;
            return false;
            L_d1c0:;
            v3 = new CustomLogicFsm(fsm, waitForBossDeathAnim, true);
            v3.action = ((Action<Fsm>)System.Delegate.Combine(v3.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            v0.Actions = InsertInArray<FsmStateAction>(v0.Actions, v3, 0);
            SetTransitionToState(v1, v0, 0);
            return true;
        }

        // ---- MossMotherCorpseControl
        static bool MossMotherCorpseControl(Fsm fsm)
        {
            FsmState v0 = default(FsmState);
            FsmState k305_1 = default(FsmState);
            FsmState v1 = default(FsmState);
            CustomLogicFsm v2 = default(CustomLogicFsm);
            Wait t305_2 = default(Wait);
            Wait v3 = default(Wait);
            FsmState v4 = default(FsmState);
            FsmStateAction[] t305_3 = default(FsmStateAction[]);
            FsmState v5 = default(FsmState);
            FsmStateAction[] t305_4 = default(FsmStateAction[]);
            FsmTransition[] t305_5 = default(FsmTransition[]);
            FsmTransition t305_6 = default(FsmTransition);
            k305_1 = fsm.GetState("Steam");
            v0 = fsm.GetState("Blow");
            fsm.GetState("Wait Frame");
            v1 = fsm.GetState("Stagger");
            Act<Wait>(k305_1, 1).time = ((FsmFloat)(0.01f));
            v2 = new CustomLogicFsm(fsm, 0f, false);
            v2.action = ((Action<Fsm>)System.Delegate.Combine(v2.action, new Action<Fsm>((Fsm fsm) =>
        {
            BossDead();
        })));
            t305_2 = new Wait();
            t305_2.time = ((FsmFloat)(waitForBossDeathAnim));
            t305_2.finishEvent = FsmEvent.GetFsmEvent("FINISHED");
            v3 = t305_2;
            v4 = new FsmState(fsm);
            t305_3 = new FsmStateAction[1];
            t305_3[0] = v2;
            v4.Actions = t305_3;
            v5 = new FsmState(fsm);
            t305_4 = new FsmStateAction[1];
            t305_4[0] = v3;
            v5.Actions = t305_4;
            t305_5 = new FsmTransition[1];
            t305_6 = new FsmTransition();
            t305_6.FsmEvent = FsmEvent.GetFsmEvent("FINISHED");
            t305_6.ToFsmState = v4;
            t305_5[0] = t305_6;
            v5.Transitions = t305_5;
            v0.Actions[9].Enabled = false;
            SetTransitionToState(v0, v5, 0);
            SetTransitionToState(v1, v0, 0);
            return true;
        }

        // ---- AddSilkBossAttackPrepareWatchdog
        static void AddSilkBossAttackPrepareWatchdog(Fsm fsm)
        {
            PlayMakerFSM attackControl = default(PlayMakerFSM);
            float orphanTime = default(float);
            FsmState v1 = default(FsmState);
            bool v2 = default(bool);
            FsmTransition[] v4 = default(FsmTransition[]);
            int v5 = default(int);
            CustomLogicFsm v3 = default(CustomLogicFsm);
            Exception v6 = default(Exception);
            string s118b1_0 = default(string);
            Exception s118b1_1 = default(Exception);
            string s118b6_0 = default(string);
            string s118b6_1 = default(string);
            try {
            v1 = fsm.GetState("Attack Prepare");
            if (((object)(v1) != null)) goto L_11802;
            goto L_118c2;
            L_11802:;
            v2 = false;
            v4 = v1.Transitions;
            v5 = 0;
            goto L_1182f;
            L_11811:;
            if (!(v4[v5].EventName == "MOVE START")) goto L_11829;
            v2 = true;
            L_11829:;
            v5 = (v5 + 1);
            L_1182f:;
            if (v5 < v4.Length) goto L_11811;
            if (v2) goto L_1183f;
            goto L_118c2;
            L_1183f:;
            attackControl = null;
            orphanTime = 0f;
            v3 = new CustomLogicFsm(fsm, 0f, false);
            v3.updateAction = ((Action)System.Delegate.Combine(v3.updateAction, new Action(() =>
        {
            PlayMakerFSM[] q308_0 = default(PlayMakerFSM[]);
            int q308_1 = default(int);
            PlayMakerFSM q308_2 = default(PlayMakerFSM);
            if (!(attackControl == null)) goto L_27893;
            if (!(fsm.GameObject == null)) goto L_27846;
            return;
            L_27846:;
            q308_0 = fsm.GameObject.GetComponents<PlayMakerFSM>();
            q308_1 = 0;
            goto L_2787e;
            L_2785b:;
            q308_2 = q308_0[q308_1];
            if (!(q308_2.FsmName == "Attack Control")) goto L_2787a;
            attackControl = q308_2;
            goto L_27884;
            L_2787a:;
            q308_1 = (q308_1 + 1);
            L_2787e:;
            if (q308_1 < q308_0.Length) goto L_2785b;
            L_27884:;
            if (!(attackControl == null)) goto L_27893;
            return;
            L_27893:;
            if (!(silkBossStatesWithoutPrepare.Contains(attackControl.ActiveStateName))) goto L_278e5;
            orphanTime = (orphanTime + Time.deltaTime);
            if (orphanTime < 0.25f) goto L_278f0;
            orphanTime = 0f;
            fsm.Event("MOVE START");
            return;
            L_278e5:;
            orphanTime = 0f;
            L_278f0:;
        })));
            v1.Actions = InsertInArray<FsmStateAction>(v1.Actions, v3, v1.Actions.Length);
            goto L_118c2;
            } catch (Exception ex307_1) {
            v6 = ex307_1;
            s118b1_0 = "[GodsOfPharloom] Silk Boss Attack Prepare watchdog: ";
            s118b1_1 = v6;
            if (((object)(v6) != null)) goto L_118b1;
            s118b6_0 = s118b1_0;
            s118b6_1 = null;
            goto L_118b6;
            L_118b1:;
            s118b6_0 = s118b1_0;
            s118b6_1 = s118b1_1.ToString();
            L_118b6:;
            Debug.LogError(string.Concat(s118b6_0, s118b6_1));
            goto L_118c2;
            }
            L_118c2:;
        }

    }
}
