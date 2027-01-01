// ============================================================================
//  EncoreLink.cs: дверь для других модов (первый гость: Encore).
//  Чужой мод даёт список боёв, Symphony проигрывает их как пантеон.
//  Прохождения и отметки за такой забег не выдаются.
//  Encore находит этот класс по имени SymphonyLoader.Plugin+Runs, поэтому имена
//  и параметры открытых методов не менять, только добавлять новые (и поднять Version).
//  Что менять: правила запуска в Start, рестарт в RestartRun.
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        int[] runDiffs;        // сложность каждого боя чужого забега; null: идёт обычный пантеон
        bool runFromHall;      // забег начат в Зале, туда и вернёмся

        bool RunByOther { get { return runDiffs != null; } }

        /// Сложность нынешнего боя: у чужого забега своя на каждый бой, у пантеона всегда обычная.
        int RunDifficulty()
        {
            return runDiffs != null && seqIndex >= 0 && seqIndex < runDiffs.Length ? runDiffs[seqIndex] : 0;
        }

        bool againNow;         // после смерти бой начинается заново: до загрузки комнаты время держим обычным (FastEntry.cs)
        bool noMark;           // другой мод поменял босса: за этот бой у статуи отметку не ставить (Difficulty.cs)

        /// Спрашивает другой мод: начать заново прямо сейчас, не возвращаясь в зал?
        static bool AskAgain(bool won)
        {
            if (Runs.Again == null) return false;
            try { return Runs.Again(won); }
            catch (Exception ex) { self.Logger.LogError("Again: the other mod failed: " + ex); return false; }
        }

        /// Другой мод держит стоп-кадр после удара: не гасим экран, пока он не отпустит.
        static IEnumerator WaitHold()
        {
            float waited = 0f;
            while (waited < 40f)
            {
                bool hold = false;
                try { hold = Runs.Hold != null && Runs.Hold(); } catch (Exception) { }
                if (!hold) yield break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        /// Забег начинается заново: из боя или из комнаты отдыха, без захода в Атриум.
        /// Вне забега так же начинается заново бой от статуи.
        IEnumerator RestartRun()
        {
            Fight last = currentFight;
            bool statue = seq == null;
            bool resting = last == null;
            if (!resting) { leaving = true; SafeAfterWin(true); }
            if (fade < 0.99f) yield return FadeTo(1f, 0.2f);

            GameManager gm = GameManager.SilentInstance;
            float waited = 0f;
            while (gm != null && gm.IsInSceneTransition && waited < 5f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (gm == null || PlayerData.instance == null || (statue ? last == null || currentFight != last : seq == null)) { leaving = false; yield break; }

            if (resting) RestoreRespawn();
            else dropWritesAlso = last.Scene;
            FocusForget();
            ClearFight();
            RestoreSnapshot("the run starts over");
            AfterFightCleanup();
            if (HeroController.instance != null) HeroController.instance.MaxHealth();

            restPending = false;
            hitLogs = 0;
            zeroSilkNext = true;
            if (!statue)
            {
                seqIndex = 0;
                seqHits = 0;
                seqStart = Time.unscaledTime;
                seqResult = "";
                seqBinds = BindMask();
                fightDifficulty = RunDifficulty();
            }
            Fight first = statue ? last : seq[0];
            string what = statue ? "Fight at the statue" : RunByOther ? "Run of another mod" : "Pantheon " + seqNumber;
            Logger.LogInfo(what + ": starts over with " + first.Name);
            int menu = menuTicket;
            yield return StartCoroutine(StartFight(first));
            if (currentFight == first || menu != menuTicket) yield break;

            Logger.LogWarning(what + ": " + first.Name + " did not start, going back");
            currentFight = first;
            yield return StartCoroutine(ReturnToHall(0f));
        }

        /// У трёх боёв здоровье записано прямо в правке боя, а не в таблице Gop.EnemyHp.
        /// Если чужой мод поменял их строку в таблице, ставим здоровье и пороги фаз по ней.
        static void RunHealth(string fight, PlayMakerFSM f)
        {
            string key = fight + "|" + f.gameObject.name + "|" + f.FsmName;
            FsmState init = f.Fsm.GetState("Init");
            if (init == null) return;
            if (key == "Moss Mother|Mossbone Mother|Control")
                InsertAt(init, init.Actions.Length, HealthFromTable(f, "Moss Mother", "HP P2", "HP Call Buddy", "HP Half"));
            else if (key == "The Unravelled|Conductor Boss|Control")
                InsertAt(init, init.Actions.Length - 1, HealthFromTable(f, "The Unravelled", "P2 HP", "P3 HP"));
            else if (key == "Fourth Chorus|SG_head|Phase Control")
                InsertAt(init, 1, HealthFromTable(f, "Fourth Chorus"));
        }

        static FsmCall HealthFromTable(PlayMakerFSM f, string key, params string[] marks)
        {
            return new FsmCall
            {
                Run = delegate
                {
                    Gop.EnemyHp row;
                    if (!Runs.changed.Contains(key) || !Gop.EnemyHp.enemies.TryGetValue(key, out row)) return;
                    int hp = row.hpFullDict[Gop.Mode];
                    HealthManager hm = f.gameObject.GetComponent<HealthManager>();
                    if (hm != null)
                    {
                        hm.hp = hp;
                        FieldInfo init = HarmonyLib.AccessTools.Field(typeof(HealthManager), "initHp");
                        if (init != null) init.SetValue(hm, hp);
                    }
                    FsmInt whole = f.Fsm.GetFsmInt("HP");
                    if (whole != null) whole.Value = hp;
                    for (int i = 0; i + 1 < row.phases.Length; i++)
                    {
                        hp -= row.phases[i].hp;
                        if (key == "Fourth Chorus")
                            Cast<CompareHP>(St(f, "HP Check " + (i + 1)), 0).integer2 = hp;
                        else if (i < marks.Length)
                        {
                            FsmInt mark = f.Fsm.GetFsmInt(marks[i]);
                            if (mark != null) mark.Value = hp;
                        }
                    }
                    self.Logger.LogInfo("Fight: health of " + key + " set by another mod: " + row.hpFullDict[Gop.Mode]);
                }
            };
        }

        /// То, что видят другие моды.
        public static class Runs
        {
            public const int Version = 1;

            /// Бой выигран, дальше ещё есть бои.
            public static event Action FightWon;
            /// Весь забег пройден (приходит до возврата в зал).
            public static event Action Cleared;
            /// Хорнет погибла в забеге.
            public static event Action HeroDied;

            /// Вопрос другому моду на чёрном экране: после смерти в любом бою (false) и после победы у статуи (true).
            /// Вернул true: забег или бой начинается заново сразу, без зала.
            public static Func<bool, bool> Again;
            /// Пока возвращает true, экран после смертельного удара не гаснет (стоп-кадр другого мода).
            public static Func<bool> Hold;

            internal static readonly HashSet<string> changed = new HashSet<string>();

            // ---- какие бои есть ------------------------------------------------

            /// Имена всех боёв, комнаты которых есть в этой версии игры.
            public static string[] Fights()
            {
                var list = new List<string>();
                foreach (Fight f in Plugin.Fights)
                    if (!SceneMissing(f.Scene) && !list.Contains(f.Name)) list.Add(f.Name);
                return list.ToArray();
            }

            public static string SceneOf(string fight)
            {
                Fight f = FightByName(fight);
                return f == null ? null : f.Scene;
            }

            /// Имя боя на языке игры.
            public static string TitleOf(string fight)
            {
                Fight f = FightByName(fight);
                return f == null ? fight : Plugin.TitleOf(f);
            }

            // ---- состояние -----------------------------------------------------

            /// Хорнет в Атриуме, Зале или комнате отдыха мода.
            public static bool InRoom { get { return self != null && self.inRoom; } }
            /// Идёт любой бой или пантеон мода.
            public static bool Busy { get { return self != null && (self.currentFight != null || self.seq != null || self.returning); } }
            /// Идёт забег, запущенный через Start.
            public static bool Running { get { return self != null && self.seq != null && self.RunByOther; } }
            /// Номер боя в забеге, с нуля.
            public static int Index { get { return self == null ? -1 : self.seqIndex; } }
            /// Хорнет в комнате отдыха между боями Index и Index + 1.
            public static bool Resting { get { return Running && self.currentFight == null && self.inRoom && self.curScene == "SymphonyRest"; } }
            public static int Hits { get { return seqHits; } }

            /// Можно ли сейчас увести Хорнет из боя или комнаты отдыха.
            public static bool CanMove
            {
                get
                {
                    if (!Running || self.busy || self.returning || leaving) return false;
                    if (self.currentFight == null && !Resting) return false;
                    GameManager gm = GameManager.SilentInstance;
                    return gm != null && !gm.IsInSceneTransition;
                }
            }

            // ---- бой от статуи -------------------------------------------------

            /// Имя боя, начатого у статуи Зала; null: такого боя сейчас нет.
            public static string StatueFight { get { return self != null && self.seq == null && self.currentFight != null ? self.currentFight.Name : null; } }
            /// Его сложность: 0 Attuned, 1 Ascended, 2 Radiant.
            public static int StatueDifficulty { get { return fightDifficulty; } }
            /// За нынешний бой отметку у статуи не ставить. Действует до конца боя.
            public static void NoMark() { if (StatueFight != null) self.noMark = true; }

            /// Начать бой от статуи заново. false: сейчас нельзя, попробовать позже.
            public static bool RestartStatue()
            {
                if (StatueFight == null || self.busy || self.returning || leaving || !heroArrived) return false;
                GameManager gm = GameManager.SilentInstance;
                if (gm == null || gm.IsInSceneTransition) return false;
                self.StartCoroutine(self.Run(self.RestartRun()));
                return true;
            }

            // ---- запуск --------------------------------------------------------

            /// Можно ли начать забег. Пусто: можно; "room": не в Атриуме и не в Зале; "busy": что-то уже идёт.
            public static string WhyNot()
            {
                if (self == null || !self.inRoom || (self.curScene != "SymphonyAtrium" && self.curScene != "SymphonyHall")) return "room";
                GameManager gm = GameManager.SilentInstance;
                if (Busy || self.busy || gm == null || gm.IsInSceneTransition) return "busy";
                return "";
            }

            /// Начать забег. difficulties: 0 Attuned, 1 Ascended, 2 Radiant; restAfter: после этого боя комната отдыха.
            public static bool Start(string[] fights, int[] difficulties, bool[] restAfter)
            {
                if (WhyNot().Length > 0 || fights == null || fights.Length == 0) return false;
                if (difficulties == null || difficulties.Length != fights.Length) return false;
                if (restAfter == null || restAfter.Length != fights.Length) return false;
                var list = new List<Fight>();
                foreach (string name in fights)
                {
                    Fight f = FightByName(name);
                    if (f == null || SceneMissing(f.Scene)) return false;
                    list.Add(f);
                }

                Plugin p = self;
                p.seqHeal.Clear();
                for (int i = 0; i + 1 < restAfter.Length; i++)
                    if (restAfter[i]) p.seqHeal.Add(i);
                p.runDiffs = new int[difficulties.Length];
                for (int i = 0; i < difficulties.Length; i++) p.runDiffs[i] = Mathf.Clamp(difficulties[i], 0, 2);
                p.runFromHall = p.curScene == "SymphonyHall";
                p.seq = list;
                p.seqNumber = 0;
                p.seqIndex = 0;
                seqHits = 0;
                p.seqStart = Time.unscaledTime;
                p.seqResult = "";
                fightDifficulty = p.RunDifficulty();
                hitLogs = 0;
                p.Logger.LogInfo("Run of another mod: started, " + list.Count + " fights; binds: " + BindList());
                p.FocusForget();
                p.zeroSilkNext = true;
                p.StartCoroutine(p.Run(p.FirstFight()));
                return true;
            }

            /// Начать тот же забег с первого боя. false: сейчас нельзя, попробовать позже.
            public static bool Restart()
            {
                if (!CanMove) return false;
                seqHits = 0;          // сразу: тот, кто просил, уже считает новую попытку
                self.seqIndex = 0;
                self.StartCoroutine(self.Run(self.RestartRun()));
                return true;
            }

            /// Закончить забег и вернуться в зал. false: сейчас нельзя, попробовать позже.
            public static bool Stop()
            {
                if (!CanMove) return false;
                if (self.currentFight != null) self.QuitFight();
                else self.StartCoroutine(self.Run(self.QuitRest()));
                return true;
            }

            // ---- здоровье ------------------------------------------------------

            /// Здоровье по фазам из таблицы боёв (ключи как в Gods of Pharloom); null: такой строки нет.
            public static int[] PhaseHealth(string key)
            {
                Gop.EnemyHp row;
                if (key == null || !Gop.EnemyHp.enemies.TryGetValue(key, out row)) return null;
                var hp = new int[row.phases.Length];
                for (int i = 0; i < hp.Length; i++) hp[i] = row.phases[i].hp;
                return hp;
            }

            public static int FullHealth(string key)
            {
                Gop.EnemyHp row;
                return key != null && Gop.EnemyHp.enemies.TryGetValue(key, out row) ? row.hpFullDict[Gop.Mode] : 0;
            }

            /// Поменять строку таблицы. Прежние числа должен вернуть тот, кто менял (ours = false).
            public static bool SetHealth(string key, int[] phases, int full, bool ours)
            {
                Gop.EnemyHp row;
                if (key == null || phases == null || !Gop.EnemyHp.enemies.TryGetValue(key, out row) || row.phases.Length != phases.Length) return false;
                for (int i = 0; i < phases.Length; i++) row.phases[i].hp = phases[i];
                row.hpFullDict[Gop.Mode] = full;
                if (ours) changed.Add(key); else changed.Remove(key);
                return true;
            }

            // ---- привязки и снаряжение -----------------------------------------

            /// Привязки: 0 игла, 1 шёлк, 2 инструменты, 3 маски.
            public static bool Bind(int i) { return BindOn(i); }

            public static void SetBinds(bool[] on)
            {
                if (on == null || Busy) return;
                for (int i = 0; i < on.Length && i < 4; i++) SetBind(i, on[i]);
                AfterBinds("changed by another mod");
            }

            /// Меняет снаряжение так, чтобы мод не вернул прежнее после боя.
            public static object GearBefore()
            {
                PlayerData pd = PlayerData.instance;
                if (!session || pd == null) return null;
                var was = new Dictionary<FieldInfo, object>();
                foreach (FieldInfo f in snapshot.Keys) was[f] = f.GetValue(pd);
                return was;
            }

            public static void GearAfter(object before)
            {
                PlayerData pd = PlayerData.instance;
                if (pd == null) return;
                TrimNow(pd);
                var was = before as Dictionary<FieldInfo, object>;
                if (was != null && session)
                    foreach (KeyValuePair<FieldInfo, object> kv in was)
                    {
                        object now = kv.Key.GetValue(pd);
                        if (!object.Equals(now, kv.Value)) snapshot[kv.Key] = now;
                    }
                if (self != null) self.SyncHud("gear changed by another mod");
            }

            // ---- вызывает сама Symphony ----------------------------------------

            internal static void TellFightWon() { Tell(FightWon); }
            internal static void TellCleared() { Tell(Cleared); }
            internal static void TellHeroDied() { Tell(HeroDied); }

            static void Tell(Action who)
            {
                if (who == null || !Running) return;
                try { who(); }
                catch (Exception ex) { self.Logger.LogError("Run of another mod: its handler failed: " + ex); }
            }
        }

        /// Первый бой забега. Не начался: забег закрываем, Хорнет остаётся в зале.
        IEnumerator FirstFight()
        {
            Fight first = seq[0];
            yield return StartCoroutine(StartFight(first));
            if (currentFight != first) SequenceOver();
        }
    }
}
