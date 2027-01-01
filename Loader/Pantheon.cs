// Symphony of Pharloom: пантеон, то есть несколько боёв подряд без возврата в Зал.
//
// Состав пантеона задаётся списком в настройке [Pantheons] Pantheon1.
//
// Правила:
//   - здоровье, синее здоровье, шёлк и заряды инструментов переходят из боя в бой как есть;
//   - там, где в списке стоит «+», комната отдыха: заряды инструментов там полные (нет комнаты: полными сразу станут и здоровье с шёлком);
//   - урон как на Attuned; привязки и снаряжение действуют как всегда;
//   - поражение или выход клавишей заканчивают забег, герой возвращается в Атриум;
//   - после последнего босса пантеон считается пройденным (отметка для слота сейва в файле мода), герой в Атриуме.
//
// Как устроен переход между боями: после победы экран гаснет, сейв возвращается к виду на входе в мод (как после
// обычного боя у статуи), потом на место ставятся здоровье, шёлк и заряды, с которыми герой вышел из боя, и сразу
// загружается комната следующего босса. В Зал между боями мод не заходит.
using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        // Названия пантеонов: «симфонии» по теме пантеона, пятая совпадает с названием мода
        static readonly string[] PantheonRu = { "Симфония веры", "Симфония трясины", "Симфония греха", "Симфония скорби", "Симфония Фарлума" };
        static readonly string[] PantheonEn = { "Symphony of Faith", "Symphony of Mire", "Symphony of Sin", "Symphony of Sorrow", "Symphony of Pharloom" };
        internal static string PantheonTitle(int number)
        {
            if (number < 1 || number > PantheonRu.Length) return Loadout.L.T("Пантеон ", "Pantheon ") + number;
            return Loadout.L.T(PantheonRu[number - 1], PantheonEn[number - 1]);
        }

        // Состав пантеонов по умолчанию. «+» — место лечения.
        // Двух боёв из списка в моде пока нет: первого боя с Captain Blueblood (в бухте, комната Bay_01_boss, нужна запись)
        // и Summoned Saviour (босс режима Steel Soul в Bonegrave). Их названия стоят в списке; пока таких боёв нет, они
        // пропускаются, а в окошке у двери помечены «пока нет в моде». Когда бой появится в таблице под этим названием,
        // он встанет на своё место сам.
        const string DefaultPantheon1 =
            "Moss Mother; Skull Tyrant; Bell Beast; Savage Beastfly (Chapel); Lace (Deep Docks); Fourth Chorus; +; "
            + "Captain Blueblood (Bay); Moorwing; Great Conchflies; Sister Splinter; Widow; The Last Judge";
        const string DefaultPantheon2 =
            "Cogwork Dancers; Disgraced Chef Lugoli; Voltvyrm; Broodmother; Phantom; Trobbio; +; "
            + "Plasmalax; Watcher at the Edge; Nyleth; Garmond & Zaza; Raging Conchfly; Groal the Great";
        const string DefaultPantheon3 =
            "Lace (Cradle); Summoned Saviour; Plasmified Zango; Crust King Khann; Second Sentinel; +; "
            + "Abersham the Insatiable; Forebrothers Signis & Gron; Crawfather; Dreadclaw; The Unravelled; First Sinner";
        const string DefaultPantheon4 =
            "Bell Eater; Father of the Flame; Clover Dancers; Gurr the Outcast; Tormented Trobbio; +; "
            + "Shrine Guardian Seth; Savage Beastfly (Far Fields); Shakra; Pinstress; Skarrsinger Karmelita; Captain Blueblood";

        // Пантеон 5: та же таблица, столбец S5 (с DLC). «Скамейка» = «+», «Скамейка | Начало S2/S3/S4» тоже.
        // Всего семь скамеек. Чёрная строка «/////» после Fourth Chorus не скамейка.
        const string DefaultPantheon5 =
            "Moss Mother x2; Skull Tyrant; Bell Beast; Savage Beastfly (Chapel); Lace (Deep Docks); Fourth Chorus; "
            + "Captain Blueblood (Bay); Moorwing; Great Conchflies; Sister Splinter; Widow; The Last Judge; +; "
            + "Clover Dancers; Disgraced Chef Lugoli; Voltvyrm; Broodmother; Phantom; Trobbio; +; "
            + "Plasmalax; Watcher at the Edge; Nyleth; Lost Garmond; Raging Conchfly; Groal the Great; +; "
            + "Lace (Cradle); Summoned Saviour; Plasmified Zango; Crust King Khann; Second Sentinel; +; "
            + "Abersham the Insatiable; Forebrothers Signis & Gron; Crawfather; Dreadclaw; The Unravelled; First Sinner; +; "
            + "Bell Eater; Father of the Flame; Palestag; Gurr the Outcast; Tormented Trobbio; +; "
            + "Shrine Guardian Seth; Savage Beastfly (Far Fields); Shakra; Pinstress; Skarrsinger Karmelita; Captain Blueblood; +; "
            + "Grand Mother Silk; Plasmidia; Lost Lace";

        // Временный список 0.0.13–0.0.15 (первый пантеон Gods of Pharloom). У кого он остался в файле настроек, меняется на новый.
        const string OldPantheon1 =
            "Moss Mother; Skull Tyrant; Bell Beast; Savage Beastfly (Chapel); Lace (Deep Docks); +; Fourth Chorus; Moorwing; Great Conchflies; Sister Splinter; Widow";

        // Списки до 0.9.28 (прежний порядок таблицы), дословно. У кого они остались в файле настроек, меняются на новые.
        const string OldPantheon2 =
            "Cogwork Dancers; Disgraced Chef Lugoli; Voltvyrm; Broodmother; Phantom; Trobbio; +; "
            + "Plasmalax; Raging Conchfly; Nyleth; Garmond & Zaza; Abersham the Insatiable; Groal the Great";
        const string OldPantheon3 =
            "Lace (Cradle); Summoned Saviour; Plasmified Zango; Crust King Khann; Second Sentinel; +; "
            + "Dreadclaw; Forebrothers Signis & Gron; Crawfather; Watcher at the Edge; The Unravelled; First Sinner";
        const string OldPantheon5 =
            "Moss Mother x2; Skull Tyrant; Bell Beast; Savage Beastfly (Chapel); Lace (Deep Docks); Fourth Chorus; Captain Blueblood (Bay); Moorwing; Great Conchflies; Sister Splinter; Widow; The Last Judge; +; "
            + "Clover Dancers; Disgraced Chef Lugoli; Voltvyrm; Broodmother; Phantom; Trobbio; +; "
            + "Plasmalax; Raging Conchfly; Nyleth; Lost Garmond; Abersham the Insatiable; Groal the Great; +; "
            + "Lace (Cradle); Summoned Saviour; Plasmified Zango; Crust King Khann; Second Sentinel; +; "
            + "Dreadclaw; Forebrothers Signis & Gron; Crawfather; Watcher at the Edge; The Unravelled; First Sinner; +; "
            + "Bell Eater; Father of the Flame; Palestag; Gurr the Outcast; Tormented Trobbio; +; "
            + "Shrine Guardian Seth; Savage Beastfly (Far Fields); Shakra; Pinstress; Skarrsinger Karmelita; Captain Blueblood; +; "
            + "Grand Mother Silk; Plasmidia; Lost Lace";

        // Ещё более старый список пятой симфонии (до 0.9.13): без скамеек на стыках частей (S2, S3, S4)
        static readonly string OlderPantheon5 = OldPantheon5
            .Replace("The Last Judge; +;", "The Last Judge;")
            .Replace("Groal the Great; +;", "Groal the Great;")
            .Replace("First Sinner; +;", "First Sinner;");

        // Бои, которых в моде пока нет, но которые стоят в списках
        internal static readonly string[] SeqNotYet = { };

        internal const int PantheonsOpen = 5;   // все пять дверей открыты
        static readonly string[] DefaultPantheons = { DefaultPantheon1, DefaultPantheon2, DefaultPantheon3, DefaultPantheon4, DefaultPantheon5 };
        readonly ConfigEntry<string>[] cfgPantheon = new ConfigEntry<string>[PantheonsOpen];

        List<Fight> seq;                 // идущий пантеон: бои по порядку (null: пантеон не идёт)
        readonly List<int> seqHeal = new List<int>();   // после боёв с этими номерами (с нуля) полное лечение
        int seqIndex;                    // номер идущего боя (с нуля)
        int seqNumber;                   // какой это пантеон (1…5)
        float seqStart;                  // когда начался (Time.unscaledTime)
        static int seqHits;              // сколько ударов пропущено за забег
        bool seqReturn;                  // возвращаемся из пантеона: герой встаёт в Атриуме, а не у статуи
        string seqResult = "";           // что написать после возвращения

        void InitPantheonConfig()
        {
            for (int i = 0; i < PantheonsOpen; i++)
                cfgPantheon[i] = Config.Bind("Pantheons", "Pantheon" + (i + 1), DefaultPantheons[i],
                    "Бои Пантеона " + (i + 1) + " по порядку, через точку с запятой. Названия как у статуй в Зале (например: Moss Mother; Widow). "
                    + "Знак + между боями: в этом месте здоровье и шёлк восстанавливаются полностью.");
            string moved = MigratePantheon1(cfgPantheon[0].Value);
            if (moved != cfgPantheon[0].Value)
            {
                cfgPantheon[0].Value = moved;
                Logger.LogInfo("Pantheon 1: the temporary list of 0.0.13 was in the settings file, it is replaced by the author's list");
            }
            for (int i = 1; i < PantheonsOpen; i++)
            {
                moved = MigrateOrder(i + 1, cfgPantheon[i].Value);
                if (moved == cfgPantheon[i].Value) continue;
                cfgPantheon[i].Value = moved;
                Logger.LogInfo("Pantheon " + (i + 1) + ": the old list was in the settings file, it is replaced by the new order");
            }
        }

        // Временный список прошлых сборок заменяется списком по умолчанию; любой другой (свой) остаётся как есть
        internal static string MigratePantheon1(string value)
        {
            if (value != null && value.Trim() == OldPantheon1) return DefaultPantheon1;
            return value;
        }

        // То же для симфоний, у которых список по умолчанию менялся
        internal static string MigrateOrder(int number, string value)
        {
            string v = value == null ? null : value.Trim();
            if (number == 2 && v == OldPantheon2) return DefaultPantheon2;
            if (number == 3 && v == OldPantheon3) return DefaultPantheon3;
            if (number == 5 && (v == OldPantheon5 || v == OlderPantheon5)) return DefaultPantheon5;
            return value;
        }

        internal static bool InPantheon { get { return (object)self != null && self.seq != null; } }

        // Разбирает список: названия боёв по порядку; в healAfter попадают номера боёв (с нуля), после которых стоит «+»
        internal static List<string> SeqNames(string text, List<int> healAfter)
        {
            var names = new List<string>();
            if (healAfter != null) healAfter.Clear();
            if (string.IsNullOrEmpty(text)) return names;
            foreach (string raw in text.Split(';', '\n'))
            {
                string s = raw.Trim();
                if (s.Length == 0) continue;
                string low = s.ToLowerInvariant();
                if (low == "+" || low == "rest" || low == "heal" || low == "отдых" || low == "лечение")
                {
                    if (healAfter != null && names.Count > 0 && !healAfter.Contains(names.Count - 1)) healAfter.Add(names.Count - 1);
                    continue;
                }
                names.Add(s);
            }
            return names;
        }

        static Fight FightByName(string name)
        {
            foreach (Fight f in Fights)
                if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) return f;
            return null;
        }

        // Дверь Door_PN -> номер открытого пантеона (0: такой двери нет или пантеон закрыт)
        internal static int DoorPantheon(string door)
        {
            int n;
            if (door == null || !door.StartsWith("Door_P") || !int.TryParse(door.Substring(6), out n)) return 0;
            return n >= 1 && n <= PantheonsOpen ? n : 0;
        }

        internal static bool NotYet(string name)
        {
            foreach (string n in SeqNotYet) if (string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        // Список пантеона по названиям -> бои по порядку. Незнакомые названия и комнаты, которых нет в этой копии игры
        // (roomMissing), пропускаются; «+» после пропущенного боя остаётся за последним боем, который в список попал.
        // why: что пропущено и почему (для лога). Чистая функция, её проверяет стенд.
        static List<Fight> SeqResolve(List<string> names, List<int> heal, Func<string, bool> roomMissing, List<int> healAfter, List<string> why)
        {
            var list = new List<Fight>();
            healAfter.Clear();
            for (int i = 0; i < names.Count; i++)
            {
                Fight f = FightByName(names[i]);
                if (f == null) { if (why != null) why.Add(NotYet(names[i]) ? "'" + names[i] + "' is not in the mod yet" : "there is no fight called '" + names[i] + "'"); }
                else if (roomMissing != null && roomMissing(f.Scene)) { if (why != null) why.Add("the room of " + f.Name + " is not in this copy of the game"); }
                else list.Add(f);
                if (heal != null && heal.Contains(i) && list.Count > 0 && !healAfter.Contains(list.Count - 1)) healAfter.Add(list.Count - 1);
            }
            return list;
        }

        string SeqText(int number)
        {
            return number >= 1 && number <= PantheonsOpen && cfgPantheon[number - 1] != null ? cfgPantheon[number - 1].Value : "";
        }

        // Бои пантеона из настройки (пропущенное пишется в лог)
        List<Fight> SeqFights(int number, List<int> healAfter)
        {
            var heal = new List<int>();
            List<string> names = SeqNames(SeqText(number), heal);
            var why = new List<string>();
            List<Fight> list = SeqResolve(names, heal, SceneMissing, healAfter, why);
            foreach (string w in why) Logger.LogWarning("Pantheon " + number + ": " + w + ", skipped");
            return list;
        }

        static string SeqTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        void StartSequence(int number)
        {
            List<Fight> list = SeqFights(number, seqHeal);
            if (list.Count == 0) { Flash(Loadout.L.T("В Пантеоне ", "Pantheon ") + number + Loadout.L.T(" нет боёв: проверь список в настройках", " has no fights: check the list in the settings")); return; }
            seq = list;
            seqNumber = number;
            seqIndex = 0;
            seqHits = 0;
            seqBinds = BindMask();
            seqStart = Time.unscaledTime;
            seqResult = "";
            runDiffs = null;       // обычный пантеон, не забег другого мода (EncoreLink.cs)
            fightDifficulty = Attuned;
            hitLogs = 0;
            var names = new List<string>();
            for (int i = 0; i < list.Count; i++) names.Add(list[i].Name + (seqHeal.Contains(i) ? " [heal]" : ""));
            Logger.LogInfo("Pantheon " + number + ": started, " + list.Count + " fights: " + string.Join(", ", names.ToArray()) + "; binds: " + BindList());
            FocusForget();
            zeroSilkNext = true;   // пантеон начинается с пустой катушкой (Plugin.cs, StartFight); дальше шёлк переходит из боя в бой
            StartCoroutine(Run(StartFight(list[0])));
        }

        // Победа в бою (пауза перед уходом уже прошла, Fights.cs, WinAfterPause). Вне пантеона: в Зал. В пантеоне: следующий бой, а после последнего — конец забега.
        IEnumerator LeaveAfterWin()
        {
            yield return StartCoroutine(HazardEnds());   // герой упал в лаву или шипы: сначала игра вернёт его (AfterDeath.cs)
            if (seq != null && seqIndex + 1 < seq.Count)
            {
                Runs.TellFightWon();
                // место лечения: в комнату отдыха, если она есть в бандле (RestRoom.cs), иначе лечение сразу
                if (seqHeal.Contains(seqIndex) && RestRoomInBundle()) yield return StartCoroutine(GoRest(0f));
                else yield return StartCoroutine(NextInSequence(0f));
                yield break;
            }
            if (seq != null) SequenceWon();
            else if (AskAgain(true)) { yield return StartCoroutine(RestartRun()); yield break; }   // EncoreLink.cs
            yield return StartCoroutine(ReturnToHall(0f));
        }

        IEnumerator NextInSequence(float wait)
        {
            Fight done = currentFight;
            if (wait > 0f) yield return new WaitForSeconds(wait);
            if (fade < 0.99f) yield return FadeTo(1f, 0.3f);
            var gm = GameManager.SilentInstance;
            float waited = 0f;
            while (gm != null && gm.IsInSceneTransition && waited < 5f) { waited += Time.unscaledDeltaTime; yield return null; }
            var pd = PlayerData.instance;
            if (gm == null || pd == null || seq == null)
            {
                Logger.LogWarning("Pantheon: the next fight could not be started, going back");
                yield return StartCoroutine(ReturnToHall(0f));
                yield break;
            }
            int health = pd.health, blue = pd.healthBlue, silk = pd.silk;
            RememberPoison();   // BlueMasks.cs
            bool heal = seqHeal.Contains(seqIndex);
            ToolCharges charges = null;    // остаток зарядов инструментов (ToolCharges.cs)
            if (!heal)
                try { charges = TakeCharges(pd); }
                catch (Exception e) { Logger.LogWarning("Pantheon: tool charges were not remembered: " + e.Message); }
            FocusTake();   // концентрацию Охотницы сбрасывают и лечение, и событие смены снаряжения ниже (FightFixes.cs)
            dropWritesAlso = done != null ? done.Scene : null;   // комната прошлого боя ещё загружена: её объекты в сейв не пишут
            keepFlies = true;   // выпущенные мушки летят в следующий бой (CogFlies.cs)
            int fliesOut = FliesOut();
            if (fliesOut > 0) Logger.LogInfo("Pantheon: cogflies out after the fight: " + fliesOut);
            ClearFight();
            RestoreSnapshot("between the fights of the pantheon");   // сейв как на входе в мод; заодно полное лечение
            AfterFightCleanup();
            if (!heal)
            {
                // заряды, здоровье и шёлк переходят из боя в бой; значки инструментов обновит SyncHud ниже
                try
                {
                    if (charges != null)
                    {
                        List<string> spent = GiveCharges(pd, charges);
                        Logger.LogInfo("Pantheon: tool charges carried over" + (spent.Count > 0 ? ": " + string.Join(", ", spent.ToArray()) : ", nothing spent"));
                    }
                }
                catch (Exception e) { Logger.LogWarning("Pantheon: tool charges were not carried over: " + e.Message); }
                try
                {
                    pd.health = Mathf.Clamp(health, 1, Mathf.Max(1, pd.CurrentMaxHealth));
                    pd.silk = Mathf.Clamp(silk, 0, Mathf.Max(0, pd.CurrentSilkMax));
                    SyncHud("pantheon: health and silk carried over");
                    CarryBlue(blue);   // BlueMasks.cs
                }
                catch (Exception e) { Logger.LogWarning("Pantheon: health and silk were not carried over: " + e.Message); }
            }
            FocusGiveBack(false);
            seqIndex++;
            Fight next = seq[seqIndex];
            Logger.LogInfo("Pantheon " + seqNumber + ": " + done.Name + " beaten, next " + next.Name + " (" + (seqIndex + 1) + " of " + seq.Count + "); "
                + (heal ? "full heal here" : "health " + pd.health + ", silk " + pd.silk + " carried over"));
            fightDifficulty = RunDifficulty();
            hitLogs = 0;
            int menu = menuTicket;
            yield return StartCoroutine(StartFight(next));
            if (menu != menuTicket) yield break;
            if (currentFight != next)
            {
                // бой не начался (игра была занята переходом): заканчиваем забег, чтобы не остаться в чужой комнате
                Logger.LogWarning("Pantheon " + seqNumber + ": " + next.Name + " did not start, the run is over");
                seqResult = PantheonTitle(seqNumber) + Loadout.L.T(": бой не запустился, забег прерван", ": the fight did not start, the run is over");
                currentFight = done;
                yield return StartCoroutine(ReturnToHall(0f));
            }
        }

        void SequenceWon()
        {
            if (RunByOther)
            {
                seqResult = "run of another mod: cleared";
                Runs.TellCleared();
                return;
            }
            float time = Time.unscaledTime - seqStart;
            int slot = SlotNow();
            bool fresh = MarkBeaten(beaten, slot, "Pantheon " + seqNumber, Attuned);
            seqBinds &= BindMask();
            bool medals = MarkBinds(beaten, slot, seqNumber, seqBinds);
            if (fresh || medals) SaveProgress();
            seqResult = PantheonTitle(seqNumber) + Loadout.L.T(" пройдена: ", " completed: ") + SeqTime(time) + Loadout.L.T(", пропущено ударов: ", ", hits taken: ") + seqHits;
            Logger.LogInfo("Pantheon " + seqNumber + ": completed, " + seq.Count + " fights in " + SeqTime(time) + ", hits taken " + seqHits
                + ", binds: " + BindNamesOf(seqBinds) + (medals ? " (new medals on the door)" : "") + ", save slot " + slot + (fresh ? ", new mark" : ", was completed before"));
        }

        // Возврат из пантеона закончен (победа, поражение или выход): забег снят; итог показан, если симфония пройдена или бой не запустился
        void SequenceOver()
        {
            if (seq == null) return;
            if (seqResult.Length == 0)
            {
                Logger.LogInfo("Pantheon " + seqNumber + ": the run ended at fight " + (seqIndex + 1) + " of " + seq.Count + " (" + seq[seqIndex].Name
                    + "), " + SeqTime(Time.unscaledTime - seqStart) + ", hits taken " + seqHits);
            }
            seq = null;
            if (!RunByOther && seqResult.Length > 0) Flash(seqResult);
            runDiffs = null;
        }

        // Мод отпустил героиню посреди симфонии (вышла из комнаты босса ногами, выход в меню): забег не продолжается.
        // До 0.9.17 он оставался в памяти: клавиша Атриума вела себя как кнопка выхода, окно вериг не открывалось,
        // а победа у статуи в Зале уводила в следующий бой старой симфонии.
        void DropRun(string why)
        {
            if (seq != null) Logger.LogInfo("Pantheon " + seqNumber + ": the run is dropped at fight " + (seqIndex + 1) + " of " + seq.Count + " (" + why + ")");
            seq = null;
            runDiffs = null;
            seqReturn = false;
            restPending = false;
            seqResult = "";
        }

        // Во время пантеона слева внизу: какой пантеон и какой бой по счёту
        void DrawPantheonTag()
        {
            if (seq == null || currentFight == null || RunByOther) return;
            PickStyles();
            float k = Screen.height / 1080f;
            Color old = GUI.color;
            string text = PantheonTitle(seqNumber) + "   " + (seqIndex + 1) + " / " + seq.Count;
            var r = new Rect(24f * k, Screen.height - (AnyBind() ? 124f : 60f) * k, 500f * k, 36f * k);
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, pickTag);
            GUI.color = new Color(1f, 1f, 1f, 0.9f);
            GUI.Label(r, text, pickTag);
            GUI.color = old;
        }
    }
}
