// Rooms.cs: правила комнат. Комната босса сама решает по сейву, показывать ли босса:
// догружать ли его арену, включать ли объекты, оставлять ли труп. В нашем бою эти решения
// подменяются правилами из таблицы Rules, чтобы босс был на месте при любом сейве.
// Действуют только в сцене текущего боя (currentFight) и её дополнительных сценах.
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        // На каком компоненте игры срабатывает правило
        enum K
        {
            Loader,        // SceneAdditiveLoadConditional: догружает арену босса, если сейв разрешает
            Activator,     // TestGameObjectActivator: включает/выключает объекты по условиям
            PersistBool,   // PersistentBoolItem: помнит «бой уже был»
            OffIfTrue,     // DeactivateIfPlayerdataTrue
            OffIfFalse,    // DeactivateIfPlayerdataFalse
            OnIfFalse,     // ActivateIfPlayerdataFalse
            OnIfTrue,      // ActivateIfPlayerdataTrue
            Response,      // PlayerDataTestResponse
            Sequence,      // StateChangeSequence.CheckCompleteBool
            Battle,        // BattleScene.Awake
        }

        // Что сделать
        enum A
        {
            Keep,          // убрать сам компонент: объект остаётся как есть, сейв на него не влияет
            Off,           // выключить объект
            On,            // включить объект
            Remove,        // удалить объект
            Force,         // загрузчик арены грузит её при любом сейве
            ForceReset,    // то же + очистить общий список загрузок
            SecondChild,   // у объекта включить второго ребёнка, выключить первого
            FirstChild,    // наоборот
            ClearTests,    // убрать условия, пусть включает
            CloseGate,     // закрыть ворота
            Complete,      // считать последовательность завершённой
            AsTrue,        // TestGameObjectActivator: как будто условие выполнено (activateGameObject включён, deactivateGameObject выключен)
            AsFalse,       // TestGameObjectActivator: как будто условие не выполнено (наоборот)
            NoPdBool,      // бой не пишет флаг в сейв по окончании
            NoPdBoolNoAfter,
        }

        class Rule
        {
            public string Fight;   // название боя из Bosses.cs; null = любой бой
            public K Kind;
            public string Obj;     // имя объекта
            public bool Part;      // true = имя объекта содержит Obj
            public A Act;
        }

        static Rule R(string fight, K kind, string obj, A act, bool part = false)
        {
            return new Rule { Fight = fight, Kind = kind, Obj = obj, Act = act, Part = part };
        }

        static readonly Rule[] Rules =
        {
            // ---- загрузчики арен ----
            R("Fourth Chorus",                K.Loader, "Boss Golem Loader",    A.Force,  true),
            R("Fourth Chorus",                K.Loader, "Boss Beastfly Loader", A.Remove, true),
            R("Savage Beastfly (Far Fields)", K.Loader, "Boss Beastfly Loader", A.Force,  true),
            R("Savage Beastfly (Far Fields)", K.Loader, "Boss Golem Loader",    A.Remove, true),
            R("Shakra",                       K.Loader, "Mapper Sparring",      A.Force,  true),
            R("Shakra",                       K.Loader, "Boss Scene Loader",    A.Remove, true),
            R("Shakra",                       K.Loader, "Caravan Scene Loader", A.Remove, true),
            R("Moorwing",                     K.Loader, "Mapper Sparring",      A.Remove, true),
            R("Moorwing",                     K.Loader, "Boss Scene Loader",    A.ForceReset, true),
            R("Bell Beast",                   K.Loader, "Boss Additive Loader", A.Force,  true),
            R(null,                           K.Loader, "Bellway Additive Loader", A.Remove, true),
            R(null,                           K.Loader, "Bell Centipede Loader",   A.Remove, true),
            R(null,                           K.Loader, "Rest Golem Loader",       A.Remove, true),
            // DLC, Bay_Island_Basement: арена Plasmalax лежит в отдельной сцене, комната грузит её, пока босс не побеждён
            R("Plasmalax",                    K.Loader, "Boss Scene Loader",       A.Force),
            // DLC, Bay_01: арену первого боя с капитаном догружает «invasion loader», пока нападение не отбито
            R("Captain Blueblood (Bay)",      K.Loader, "invasion loader",         A.Force),
            R(null,                           K.Loader, "Boss Loader",             A.Force,  true),

            // ---- включатели объектов по условиям ----
            R("Lost Garmond",                 K.Activator, "Garmond Black Threaded Scene", A.ClearTests),
            R("Lost Garmond",                 K.Activator, "Pre Garmond",               A.Off),
            R("Broodmother",                  K.Activator, "Broodmother Scene Control", A.SecondChild),
            R("Savage Beastfly (Far Fields)", K.Activator, "Beastfly States",           A.FirstChild),
            R("Gurr the Outcast",             K.Activator, "Boss Scene",                A.Keep),
            R("Plasmified Zango",             K.Activator, "Area_States",               A.SecondChild),
            // DLC: комнаты, которые после победы над боссом показывают другое состояние
            R("Plasmalax",                    K.Activator, "blue_basement_states",      A.AsFalse),   // regular, не collapsed
            R("Captain Blueblood",            K.Activator, "Boss Scene Control",        A.AsTrue),    // Boss Scene, не Return Scene
            R("Captain Blueblood",            K.Activator, "Scene States",              A.AsFalse),   // Storm, не Sink
            R(null,                           K.Activator, "Gnat Corpse Ground",        A.Remove),

            // ---- «бой уже был» ----
            R("Great Conchflies",             K.PersistBool, "Driller A",      A.Keep),
            R("Great Conchflies",             K.PersistBool, "Driller B",      A.Keep),
            R("The Last Judge",               K.PersistBool, "Last Judge",     A.Keep),
            R("Plasmified Zango",             K.PersistBool, "Blue Assistant", A.Keep),
            R("Clover Dancers",               K.PersistBool, "Dancer A",       A.Keep),
            R("Captain Blueblood",            K.PersistBool, "Bay Pirate Cannon", A.Keep, true),   // DLC: пушкари, которых зовёт капитан
            R("Forum Battle",                 K.PersistBool, "Start Range",    A.Keep),            // как в GoP
            R("Forum Battle",                 K.PersistBool, "Song Handmaiden", A.Keep, true),
            R("Forum Battle",                 K.PersistBool, "City Merchant Scavenge Generic", A.Keep, true),
            R(null,                           K.PersistBool, "Battle Scene",   A.Keep),
            R(null,                           K.PersistBool, "Boss Scene",     A.Keep),

            // ---- «выключить, если в сейве true» ----
            R("Fourth Chorus",                K.OffIfTrue, "Lava Rocks",                    A.Keep),
            R("Skull Tyrant",                 K.OffIfTrue, "Skull King",                    A.Keep),
            R("Lace (Cradle)",                K.OffIfTrue, "Lace Return Corpse",            A.Keep),
            R("Lace (Cradle)",                K.OffIfTrue, "Lace Boss2 New",                A.Keep),
            R("Second Sentinel",              K.OffIfTrue, "Boss Scene - To Additive Load", A.Keep),
            R("Voltvyrm",                     K.OffIfTrue, "boss_eggshell",                 A.Keep),
            R("Voltvyrm",                     K.OffIfTrue, "Zap Core Enemy",                A.Keep),
            R("Voltvyrm",                     K.OffIfTrue, "Hunter Fan Outside",            A.Remove),
            R("Palestag",                     K.OffIfTrue, "Cloverstag White Boss",         A.Keep),
            R("Shrine Guardian Seth",         K.OffIfTrue, "Seth",                          A.Keep),
            R("Shrine Guardian Seth",         K.OffIfTrue, "Flower Gate",                   A.Keep),
            // DLC, Bay_Island_Pillars: босс и пять малых чаек выключаются, если в сейве defeatedBayGull
            R("Abersham the Insatiable",      K.OffIfTrue, "Bay Gull Huge",                 A.Keep),
            R("Abersham the Insatiable",      K.OffIfTrue, "Bay Gull Small FlyAway",        A.Keep, true),
            R(null,                           K.OffIfTrue, "Churchkeeper Basement",         A.Remove),
            R(null,                           K.OffIfTrue, "Battle Scene",                  A.Keep),
            R(null,                           K.OffIfTrue, "Boss Scene",                    A.Keep),

            // ---- «выключить, если в сейве false» ----
            R("Great Conchflies",             K.OffIfFalse, "Coral Driller Return Corpse",    A.Off),
            R("Skull Tyrant",                 K.OffIfFalse, "Corpse",                         A.Off),
            R("Skull Tyrant",                 K.OffIfFalse, "Hunter Fan Outside Rummage (1)", A.Off),
            R("Raging Conchfly",              K.OffIfFalse, "Boss Corpse Scene",              A.Off),
            R("Watcher at the Edge",          K.OffIfFalse, "Collectable Item Pickup",        A.Remove),
            R("Disgraced Chef Lugoli",        K.OffIfFalse, "Chef Corpse Prepare Scene",      A.Remove),
            R("Voltvyrm",                     K.OffIfFalse, "Return Aftermath",               A.Remove),
            R("Abersham the Insatiable",      K.OffIfFalse, "Collectable Item Pickup",        A.Remove),   // перо-награда после победы
            // DLC, Bay_Cave_11: то, что комната показывает после победы (остатки медуз, предмет на полу)
            R("Dreadclaw",                    K.OffIfFalse, "Battle Return Scene",            A.Off),
            R("Phantom",                      K.OffIfFalse, "Return Mask",                    A.Remove),

            // ---- «включить, если в сейве false / true» ----
            R("Savage Beastfly (Chapel)",     K.OnIfFalse, "Boss Control", A.On),
            R("Disgraced Chef Lugoli",        K.OnIfFalse, "Battle Scene", A.On),
            R("Savage Beastfly (Chapel)",     K.OnIfTrue,  "Boss Control", A.Off),
            R("Father of the Flame",          K.OnIfTrue,  "Boss Scene",   A.Off),

            // ---- реакции на проверку сейва ----
            R("Sister Splinter",              K.Response, "Boss Scene Parent",      A.Keep),
            R("Garmond & Zaza",               K.Response, "Scene Control",          A.Keep),
            R("Lace (Cradle)",                K.Response, "Boss Scene",             A.Keep),
            R("Lost Garmond",                 K.Response, "Garmond Defeated Scene", A.Remove),
            R("Crawfather",                   K.Response, "grey_lever_gate",        A.CloseGate),
            R("Abersham the Insatiable",      K.Response, "nest_lighting",          A.Keep),

            // ---- прочее ----
            R("Widow",                        K.Sequence, "Bellshrine Sequence Bellhart", A.Complete),
            R("Broodmother",                  K.Battle, "Battle Scene Broodmother", A.NoPdBool),
            R("Disgraced Chef Lugoli",        K.Battle, "Battle Scene",             A.NoPdBool),
            R("Groal the Great",              K.Battle, "Battle Scene",             A.NoPdBool),
            R("Raging Conchfly",              K.Battle, "Battle Scene",             A.NoPdBool),
            R("Crawfather",                   K.Battle, "Battle Scene",             A.NoPdBoolNoAfter),
            // DLC: без этого битва при defeatedKelpPirateCrew в сейве считает себя уже пройденной и не начинается
            R("Dreadclaw",                    K.Battle, "Battle Scene",             A.NoPdBool),
        };

        static int roomRuleLogs;   // сколько строк о правилах уже написано в этом бою

        void InitRooms()
        {
            var h = new Harmony("sova.symphony.rooms");
            PatchRoom(h, typeof(SceneAdditiveLoadConditional), "OnEnable", nameof(LoaderPrefix), true);
            PatchRoom(h, typeof(TestGameObjectActivator), "OnEnable", nameof(ActivatorPrefix), true);
            PatchRoom(h, typeof(PersistentBoolItem), "Awake", nameof(PersistPrefix), true);
            PatchRoom(h, typeof(DeactivateIfPlayerdataTrue), "OnEnable", nameof(OffIfTruePrefix), true);
            PatchRoom(h, typeof(DeactivateIfPlayerdataFalse), "OnEnable", nameof(OffIfFalsePrefix), true);
            PatchRoom(h, typeof(ActivateIfPlayerdataFalse), "Start", nameof(OnIfFalsePrefix), true);
            PatchRoom(h, typeof(ActivateIfPlayerdataTrue), "Start", nameof(OnIfTruePrefix), true);
            PatchRoom(h, typeof(PlayerDataTestResponse), "OnEnable", nameof(ResponsePrefix), true);
            PatchRoom(h, typeof(StateChangeSequence), "CheckCompleteBool", nameof(SequencePrefix), true);
            PatchRoom(h, typeof(BattleScene), "Awake", nameof(BattlePostfix), false);
        }

        void PatchRoom(Harmony h, Type type, string method, string ours, bool prefix)
        {
            try
            {
                var m = AccessTools.Method(type, method);
                if (m == null) { Logger.LogWarning("Rooms: " + type.Name + "." + method + " not found, its rules are off"); return; }
                var hm = new HarmonyMethod(typeof(Plugin), ours);
                if (prefix) h.Patch(m, prefix: hm); else h.Patch(m, postfix: hm);
            }
            catch (Exception e) { Logger.LogWarning("Rooms: " + type.Name + "." + method + " could not be patched: " + e.Message); }
        }

        public static bool LoaderPrefix(SceneAdditiveLoadConditional __instance) { return RoomRule(K.Loader, __instance); }
        public static bool ActivatorPrefix(TestGameObjectActivator __instance) { return RoomRule(K.Activator, __instance); }
        public static bool PersistPrefix(PersistentBoolItem __instance) { return RoomRule(K.PersistBool, __instance); }
        public static bool OffIfTruePrefix(DeactivateIfPlayerdataTrue __instance) { return RoomRule(K.OffIfTrue, __instance); }
        public static bool OffIfFalsePrefix(DeactivateIfPlayerdataFalse __instance) { return RoomRule(K.OffIfFalse, __instance); }
        public static bool OnIfFalsePrefix(ActivateIfPlayerdataFalse __instance) { return RoomRule(K.OnIfFalse, __instance); }
        public static bool OnIfTruePrefix(ActivateIfPlayerdataTrue __instance) { return RoomRule(K.OnIfTrue, __instance); }
        public static bool ResponsePrefix(PlayerDataTestResponse __instance) { return RoomRule(K.Response, __instance); }
        public static void BattlePostfix(BattleScene __instance) { RoomRule(K.Battle, __instance); }

        public static bool SequencePrefix(StateChangeSequence __instance, ref bool __result)
        {
            var r = FindRule(K.Sequence, __instance);
            if (r == null) return true;
            __result = true;
            Note(r, __instance.gameObject);
            return false;
        }

        static Rule FindRule(K kind, Component c)
        {
            if (self == null || self.currentFight == null || c == null) return null;
            var go = c.gameObject;
            if (!IsFightSceneName(go.scene.name)) return null;
            string fight = self.currentFight.Name, n = go.name;
            foreach (var r in Rules)
            {
                if (r.Kind != kind) continue;
                if (r.Fight != null && r.Fight != fight) continue;
                if (r.Part ? n.Contains(r.Obj) : n == r.Obj) return r;
            }
            return null;
        }

        static void Note(Rule r, GameObject go)
        {
            if (roomRuleLogs++ < 40)
                self.Logger.LogInfo("Room rule: " + r.Kind + " '" + go.name + "' -> " + r.Act);
        }

        // Возвращает true, если игра должна выполнить свой обычный код
        static bool RoomRule(K kind, Component c)
        {
            var r = FindRule(kind, c);
            if (r == null) return true;
            var go = c.gameObject;
            try
            {
                Note(r, go);
                switch (r.Act)
                {
                    case A.Keep:
                        UnityEngine.Object.Destroy(c);
                        return false;
                    case A.Off:
                        if (kind == K.OnIfTrue || kind == K.OnIfFalse)
                        {
                            var t = Traverse.Create(c).Field("objectToActivate").GetValue<GameObject>();
                            if (t != null) t.SetActive(false);
                            UnityEngine.Object.Destroy(c);
                        }
                        else go.SetActive(false);
                        return false;
                    case A.On:
                    {
                        var t = Traverse.Create(c).Field("objectToActivate").GetValue<GameObject>();
                        if (t != null) t.SetActive(true);
                        UnityEngine.Object.Destroy(c);
                        return false;
                    }
                    case A.Remove:
                        UnityEngine.Object.Destroy(go);
                        return false;
                    case A.Force:
                        ForceLoader(c);
                        return true;
                    case A.ForceReset:
                    {
                        ForceLoader(c);
                        var f = AccessTools.Field(typeof(SceneAdditiveLoadConditional), "_additiveSceneLoads");
                        if (f != null && f.IsStatic) f.SetValue(null, Activator.CreateInstance(f.FieldType));
                        return true;
                    }
                    case A.SecondChild:
                    case A.FirstChild:
                    {
                        bool first = r.Act == A.FirstChild;
                        var tr = go.transform;
                        if (tr.childCount > 0) tr.GetChild(0).gameObject.SetActive(first);
                        if (tr.childCount > 1) tr.GetChild(1).gameObject.SetActive(!first);
                        UnityEngine.Object.Destroy(c);
                        return false;
                    }
                    case A.AsTrue:
                    case A.AsFalse:
                    {
                        bool v = r.Act == A.AsTrue;
                        var on = Traverse.Create(c).Field("activateGameObject").GetValue<GameObject>();
                        var off = Traverse.Create(c).Field("deactivateGameObject").GetValue<GameObject>();
                        if (on != null) on.SetActive(v);
                        if (off != null) off.SetActive(!v);
                        UnityEngine.Object.Destroy(c);
                        return false;
                    }
                    case A.ClearTests:
                        SetEmpty(c, "questTests");
                        SetEmpty(c, "playerDataTest");
                        return true;
                    case A.CloseGate:
                    {
                        var gate = go.GetComponent<Gate>();
                        if (gate != null) gate.ForceClose();
                        UnityEngine.Object.Destroy(c);
                        return false;
                    }
                    case A.NoPdBool:
                    case A.NoPdBoolNoAfter:
                        Traverse.Create(c).Field("setPDBoolOnEnd").SetValue(null);
                        if (r.Act == A.NoPdBoolNoAfter) Traverse.Create(c).Field("activeAfterBattle").SetValue(null);
                        return true;
                }
            }
            catch (Exception e)
            {
                self.Logger.LogError("Room rule " + r.Kind + " '" + go.name + "' failed: " + e);
            }
            return true;
        }

        // Загрузчик арены грузит её независимо от сейва, заданий и того, через какую дверь вошли
        static void ForceLoader(Component loader)
        {
            SetEmpty(loader, "questTests");
            SetEmpty(loader, "tests");
            SetEmpty(loader, "doorBlackList");
            SetEmpty(loader, "otherLoaderBlacklist");
            var alt = AccessTools.Field(loader.GetType(), "loadAlt");
            if (alt != null) alt.SetValue(loader, false);
        }

        // Поле-условие заменяется пустым: массив нулевой длины или новый пустой объект
        static void SetEmpty(Component c, string field)
        {
            var f = AccessTools.Field(c.GetType(), field);
            if (f == null) { self.Logger.LogWarning("Room rule: " + c.GetType().Name + " has no field " + field); return; }
            var t = f.FieldType;
            f.SetValue(c, t.IsArray ? (object)Array.CreateInstance(t.GetElementType(), 0) : Activator.CreateInstance(t));
        }
    }
}
