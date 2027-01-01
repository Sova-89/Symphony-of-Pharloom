// Symphony of Pharloom: три сложности боя у статуи, как в Зале богов Hollow Knight.
//
//   Attuned    обычный бой
//   Ascended   любой урон по Хорнет удваивается
//   Radiant    любой урон по Хорнет смертелен
//
// Все три сложности открыты сразу; пройденное запоминается отдельно для каждого слота
// сейва, в файле мода (сейв игры не трогается); здоровье боссов по сложностям пока одинаковое.
//
// Правила урона те же, что в Gods of Pharloom, чтобы забеги можно было сравнивать; код свой.
// Урон меняется в одном месте: перед PlayerData.TakeHealth, через который игра снимает здоровье с героя.
// Всё остальное (синее здоровье, треснувшая маска, смерть) игра делает сама, как обычно.
// После смерти босса правило снимается: случайный удар, пока босс доигрывает смерть, победу не отнимает.
//
// Как выбирается: «вверх» у статуи открывает окошко (герой стоит), вверх и вниз ходят по строкам, прыжок или
// Enter начинает бой, удар или Esc закрывает. Последний выбор мод помнит. Вид окошка: PickWindow.cs.
using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        internal const int Attuned = 0, Ascended = 1, Radiant = 2, DiffCount = 3;
        internal static readonly string[] DiffKeys = { "Attuned", "Ascended", "Radiant" };

        static int fightDifficulty;       // сложность идущего боя
        static int hitLogs;               // про изменённый урон в лог пишем первые несколько раз за бой
        ConfigEntry<string> cfgDifficulty;

        void InitDifficultyConfig()
        {
            cfgDifficulty = Config.Bind("Fights", "Difficulty", DiffKeys[Attuned],
                "Сложность, выбранная у статуи в прошлый раз: Attuned, Ascended или Radiant. Меняется в окошке у статуи.");
        }

        void InitDifficulty()
        {
            try
            {
                var m = AccessTools.Method(typeof(PlayerData), "TakeHealth");
                if (m == null) Logger.LogError("Difficulty: PlayerData.TakeHealth was not found, Ascended and Radiant will play as Attuned");
                else
                {
                    new Harmony("sova.symphony.difficulty").Patch(m, prefix: new HarmonyMethod(typeof(Plugin), nameof(TakeHealthPrefix)));
                    Logger.LogInfo("Difficulty: damage rule installed (Ascended x2, Radiant lethal)");
                }
            }
            catch (Exception e) { Logger.LogError("Difficulty: the damage rule was not installed: " + e.Message); }
            LoadProgress();
        }

        internal static int DiffIndex(string key)
        {
            for (int i = 0; i < DiffCount; i++)
                if (string.Equals(DiffKeys[i], (key ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) return i;
            return Attuned;
        }

        static string DiffName(int d)
        {
            if (d == Ascended) return Loadout.L.T("Вознесшийся", "Ascended");
            if (d == Radiant) return Loadout.L.T("Светозарный", "Radiant");
            return Loadout.L.T("Сонастроенный", "Attuned");
        }

        // ---------- правило урона ----------
        internal static int HitFor(int difficulty, int amount)
        {
            if (amount <= 0) return amount;
            if (difficulty == Radiant) return int.MaxValue;
            if (difficulty == Ascended) return amount > int.MaxValue / 2 ? int.MaxValue : amount * 2;
            return amount;
        }

        // Игра снимает здоровье с героя. В бою мода, пока мод не уводит героя, урон считается по сложности.
        public static void TakeHealthPrefix(ref int amount)
        {
            var p = self;
            if ((object)p == null || p.currentFight == null || leaving) return;
            if (amount > 0 && p.seq != null) seqHits++;   // пропущенные удары за забег пантеона (Pantheon.cs)
            int was = amount;
            amount = HitFor(fightDifficulty, amount);
            if (amount == was || hitLogs >= 5) return;
            hitLogs++;
            p.Logger.LogInfo("Difficulty: a hit of " + was + " counts as " + (amount == int.MaxValue ? "lethal" : amount.ToString())
                + " (" + DiffKeys[fightDifficulty] + ")");
        }

        // ---------- что пройдено: отдельно для каждого слота сейва, в файле мода ----------
        static readonly Dictionary<string, int> beaten = new Dictionary<string, int>();   // «слот|бой» -> биты сложностей

        static string ProgressFile { get { return Path.Combine(BepInEx.Paths.ConfigPath, "sova.symphony.progress.txt"); } }

        static string ProgressKey(int slot, string fight) { return slot + "|" + fight; }

        // Файл: строка на бой, «слот <tab> бой <tab> сложности», например «2	Moss Mother	Attuned,Radiant».
        // Вериги, с которыми пройдена симфония: «2	Pantheon 1 binds	Needle,Silk» (DoorBinds.cs)
        internal static void ProgressRead(string text, Dictionary<string, int> into)
        {
            into.Clear();
            if (string.IsNullOrEmpty(text)) return;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim('\r', ' ');
                if (line.Length == 0 || line[0] == '#') continue;
                string[] p = line.Split('\t');
                int slot;
                if (p.Length < 3 || !int.TryParse(p[0], out slot) || p[1].Length == 0) continue;
                int mask = 0;
                string[] keys = MarkKeys(p[1]);
                foreach (string d in p[2].Split(','))
                    for (int i = 0; i < keys.Length; i++)
                        if (string.Equals(keys[i], d.Trim(), StringComparison.OrdinalIgnoreCase)) mask |= 1 << i;
                if (mask != 0) into[ProgressKey(slot, p[1])] = mask;
            }
        }

        internal static string ProgressText(Dictionary<string, int> from)
        {
            var keys = new List<string>(from.Keys);
            keys.Sort(StringComparer.Ordinal);
            var sb = new System.Text.StringBuilder();
            sb.Append("# Symphony of Pharloom: какие сложности пройдены у статуй. Слот сейва, бой, сложности. Сейв игры здесь ни при чём.\n");
            foreach (string k in keys)
            {
                int bar = k.IndexOf('|');
                int mask = from[k];
                var names = new List<string>();
                string[] marks = MarkKeys(k);
                for (int i = 0; i < marks.Length; i++) if ((mask & (1 << i)) != 0) names.Add(marks[i]);
                if (bar <= 0 || names.Count == 0) continue;
                sb.Append(k.Substring(0, bar)).Append('\t').Append(k.Substring(bar + 1)).Append('\t').Append(string.Join(",", names.ToArray())).Append('\n');
            }
            return sb.ToString();
        }

        internal static int BeatenMask(Dictionary<string, int> d, int slot, string fight)
        {
            int mask;
            return d.TryGetValue(ProgressKey(slot, fight), out mask) ? mask : 0;
        }

        // Возвращает true, если такой отметки ещё не было
        internal static bool MarkBeaten(Dictionary<string, int> d, int slot, string fight, int difficulty)
        {
            if (difficulty < 0 || difficulty >= DiffCount || string.IsNullOrEmpty(fight)) return false;
            int mask = BeatenMask(d, slot, fight);
            if ((mask & (1 << difficulty)) != 0) return false;
            d[ProgressKey(slot, fight)] = mask | (1 << difficulty);
            return true;
        }

        void LoadProgress()
        {
            try
            {
                string path = ProgressFile;
                if (File.Exists(path)) ProgressRead(File.ReadAllText(path), beaten);
                Logger.LogInfo("Difficulty: progress loaded, " + beaten.Count + " statue records (" + path + ")");
            }
            catch (Exception e) { Logger.LogWarning("Difficulty: progress was not read: " + e.Message); }
        }

        static void SaveProgress()
        {
            try { File.WriteAllText(ProgressFile, ProgressText(beaten)); }
            catch (Exception e) { Log("Difficulty: progress was not written: " + e.Message); }
        }

        static int SlotNow()
        {
            var gm = GameManager.SilentInstance;
            return gm != null ? gm.profileID : 0;
        }

        // Босс побеждён: ставим отметку сложности для этого слота сейва
        static void DifficultyWon()
        {
            var p = self;
            if ((object)p == null || p.currentFight == null) return;
            if (p.seq != null) return;   // победа внутри пантеона статую в Зале не отмечает: отметка у пантеона своя (Pantheon.cs)
            if (p.noMark) { p.Logger.LogInfo("Difficulty: " + p.currentFight.Name + " beaten with the settings of another mod, no mark"); return; }
            int slot = SlotNow();
            bool fresh = MarkBeaten(beaten, slot, p.currentFight.Name, fightDifficulty);
            if (fresh) SaveProgress();
            p.Logger.LogInfo("Difficulty: " + p.currentFight.Name + " beaten on " + DiffKeys[fightDifficulty] + ", save slot " + slot
                + (fresh ? ", new mark" : ", this mark was there already"));
        }

        // ---------- окошко выбора у статуи ----------
        Fight pickFight;
        int pickSeq;              // 0: выбор сложности у статуи; 1…5: окошко перед пантеоном
        HeroController pickHero;
        readonly object pickBlock = new object();
        GUIStyle pickTag;
        int pickStyleVer = -1;

        // Окошко перед пантеоном: что в нём за бои, какие привязки включены, начать или отмена
        void OpenPantheonPick(int number)
        {
            var heal = new List<int>();
            List<Fight> list = SeqFights(number, heal);
            if (list.Count == 0) { Flash(Loadout.L.T("В Пантеоне ", "Pantheon ") + number + Loadout.L.T(" нет боёв: проверь список в настройках", " has no fights: check the list in the settings")); return; }
            pickSeq = number;
            pickRow = BindCount;   // курсор на «начать»: два нажатия, как раньше
            pickFight = list[0];
            var hero = HeroController.SilentInstance;
            if (hero != null) { hero.AddInputBlocker(pickBlock); pickHero = hero; }
            Logger.LogInfo("Pantheon " + number + ": the door panel is open, " + list.Count + " fights");
        }

        void OpenPick(Fight f)
        {
            pickSeq = 0;
            pickFight = f;
            pickRow = DiffIndex(cfgDifficulty.Value);
            var hero = HeroController.SilentInstance;
            if (hero != null) { hero.AddInputBlocker(pickBlock); pickHero = hero; }
            Logger.LogInfo("Difficulty: choosing for " + f.Name + " (last time " + DiffKeys[pickRow] + ")");
        }

        void ClosePick(string why)
        {
            if (pickFight == null) return;
            pickFight = null;
            int wasSeq = pickSeq;
            pickSeq = 0;
            if (pickHero != null)
            {
                StartCoroutine(ReleaseHero(pickHero));
                pickHero = null;
            }
            if (why != "start") Logger.LogInfo(wasSeq > 0 ? "Pantheon " + wasSeq + ": the door panel is closed (" + why + ")" : "Difficulty: choice closed (" + why + ")");
        }

        void PickStyles()
        {
            Loadout.Theme.Ensure();
            if (pickStyleVer == Loadout.Theme.Version && pickTag != null) return;
            pickStyleVer = Loadout.Theme.Version;
            pickTag = new GUIStyle(Loadout.Theme.PaneText) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
        }

        static Color DiffColor(int d)
        {
            return d == Radiant ? Loadout.Theme.Radiant : d == Ascended ? Loadout.Theme.Ascended : Loadout.Theme.Attuned;
        }

        // В бою на Ascended и Radiant сложность подписана слева внизу, над значками привязок: видно на записи забега
        void DrawDifficultyTag()
        {
            if (currentFight == null || fightDifficulty == Attuned) return;
            PickStyles();
            float k = Screen.height / 1080f;
            Color old = GUI.color;
            Color c = DiffColor(fightDifficulty);
            var r = new Rect(24f * k, Screen.height - (AnyBind() ? 124f : 60f) * k, 400f * k, 36f * k);
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), DiffKeys[fightDifficulty], pickTag);
            GUI.color = new Color(c.r, c.g, c.b, 0.95f);
            GUI.Label(r, DiffKeys[fightDifficulty], pickTag);
            GUI.color = old;
        }
    }
}
