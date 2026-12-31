// LoadoutMath.cs: арифметика снаряжения и гербов. Перенесено из Encore (ModLogic.cs), мод того же автора, лицензия MIT.
using System;
using System.Collections.Generic;

namespace SymphonyLoader.Loadout
{
    /// Сборка Хорнет: привязки и коды навыков. Чистая арифметика, сами навыки трогает LoadoutBuild.cs.
    internal static class BuildMath
    {
        /// Привязки по порядку и их буквы: Needle, Silk, Tools, Mask.
        internal const string Letters = "NSTM";
        internal const int Bindings = 4;
        /// Навыки, которые можно отключить, в порядке показа.
        internal static readonly string[] SkillCodes = { "dash", "claw", "eva", "soar", "grip", "needolin", "strike", "drift", "fay" };

        // ---- числовое снаряжение (0.27.0): игла, маски, шёлк, катушка, сумка, набор ----------------
        internal const int GearNeedle = 0, GearMasks = 1, GearSilk = 2, GearRegen = 3, GearPouch = 4, GearKit = 5, GearCount = 6;

        /// Наименьшее значение: масок не бывает меньше одной, остальное начинается с нуля.
        internal static int GearMin(int gear)
        {
            return gear == GearMasks ? 1 : 0;
        }

        /// Наибольшее значение. Привязка Mask урезает маски до maskCap (у GoP это 5), привязка Silk — шёлк до 9.
        internal static int GearMax(int gear, bool maskBinding, int maskCap, bool silkBinding)
        {
            switch (gear)
            {
                case GearMasks: return maskBinding ? Math.Max(1, Math.Min(10, maskCap)) : 10;
                case GearSilk: return silkBinding ? 9 : 18;
                case GearRegen: return 3;
                default: return 4;   // игла, сумка и набор: 0..4
            }
        }

        /// Верига сейчас урезает это число: в сейве больше, чем она разрешает. Менять его нельзя, настоящее значение пропадёт.
        internal static bool HeldByBinding(int gear, int masks, int silk, bool maskBinding, int maskCap, bool silkBinding, int silkCap)
        {
            if (gear == GearMasks) return maskBinding && masks > maskCap;
            if (gear == GearSilk) return silkBinding && silk > silkCap;
            return false;
        }

        /// Шаг по кругу, как нажатие в меню GoP: за верхним значением идёт нижнее. dir > 0 — вперёд (левая кнопка), иначе назад (правая).
        /// Значение вне диапазона (например, 10 масок при привязке) уходит на край.
        internal static int Step(int current, int dir, int min, int max)
        {
            if (max < min) return min;
            if (current < min || current > max) return dir >= 0 ? min : max;
            int next = current + (dir >= 0 ? 1 : -1);
            if (next > max) return min;
            if (next < min) return max;
            return next;
        }

        /// Состояние плащей как у GoP: 0 нет, 1 только странника, 2 только Фейдаун, 3 оба (биты: 1 — странник, 2 — Фейдаун).
        internal static int CloakState(bool drift, bool fay)
        {
            return (drift ? 1 : 0) | (fay ? 2 : 0);
        }

        /// Известный код навыка?
        internal static bool KnownSkill(string code)
        {
            return Array.IndexOf(SkillCodes, code) >= 0;
        }

        /// Список отключённых навыков в виде «dash,grip»: только известные коды, без повторов, в порядке SkillCodes. Всё лишнее отбрасывается.
        internal static string NormalizeSkills(string csv)
        {
            if (string.IsNullOrEmpty(csv)) return "";
            string text = "";
            for (int i = 0; i < SkillCodes.Length; i++)
                if (HasSkill(csv, SkillCodes[i])) text += (text.Length > 0 ? "," : "") + SkillCodes[i];
            return text;
        }

        /// Есть ли код в списке.
        internal static bool HasSkill(string csv, string code)
        {
            if (string.IsNullOrEmpty(csv) || string.IsNullOrEmpty(code)) return false;
            string[] parts = csv.Split(',');
            for (int i = 0; i < parts.Length; i++)
                if (parts[i].Trim() == code) return true;
            return false;
        }

        /// Список после отключения навыка (off = true: код добавляется) или возвращения (off = false: код убирается).
        internal static string WithSkill(string csv, string code, bool off)
        {
            if (!KnownSkill(code)) return NormalizeSkills(csv);
            string text = "";
            for (int i = 0; i < SkillCodes.Length; i++)
            {
                string c = SkillCodes[i];
                bool has = c == code ? off : HasSkill(csv, c);
                if (has) text += (text.Length > 0 ? "," : "") + c;
            }
            return text;
        }

    }

