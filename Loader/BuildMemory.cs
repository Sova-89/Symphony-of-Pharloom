// ============================================================================
//  BuildMemory.cs: мод помнит последний билд игрока (герб, инструменты во всех гербах, дополнительные слоты).
//  Вход в мод: своё снаряжение игрока запоминается, на Хорнет надевается билд, с которым она была в моде в прошлый раз.
//  Выход из мода: возвращается то, что было надето в обычной игре.
//  Билды лежат в BepInEx\config\sova.symphony.builds.txt, для каждого слота сейва свой.
//  В сейв игры билд не попадает: когда игра сохраняется на скамейке Атриума или Зала, она пишет копию данных
//  со своим снаряжением игрока (OwnGearInSave). Поэтому после загрузки в данных всегда лежит своё, а не билд мода.
//  Билдом считается только то, что игрок поменял сам в комнатах мода. Что поменяли бой или забег другого мода (Encore), не запоминается.
//  Чего из билда в этом сейве ещё нет (герб, инструмент, закрытый слот), то не надевается.
//  Иглы, масок, катушки и навыков это не касается: они живут по правилам Gear.cs.
//  Кто зовёт: BeginSession и EndSession (Session.cs), Tick (Plugin.cs). Выключить: [Gear] RememberBuild = false.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using GlobalSettings;
using HarmonyLib;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        /// Что надето: герб, инструменты по слотам каждого герба, дополнительные слоты.
        internal sealed class GearSet
        {
            internal string Crest = "", Previous = "";
            internal bool Temp;       // герб выдан игрой на время
            internal bool Newest;     // у герба не было открытого следующего уровня (Охотница I, II, III)
            internal readonly SortedDictionary<string, List<string>> Slots = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            internal readonly SortedDictionary<string, string> Extra = new SortedDictionary<string, string>(StringComparer.Ordinal);

            /// Записи для файла; по ним же сравниваем два билда.
            internal List<string> Lines()
            {
                var l = new List<string> { "crest\t" + Crest };
                foreach (var e in Slots) l.Add("slots\t" + e.Key + "\t" + string.Join("\t", e.Value.ToArray()));
                foreach (var e in Extra) l.Add("extra\t" + e.Key + "\t" + e.Value);
                return l;
            }

            internal bool Same(GearSet other) { return other != null && Lines().SequenceEqual(other.Lines()); }
        }

        ConfigEntry<bool> rememberBuild;
        static bool ownGearGuard;          // подмена при сохранении установлена; без неё билд попал бы в сейв, и память билда не работает
        static GearSet ownGear;            // своё снаряжение игрока; null: билд мода сейчас не ведём
        static PlayerData ownGearOf;       // чьё оно: после загрузки другого сейва данные уже другие
        static GearSet gearSeen;           // что было надето при прошлой проверке; null: билд ещё не надет
        bool gearAway;                     // шёл бой, переход или чужой забег: перемены за это время не игрока
        int gearVersion;
        float gearCheckAt;

        internal static bool BuildKept { get { return session && ownGear != null; } }

        static string BuildsFile { get { return Path.Combine(BepInEx.Paths.ConfigPath, "sova.symphony.builds.txt"); } }

        void InitBuildMemory()
        {
            rememberBuild = Config.Bind("Gear", "RememberBuild", true,
                "Мод помнит последний билд (герб, инструменты, дополнительные слоты) для каждого слота сейва, надевает его при входе и возвращает прежнее снаряжение при выходе");
            try
            {
                new Harmony("sova.symphony.build").Patch(
                    AccessTools.Constructor(typeof(SaveGameData), new[] { typeof(PlayerData), typeof(SceneData) }),
                    prefix: new HarmonyMethod(typeof(Plugin), nameof(OwnGearInSave)));
                ownGearGuard = true;
            }
            catch (Exception e) { Logger.LogError("Build: the save could not be guarded, the build will not be remembered: " + e.Message); }
        }

        // ---------- вход, комнаты мода, выход ----------

        // Из BeginSession: в данных ещё своё снаряжение игрока
        void BuildBegin(PlayerData pd)
        {
            ownGear = null; ownGearOf = null; gearSeen = null; gearAway = false;
            if (rememberBuild == null || !rememberBuild.Value || !ownGearGuard) return;
            try { ownGear = TakeGear(pd); ownGearOf = pd; }
            catch (Exception e) { ownGear = null; Logger.LogError("Build: own gear was not remembered, the build of the mod is not put on: " + e); }
        }

        // Из Tick: надеть билд, как только героиня встала в комнате мода, потом замечать перемены
        void BuildTick()
        {
            if (!session || ownGear == null) return;
            var pd = PlayerData.instance;
            var gm = GameManager.SilentInstance;
            if (pd == null || !ReferenceEquals(pd, ownGearOf) || gm == null || HeroController.SilentInstance == null) return;
            if (!inRoom || currentFight != null || returning || leavingMod || RunByOther
                || gm.IsInSceneTransition || gm.GameState == GlobalEnums.GameState.LOADING || gm.GameState == GlobalEnums.GameState.ENTERING_LEVEL)
            {
                gearAway = true;
                return;
            }
            try
            {
                if (gearSeen == null)
                {
                    if (gm.GameState != GlobalEnums.GameState.PLAYING) return;
                    WearBuild(pd);
                    gearSeen = TakeGear(pd);
                    gearVersion = ToolItemManager.Version;
                    gearAway = false;
                    return;
                }
                // у игры есть счётчик перемен снаряжения; раз в секунду смотрим и без него
                if (!gearAway && ToolItemManager.Version == gearVersion && Time.unscaledTime < gearCheckAt) return;
                gearVersion = ToolItemManager.Version;
                gearCheckAt = Time.unscaledTime + 1f;
                var now = TakeGear(pd);
                bool changed = !now.Same(gearSeen), away = gearAway;
                gearAway = false;
                if (!changed) return;
                gearSeen = now;
                if (away) { Logger.LogInfo("Build: changed by a fight or a run of another mod, not remembered"); return; }
                now.Newest = NoNewerLevel(now.Crest);
                SaveBuild(BuildsFile, SlotNow(), now);
                Logger.LogInfo("Build: remembered for save slot " + SlotNow() + ": " + now.Crest);
            }
            catch (Exception e)
            {
                if (gearSeen == null) gearSeen = TakeGear(pd);   // не наделся: второй раз не пробуем
                Loadout.Host.Caught("Build memory", e);
            }
        }

        void WearBuild(PlayerData pd)
        {
            var build = ReadBuild(BuildsFile, SlotNow());
            if (build == null) return;
            if (SpecialCrest(ownGear.Crest) || ownGear.Temp)
            {
                Logger.LogInfo("Build: the game itself put the crest " + ownGear.Crest + " on, the build is not put on");
                return;
            }
            NewestLevel(build);
            var missing = new List<string>();
            var wear = FitBuild(build, TakeGear(pd), CrestOpen, SlotOpen, ToolOpen, pd.UnlockedExtraBlueSlot || pd.UnlockedExtraYellowSlot, missing);
            if (missing.Count > 0) Logger.LogInfo("Build: not in this save yet: " + string.Join(", ", missing.ToArray()));
            if (wear.Same(ownGear)) return;
            GearChange("the build of the last visit", delegate { WriteGear(pd, wear); TellGear(pd); });
            if (missing.Count > 0) Flash(Loadout.L.T("Прошлый билд надет, но не весь: чего-то ещё нет в сохранении", "Your last build is on, except for what this save does not have yet"));
        }

        // Из EndSession: вернуть своё снаряжение игрока
        void BuildEnd(string why)
        {
            var own = ownGear; var pd = PlayerData.instance;
            bool worn = gearSeen != null;
            ownGear = null; gearSeen = null;
            if (own == null || !worn || pd == null || !ReferenceEquals(pd, ownGearOf)) { ownGearOf = null; return; }
            ownGearOf = null;
            try
            {
                if (TakeGear(pd).Same(own)) return;
                WriteGear(pd, own);
                if (HeroController.SilentInstance == null) return;   // вышли в меню: показывать некому
                // с билдом мода запас инструментов мог быть меньше (сумка): возвращаем заряды, какими были на входе
                deep.RemoveAll(d => d.Field.Name != "Tools");
                DeepRestore(pd, new List<string>());
                TellGear(pd);
                TrimNow(pd);
                SyncHud("own gear is back");
                Logger.LogInfo("Build: own gear is back (" + why + "): " + own.Crest);
            }
            catch (Exception e) { Logger.LogError("Build: own gear was not put back: " + e); }
        }

        // ---------- снаряжение в данных игрока ----------

        internal static GearSet TakeGear(PlayerData pd)
        {
            var g = new GearSet { Crest = pd.CurrentCrestID ?? "", Previous = pd.PreviousCrestID ?? "", Temp = pd.IsCurrentCrestTemp };
            foreach (var e in pd.ToolEquips.Enumerate())
                if (e.Value.Slots != null) g.Slots[e.Key] = e.Value.Slots.Select(s => s.EquippedTool ?? "").ToList();
            foreach (var e in pd.ExtraToolEquips.Enumerate()) g.Extra[e.Key] = e.Value.EquippedTool ?? "";
            return g;
        }

        /// Только данные; игре о перемене говорит TellGear. Открытые слоты и гербы остаются открытыми.
        internal static void WriteGear(PlayerData pd, GearSet g)
        {
            foreach (var crest in pd.ToolEquips.GetValidNames().Union(g.Slots.Keys).ToList())
            {
                List<string> want;
                g.Slots.TryGetValue(crest, out want);
                var data = pd.ToolEquips.GetData(crest);
                if (data.Slots == null && want == null) continue;
                var slots = data.Slots != null ? new List<ToolCrestsData.SlotData>(data.Slots) : new List<ToolCrestsData.SlotData>();
                while (want != null && slots.Count < want.Count) slots.Add(new ToolCrestsData.SlotData());
                for (int i = 0; i < slots.Count; i++)
                {
                    var s = slots[i];
                    s.EquippedTool = want != null && i < want.Count ? want[i] : "";
                    slots[i] = s;
                }
                data.Slots = slots;
                pd.ToolEquips.SetData(crest, data);
            }
            foreach (var id in pd.ExtraToolEquips.GetValidNames().Union(g.Extra.Keys).ToList())
            {
                string tool;
                var s = pd.ExtraToolEquips.GetData(id);
                s.EquippedTool = g.Extra.TryGetValue(id, out tool) ? tool : "";
                pd.ExtraToolEquips.SetData(id, s);
            }
            pd.CurrentCrestID = g.Crest;
            pd.PreviousCrestID = g.Previous;
            pd.IsCurrentCrestTemp = g.Temp;
        }

        // Навык и боевые инструменты для кнопок и HUD игра держит отдельно и пересобирает, только если сменился герб или поднят этот флаг.
        // WriteGear пишет слоты мимо игры, поэтому флаг поднимаем сами. Без него при том же гербе до следующего перехода
        // в HUD горел прежний навык, а надетый билдом не срабатывал.
        static readonly FieldInfo fAttackToolsChanged = typeof(ToolItemManager).GetField("queueAttackToolsChanged", AnyInst);

        // Как CrestPutBack (Session.cs): SetEquippedCrest ничего не делает, если герб уже записан, поэтому на миг стираем запись
        static void TellGear(PlayerData pd)
        {
            string crest = pd.CurrentCrestID, prev = pd.PreviousCrestID; bool temp = pd.IsCurrentCrestTemp;
            pd.CurrentCrestID = "";
            try { ToolItemManager.SetEquippedCrest(crest); }
            finally { pd.CurrentCrestID = crest; pd.PreviousCrestID = prev; pd.IsCurrentCrestTemp = temp; }
            var tools = ManagerSingleton<ToolItemManager>.Instance;
            if (tools != null && fAttackToolsChanged != null) fAttackToolsChanged.SetValue(tools, true);
            else Log("Build: the skill on the HUD may be out of date until the next room");
            ToolItemManager.SendEquippedChangedEvent(true);
            ToolItemManager.ReportAllBoundAttackToolsUpdated();
        }

        /// Билд, каким его можно надеть в этом сейве. Гербы и слоты, про которые билд молчит, остаются как есть (own).
        internal static GearSet FitBuild(GearSet build, GearSet own, Func<string, bool> crestOpen, Func<string, int, bool> slotOpen,
            Func<string, bool> toolOpen, bool extraOpen, List<string> missing)
        {
            bool crestOk = crestOpen(build.Crest);
            if (!crestOk) missing.Add(build.Crest);
            var g = new GearSet { Crest = crestOk ? build.Crest : own.Crest };
            g.Previous = g.Crest == own.Crest ? own.Previous : own.Crest;
            foreach (var e in own.Slots) g.Slots[e.Key] = e.Value;
            foreach (var e in own.Extra) g.Extra[e.Key] = e.Value;
            Func<string, string> fit = tool =>
            {
                if (tool.Length == 0 || toolOpen(tool)) return tool;
                if (!missing.Contains(tool)) missing.Add(tool);
                return "";
            };
            foreach (var e in build.Slots)
            {
                if (!crestOpen(e.Key)) continue;
                var list = new List<string>();
                for (int i = 0; i < e.Value.Count; i++) list.Add(slotOpen(e.Key, i) ? fit(e.Value[i]) : "");
                g.Slots[e.Key] = list;
            }
            if (extraOpen || own.Extra.Count > 0)
                foreach (var e in build.Extra) g.Extra[e.Key] = fit(e.Value);
            return g;
        }

        // ---------- что открыто в сейве ----------

        static bool SpecialCrest(string name)
        {
            return name == Gameplay.CloaklessCrest.name || name == Gameplay.CursedCrest.name;
        }

        // «Без герба» и «проклятую» надевает плитка в окне снаряжения, открывать их не нужно
        static bool CrestOpen(string name)
        {
            var c = ToolItemManager.GetCrestByName(name);
            return c != null && (c.IsUnlocked || SpecialCrest(name));
        }

        static bool SlotOpen(string crest, int i)
        {
            var c = ToolItemManager.GetCrestByName(crest);
            if (c == null || i >= c.Slots.Length) return false;
            var saved = c.SaveData.Slots;
            return !c.Slots[i].IsLocked || (saved != null && i < saved.Count && saved[i].IsUnlocked);
        }

        static bool ToolOpen(string name)
        {
            var t = ToolItemManager.GetToolByName(name);
            return t != null && t.IsUnlocked;
        }

        static readonly FieldInfo fNextLevel = typeof(ToolCrest).GetField("upgradedVersion", AnyInst);

        static bool NoNewerLevel(string crest)
        {
            var c = ToolItemManager.GetCrestByName(crest);
            return c != null && !c.IsUpgradedVersionUnlocked;
        }

        // Билд собран на последнем уровне герба, а в обычной игре с тех пор открыт следующий: берём его с теми же инструментами
        static void NewestLevel(GearSet build)
        {
            if (!build.Newest || fNextLevel == null) return;
            var c = ToolItemManager.GetCrestByName(build.Crest);
            while (c != null && c.IsUpgradedVersionUnlocked)
            {
                var next = fNextLevel.GetValue(c) as ToolCrest;
                if (next == null) return;
                List<string> tools;
                if (build.Slots.TryGetValue(c.name, out tools)) build.Slots[next.name] = tools;
                build.Crest = next.name;
                c = next;
            }
        }

        // ---------- сохранение игры ----------

        // Игра пишет сейв в другом потоке уже после вызова, поэтому подменить данные на время нельзя: отдаём ей копию
        public static void OwnGearInSave(ref PlayerData __0)
        {
            if (!session || ownGear == null || !ReferenceEquals(__0, ownGearOf)) return;
            try { __0 = WithOwnGear(__0, ownGear); }
            catch (Exception e) { Log("Build: the save got the build of the mod instead of own gear: " + e); }
        }

        static readonly MethodInfo mClone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        internal static PlayerData WithOwnGear(PlayerData pd, GearSet own)
        {
            var copy = (PlayerData)mClone.Invoke(pd, null);
            copy.ToolEquips = new ToolCrestsData();
            foreach (var e in pd.ToolEquips.Enumerate()) copy.ToolEquips.SetData(e.Key, e.Value);
            copy.ExtraToolEquips = new FloatingCrestSlotsData();
            foreach (var e in pd.ExtraToolEquips.Enumerate()) copy.ExtraToolEquips.SetData(e.Key, e.Value);
            WriteGear(copy, own);
            if (own.Temp)
            {
                // временный герб игра в сейв не пишет (PlayerData.OnBeforeSave)
                copy.CurrentCrestID = own.Previous; copy.PreviousCrestID = ""; copy.IsCurrentCrestTemp = false;
            }
            return copy;
        }

        // ---------- файл: «слот, что, имя, значения» через табуляцию ----------

        internal static GearSet ReadBuild(string file, int slot)
        {
            if (slot <= 0 || !File.Exists(file)) return null;
            GearSet g = null;
            foreach (var line in File.ReadAllLines(file))
            {
                var p = line.Split('\t');
                if (p.Length < 3 || p[0] != slot.ToString()) continue;
                if (g == null) g = new GearSet();
                if (p[1] == "crest") g.Crest = p[2];
                else if (p[1] == "newest") g.Newest = p[2] == "1";
                else if (p[1] == "slots") g.Slots[p[2]] = p.Skip(3).ToList();
                else if (p[1] == "extra" && p.Length > 3) g.Extra[p[2]] = p[3];
            }
            return g != null && g.Crest.Length > 0 ? g : null;
        }

        internal static void SaveBuild(string file, int slot, GearSet g)
        {
            if (slot <= 0) return;
            var lines = File.Exists(file) ? File.ReadAllLines(file).Where(l => !l.StartsWith(slot + "\t")).ToList() : new List<string>();
            foreach (var l in g.Lines()) lines.Add(slot + "\t" + l);
            lines.Add(slot + "\tnewest\t" + (g.Newest ? "1" : "0"));
            File.WriteAllLines(file, lines.ToArray());
        }
    }
}
