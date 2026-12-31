// Session.cs: защита сейва. «Сессия» = время от входа в мод по «[» до выхода из него.
// Пока идёт сессия:
//   1) игра не пишет сейв на диск (сохранения перехватываются);
//   2) комнаты не запоминают, что в них изменилось (SceneData.SaveMyState и память комнаты боя, см. RoomMemory.cs);
//   3) значения сейва запоминаются на входе и возвращаются после каждого боя и при выходе:
//      простые (флаги, числа, строки) и составные (инструменты и их заряды, задания, журнал охотника, предметы,
//      посещённые комнаты). Так победа над боссом через статую не попадает в настоящий сейв.
// Что НЕ возвращается: достижения Steam, время игры и составные значения из строки «not covered» в логе.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        static bool session;
        static int savesBlocked;
        static readonly Dictionary<FieldInfo, object> snapshot = new Dictionary<FieldInfo, object>();

        // Составное значение сейва: массив (0), список (1), набор строк (2), объект со словарём «имя -> запись» внутри (3),
        // либо список, которого на входе не было (-1)
        class Deep { public FieldInfo Field; public FieldInfo Inner; public int Kind; public object Copy; }
        static readonly List<Deep> deep = new List<Deep>();

        static readonly HashSet<string> SaveNames = new HashSet<string>
        {
            "SaveGame", "SaveGameWithAutoSave", "QueueSaveGame", "QueueAutoSave",
            "DoQueuedSaveGame", "CreateRestorePoint", "DoSaveRestorePoint",
        };

        void InitSession()
        {
            var h = new Harmony("sova.symphony.session");
            var done = new List<string>();
            foreach (var m in AccessTools.GetDeclaredMethods(typeof(GameManager)))
            {
                if (!SaveNames.Contains(m.Name) || m.ReturnType != typeof(void) || m.IsAbstract || m.IsGenericMethodDefinition) continue;
                try
                {
                    h.Patch(m, prefix: new HarmonyMethod(typeof(Plugin), nameof(SavePrefix)));
                    done.Add(m.Name + "(" + m.GetParameters().Length + ")");
                }
                catch (Exception e) { Logger.LogWarning("Session: could not guard " + m.Name + ": " + e.Message); }
            }
            foreach (var m in AccessTools.GetDeclaredMethods(typeof(SceneData)))
            {
                if (m.Name != "SaveMyState" || m.ReturnType != typeof(void) || m.IsGenericMethodDefinition) continue;
                try
                {
                    h.Patch(m, prefix: new HarmonyMethod(typeof(Plugin), nameof(NoSceneMemory)));
                    done.Add("SceneData.SaveMyState(" + m.GetParameters().Length + ")");
                }
                catch (Exception e) { Logger.LogWarning("Session: could not guard SceneData.SaveMyState: " + e.Message); }
            }
            InitRoomMemory(h, done);     // объекты комнаты боя не пишут своё состояние в сейв (RoomMemory.cs)
            saveGuardOk = done.Exists(s => s.StartsWith("SaveGame("));
            if (saveGuardOk) Logger.LogInfo("Session: save guard installed on " + string.Join(", ", done));
            else Logger.LogError("Session: GameManager.SaveGame was not found, the save is NOT protected. Guarded only: " + string.Join(", ", done));
        }

        static bool saveGuardOk;
        static int savesLet;

        // Игра хочет сохраниться. В сессии не даём, но отвечаем ей «готово», чтобы она не ждала.
        public static bool SavePrefix(MethodBase __originalMethod, object[] __args)
        {
            if (!session) return true;
            if (SaveAllowedInMod())
            {
                // Атриум и Зал — настоящие комнаты: на скамейке игра сохраняется (SceneHost.cs)
                if (self != null && savesLet++ < 20) self.Logger.LogInfo("Session: save let through in " + self.curScene + " (GameManager." + __originalMethod.Name + ")");
                if (self != null) self.KeepBenchRespawn();
                return true;
            }
            savesBlocked++;
            if (savesBlocked <= 20 && self != null)
                self.Logger.LogInfo("Session: save blocked (GameManager." + __originalMethod.Name + ")");
            if (__args != null)
                foreach (var a in __args)
                {
                    try
                    {
                        if (a is Action<bool> withResult) withResult(true);
                        else if (a is Action plain) plain();
                    }
                    catch (Exception e)
                    {
                        if (self != null) self.Logger.LogWarning("Session: save callback failed: " + e.Message);
                    }
                }
            return false;
        }

        // Комната хочет записать своё состояние в память сейва. В сессии не даём.
        public static bool NoSceneMemory()
        {
            return !session;
        }

        // Вход в мод: запоминаем простые значения сейва
        void BeginSession()
        {
            if (session) return;
            var pd = PlayerData.instance;
            if (pd == null) return;
            snapshot.Clear();
            foreach (var f in typeof(PlayerData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (!InSnapshot(f)) continue;
                try { snapshot[f] = f.GetValue(pd); } catch { }
            }
            var skipped = DeepRemember(pd);
            BuildBegin(pd);     // своё снаряжение игрока, пока в моде надет билд мода (BuildMemory.cs)
            session = true;
            savesBlocked = 0;
            Logger.LogInfo("Session: started, " + snapshot.Count + " save values and " + deep.Count + " lists remembered"
                + (skipped.Count > 0 ? ", not covered: " + string.Join(", ", skipped) : "") + (saveGuardOk ? "" : " (SAVE GUARD IS OFF)"));
        }

        // Значение «простое»: его копия не зависит от оригинала
        static bool Plain(Type t, int depth = 0)
        {
            if (t.IsPrimitive || t.IsEnum || t == typeof(string)) return true;
            if (!t.IsValueType || depth > 3) return false;
            foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (!Plain(f.FieldType, depth + 1)) return false;
            return true;
        }

        // Дополнительные слоты инструментов слева от герба. Как и слоты самого герба (ToolEquips), после боя их не возвращаем.
        // До 0.0.85 мод возвращал их к виду на входе: надетое на скамейке снималось после первого же боя. Лог 0.0.84:
        // «Session: … (between the fights of the pantheon) … lists put back: …, ExtraToolEquips».
        const string ExtraSlotsField = "ExtraToolEquips";

        // Запоминаем составные значения сейва. Возвращает имена тех, что запомнить не получилось.
        List<string> DeepRemember(PlayerData pd)
        {
            deep.Clear();
            var skipped = new List<string>();
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var f in typeof(PlayerData).GetFields(all))
            {
                if (f.IsLiteral || f.IsInitOnly || f.IsNotSerialized) continue;
                if (f.Name == ExtraSlotsField) continue;     // дополнительные слоты остаются такими, какими их сделал игрок
                var t = f.FieldType;
                if (t.IsValueType || t == typeof(string)) continue;     // простые значения уже в snapshot
                try
                {
                    object v = f.GetValue(pd);
                    if (v == null)
                    {
                        // списка на входе не было: если игра заведёт его во время боя, после боя его снова не будет
                        if (t.IsArray || typeof(IList).IsAssignableFrom(t) || t == typeof(HashSet<string>)) deep.Add(new Deep { Field = f, Kind = -1 });
                        continue;
                    }
                    var arr = v as Array;
                    if (arr != null)
                    {
                        if (Plain(t.GetElementType())) deep.Add(new Deep { Field = f, Kind = 0, Copy = arr.Clone() });
                        else skipped.Add(f.Name);
                        continue;
                    }
                    var set = v as HashSet<string>;
                    if (set != null) { deep.Add(new Deep { Field = f, Kind = 2, Copy = new List<string>(set) }); continue; }
                    var list = v as IList;
                    if (list != null)
                    {
                        if (t.IsGenericType && Plain(t.GetGenericArguments()[0])) deep.Add(new Deep { Field = f, Kind = 1, Copy = new ArrayList(list) });
                        else skipped.Add(f.Name);
                        continue;
                    }
                    bool found = false;
                    for (var bt = v.GetType(); bt != null && bt != typeof(object); bt = bt.BaseType)
                        foreach (var inner in bt.GetFields(all | BindingFlags.DeclaredOnly))
                        {
                            var ft = inner.FieldType;
                            if (!ft.IsGenericType) continue;
                            var ga = ft.GetGenericArguments();
                            if (ga.Length != 2 || ga[0] != typeof(string) || !Plain(ga[1])) continue;
                            var d = inner.GetValue(v) as IDictionary;
                            if (d == null) continue;
                            var copy = new List<DictionaryEntry>();
                            foreach (DictionaryEntry e in d) copy.Add(e);
                            deep.Add(new Deep { Field = f, Inner = inner, Kind = 3, Copy = copy });
                            found = true;
                        }
                    if (!found) skipped.Add(f.Name);
                }
                catch (Exception e) { skipped.Add(f.Name + " (" + e.GetType().Name + ")"); }
            }
            return skipped;
        }

        // Возвращаем составные значения на место (сами объекты те же, меняется только содержимое)
        void DeepRestore(PlayerData pd, List<string> changed)
        {
            foreach (var d in deep)
            {
                try
                {
                    object v = d.Field.GetValue(pd);
                    if (v == null) continue;
                    bool same = true;
                    if (d.Kind == -1) { d.Field.SetValue(pd, null); same = false; }
                    else if (d.Kind == 0)
                    {
                        var cur = (Array)v; var copy = (Array)d.Copy;
                        if (cur.Length != copy.Length) { d.Field.SetValue(pd, copy.Clone()); same = false; }
                        else
                            for (int i = 0; i < copy.Length; i++)
                                if (!Equals(cur.GetValue(i), copy.GetValue(i))) { cur.SetValue(copy.GetValue(i), i); same = false; }
                    }
                    else if (d.Kind == 1)
                    {
                        var cur = (IList)v; var copy = (ArrayList)d.Copy;
                        same = cur.Count == copy.Count;
                        for (int i = 0; same && i < copy.Count; i++) same = Equals(cur[i], copy[i]);
                        if (!same) { cur.Clear(); foreach (var x in copy) cur.Add(x); }
                    }
                    else if (d.Kind == 2)
                    {
                        var cur = (HashSet<string>)v; var copy = (List<string>)d.Copy;
                        same = cur.Count == copy.Count && cur.IsSupersetOf(copy);
                        if (!same) { cur.Clear(); cur.UnionWith(copy); }
                    }
                    else
                    {
                        var cur = d.Inner.GetValue(v) as IDictionary;
                        if (cur == null) continue;
                        var copy = (List<DictionaryEntry>)d.Copy;
                        same = cur.Count == copy.Count;
                        if (same)
                            foreach (var e in copy)
                                if (!cur.Contains(e.Key) || !Equals(cur[e.Key], e.Value)) { same = false; break; }
                        if (!same) { cur.Clear(); foreach (var e in copy) cur[e.Key] = e.Value; }
                    }
                    if (!same) changed.Add(d.Field.Name);
                }
                catch (Exception e) { Logger.LogWarning("Session: " + d.Field.Name + " could not be put back: " + e.Message); }
            }
        }

        // Какие простые значения сейва запоминаем и возвращаем.
        // previousDarkness не трогаем: это рабочая запись игры «какая темнота сейчас на экране» (её ведёт FSM виньетки героя).
        // Если вернуть ей старое значение перед загрузкой комнаты, игра решит, что темнота не менялась,
        // и после тёмной комнаты боя (Slab_16b, уровень темноты 2) экран останется чёрным.
        static bool InSnapshot(FieldInfo f)
        {
            // isInvincible тоже рабочая запись игры, а не сейв: игра ставит её на время смены комнаты и снимает, когда героиня
            // вошла. 0.0.63: в комнате отдыха пантеона героиня ходила по дну лужи. Лог: «Session: … put back
            // (after the fight): … isInvincible …», затем «Spa: the hero is in the pool but does not swim (… invincible True)».
            // Слепок сейва снят в момент, когда героиня была неуязвима (вход в комнату), и после каждого боя мод возвращал ей
            // неуязвимость; а неуязвимую героиню игра в воду не пускает (HeroWaterController). В проверке по клавише «\»
            // слепок не возвращается, поэтому там она плавала.
            // atBench — «героиня сидит на скамейке», тоже рабочая запись. Если вернуть true, игра после боя считает, что героиня сидит.
            if (f.IsLiteral || f.IsInitOnly || f.Name == "playTime" || f.Name == "previousDarkness" || f.Name == "isInvincible"
                || f.Name == "atBench") return false;
            var t = f.FieldType;
            return t.IsValueType || t == typeof(string);
        }

        // В комнате-воспоминании (Nyleth, Khann, Karmelita, Clover Dancers, Palestag) игра ведёт заряды инструментов отдельно от сейва
        // (PlayerData.toolAmountsOverride) и сбрасывает их на выходе, если HasStoredMemoryState ещё true. Мод возвращает этот флаг
        // раньше, поэтому отдельные заряды оставались и после боя, и возвращённых зарядов из сейва игра не видела. Сбрасываем сами.
        static readonly FieldInfo fChargesOverride = typeof(PlayerData).GetField("toolAmountsOverride", AnyInst);

        internal static bool ClearChargesOverride(PlayerData pd)
        {
            if (fChargesOverride == null || fChargesOverride.GetValue(pd) == null) return false;
            try { pd.ClearToolAmountsOverride(); }
            catch (Exception e) { if (logSource != null) logSource.LogWarning("Session: tool charges of the memory room were not dropped: " + e.Message); }
            return fChargesOverride.GetValue(pd) == null;
        }

        // Возвращаем запомненные значения (после боя и при выходе из мода)
        void RestoreSnapshot(string why)
        {
            if (!session) return;
            var pd = PlayerData.instance;
            if (pd == null) return;
            var changed = new List<string>();
            foreach (var kv in snapshot)
            {
                try
                {
                    var now = kv.Key.GetValue(pd);
                    if (Equals(now, kv.Value)) continue;
                    kv.Key.SetValue(pd, kv.Value);
                    changed.Add(kv.Key.Name);
                }
                catch (Exception e) { Logger.LogWarning("Session: " + kv.Key.Name + " could not be put back: " + e.Message); }
            }
            string list = changed.Count <= 25 ? string.Join(", ", changed)
                : string.Join(", ", changed.GetRange(0, 25)) + ", …";
            var lists = new List<string>();
            DeepRestore(pd, lists);
            if (ClearChargesOverride(pd)) lists.Add("tool charges of the memory room");
            Logger.LogInfo("Session: " + changed.Count + " save values put back (" + why + ")" + (changed.Count > 0 ? ": " + list : "")
                + (lists.Count > 0 ? "; lists put back: " + string.Join(", ", lists) : ""));
            // игра держит у себя готовые ответы по заданиям и инструментам: говорим ей, что они устарели
            try
            {
                if (lists.Contains("QuestCompletionData")) QuestManager.IncrementVersion();
                if (lists.Contains("Tools") || lists.Contains("ToolLiquids") || lists.Contains("tool charges of the memory room")) ToolItemManager.ReportAllBoundAttackToolsUpdated();
            }
            catch (Exception e) { Logger.LogWarning("Session: refresh after putting lists back failed: " + e.Message); }
            if (changed.Contains("CurrentCrestID")) CrestPutBack(pd);
            RoomMemoryGiveBack(why);     // память комнаты боя (RoomMemory.cs)
            // Экранные счётчики могли разойтись с сейвом: лечим и наполняем шёлк, это их обновляет
            var hero = HeroController.instance;
            if (hero != null)
            {
                try { hero.MaxHealth(); } catch (Exception e) { Logger.LogWarning("Session: MaxHealth failed: " + e.Message); }
                try { hero.RefillSilkToMaxSilent(); } catch (Exception e) { Logger.LogWarning("Session: silk refill failed: " + e.Message); }
            }
        }

        // Крест возвращён простой записью в сейв, а игра держит у себя, какие инструменты и крест надеты: просим её пересчитать,
        // иначе героиня дерётся со старым крестом, а в инвентаре уже новый.
        void CrestPutBack(PlayerData pd)
        {
            string was = pd.CurrentCrestID;
            try
            {
                // SetEquippedCrest ничего не делает, если крест уже записан, поэтому на миг стираем запись; прежний крест не трогаем
                string prev = pd.PreviousCrestID; bool temp = pd.IsCurrentCrestTemp;
                pd.CurrentCrestID = "";
                try { ToolItemManager.SetEquippedCrest(was); }
                finally { pd.CurrentCrestID = was; pd.PreviousCrestID = prev; pd.IsCurrentCrestTemp = temp; }
                ToolItemManager.SendEquippedChangedEvent(true);
            }
            catch (Exception e) { Logger.LogWarning("Session: the game was not told about the crest: " + e.Message); }
            Logger.LogInfo("Session: the crest was changed during the fight and is back to " + was);
        }

        void LogCrest(string where)
        {
            var pd = PlayerData.instance;
            if (pd != null) Logger.LogInfo("Session: crest " + pd.CurrentCrestID + " " + where);
        }

        // Села на скамейку в Атриуме или Зале: это теперь её точка возрождения, как у любой скамейки игры.
        // Запоминаем её в «сейве на входе», иначе возврат сейва после боя вернул бы прежнюю скамейку.
        void KeepBenchRespawn()
        {
            var pd = PlayerData.instance;
            if (pd == null || !IsOwnScene(pd.respawnScene)) return;
            int n = 0;
            foreach (var f in new List<FieldInfo>(snapshot.Keys))
                if (f.Name == "respawnScene" || f.Name == "respawnMarkerName" || f.Name == "respawnType" || f.Name == "respawnFacingRight" || f.Name == "mapZone" || f.Name == "extraRestZone")
                {
                    try { var v = f.GetValue(pd); if (!Equals(v, snapshot[f])) { snapshot[f] = v; n++; } } catch { }
                }
            if (n > 0) Logger.LogInfo("Session: the bench in " + pd.respawnScene + " is now the respawn point (" + pd.respawnMarkerName + ")");
        }

        void EndSession(string why)
        {
            DropRun(why);       // и забег симфонии, даже если сессия уже закрыта (Pantheon.cs)
            if (!session) return;
            BuildEnd(why);      // своё снаряжение обратно (BuildMemory.cs); до snapshot и deep.Clear()
            sessionFromLoad = false;
            if (why == "main menu" || why == "quit to menu" || why == "hero vanished") MarkResume(why, SlotNow());   // Resume.cs
            session = false;
            snapshot.Clear();
            deep.Clear();
            RoomMemoryGiveBack("session ended: " + why);
            dropWritesScene = null;
            dropWritesAlso = null;
            Logger.LogInfo("Session: ended (" + why + "), saves blocked: " + savesBlocked);
        }
    }
}