    /// Порядок и уровни крестов (0.28.4): у Охотницы три уровня, и во вкладке «Привязки» их можно переключать, а не только надевать высший.
    /// Кресты одной семьи идут подряд, по уровням (низший первым); семьи — в порядке первого появления в списке игры.
    internal static class CrestMath
    {
        internal sealed class Entry
        {
            internal string Name = "", Previous = "";
            internal bool Unlocked;
            internal Entry(string name, string previous, bool unlocked) { Name = name ?? ""; Previous = previous ?? ""; Unlocked = unlocked; }
        }

        /// Открытые кресты по семьям: версии одного креста подряд, низший уровень первым; семьи — в порядке первого появления в списке игры.
        /// level[имя] — номер уровня (1, 2, 3…), levels[имя] — сколько уровней открыто; обе записи есть только у крестов, у которых открыто
        /// больше одной версии (одному кресту номер не нужен). level и levels можно не передавать (null).
        internal static List<List<string>> Families(List<Entry> all, Dictionary<string, int> level, Dictionary<string, int> levels)
        {
            List<List<string>> result = new List<List<string>>();
            if (all == null) return result;
            Dictionary<string, Entry> byName = new Dictionary<string, Entry>();
            for (int i = 0; i < all.Count; i++)
                if (all[i] != null && all[i].Name.Length > 0 && !byName.ContainsKey(all[i].Name)) byName[all[i].Name] = all[i];

            List<string> rootOrder = new List<string>();
            Dictionary<string, List<string>> family = new Dictionary<string, List<string>>();
            Dictionary<string, int> depthOf = new Dictionary<string, int>();
            for (int i = 0; i < all.Count; i++)
            {
                Entry e = all[i];
                if (e == null || !e.Unlocked || e.Name.Length == 0 || depthOf.ContainsKey(e.Name)) continue;
                string root = e.Name;
                int depth = 0;
                for (int guard = 0; guard < 8; guard++)
                {
                    Entry cur;
                    if (!byName.TryGetValue(root, out cur) || cur.Previous.Length == 0 || !byName.ContainsKey(cur.Previous)) break;
                    root = cur.Previous;
                    depth++;
                }
                List<string> members;
                if (!family.TryGetValue(root, out members))
                {
                    members = new List<string>();
                    family[root] = members;
                    rootOrder.Add(root);
                }
                members.Add(e.Name);
                depthOf[e.Name] = depth;
            }
            for (int r = 0; r < rootOrder.Count; r++)
            {
                List<string> members = family[rootOrder[r]];
                // сортировка вставками: устойчивая и без делегатов (семья — до трёх-четырёх крестов)
                for (int a = 1; a < members.Count; a++)
                {
                    string x = members[a];
                    int b = a - 1;
                    while (b >= 0 && depthOf[members[b]] > depthOf[x]) { members[b + 1] = members[b]; b--; }
                    members[b + 1] = x;
                }
                if (members.Count > 1 && level != null && levels != null)
                    for (int m = 0; m < members.Count; m++)
                    {
                        level[members[m]] = depthOf[members[m]] + 1;
                        levels[members[m]] = members.Count;
                    }
                result.Add(members);
            }
            return result;
        }

        /// Какую версию креста показывать плиткой семьи: надета одна из них — она; иначе выбранная в прошлый раз (picked), если она ещё
        /// открыта; иначе высшая.
        internal static string Representative(List<string> members, string current, string picked)
        {
            if (members == null || members.Count == 0) return "";
            if (!string.IsNullOrEmpty(current) && members.Contains(current)) return current;
            if (!string.IsNullOrEmpty(picked) && members.Contains(picked)) return picked;
            return members[members.Count - 1];
        }

        /// Следующая (dir = 1) или предыдущая (dir = −1) версия по кругу, как у плаща. Одна версия или имени нет в семье — остаётся та же.
        internal static string Step(List<string> members, string from, int dir)
        {
            if (members == null || members.Count == 0) return from ?? "";
            int at = members.IndexOf(from ?? "");
            if (at < 0 || members.Count == 1) return from ?? "";
            int n = members.Count;
            return members[(((at + (dir >= 0 ? 1 : -1)) % n) + n) % n];
        }

        /// Сколько крестов в ряду, когда рядов несколько: ровно, без «7 и 2» (9 крестов — 5 и 4).
        internal static int PerRow(int total, int most)
        {
            if (total <= 0 || most <= 0) return Math.Max(1, most);
            int rows = (total + most - 1) / most;
            return rows > 1 ? (total + rows - 1) / rows : most;
        }
    }
}
