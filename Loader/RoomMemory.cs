// RoomMemory.cs: память комнаты босса. Часть защиты сейва (вместе с Session.cs).
//
// Игра хранит состояние объектов комнат («бой уже был», «рычаг нажат», «ворота открыты») в SceneData:
// комната -> объект -> значение. На время боя записи комнаты босса вынимаются и откладываются, комната получает
// их копию. После боя всё, что комната успела записать, выбрасывается, а отложенное возвращается на место.
// Так бой у статуи не меняет настоящую комнату босса: убитый в сейве остаётся убитым, живой живым.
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
        class RoomMem { public string Coll; public string Key; public object Orig; }
        static readonly List<RoomMem> roomMem = new List<RoomMem>();
        static string roomMemScene, roomMemBase;  // для какой комнаты отложена память
        static string dropWritesScene;            // объекты этой комнаты сейчас не пишут своё состояние в сейв
        static string dropWritesAlso;             // и объекты этой тоже: комната прошлого боя пантеона, пока она не выгружена (Pantheon.cs)
        static readonly string[] RoomColls = { "persistentBools", "persistentInts" };

        void InitRoomMemory(Harmony h, List<string> done)
        {
            foreach (var type in new[] { typeof(PersistentBoolItem), typeof(PersistentIntItem) })
            {
                try
                {
                    var m = AccessTools.Method(type, "SaveValue");
                    if (m == null) { Logger.LogWarning("Room memory: " + type.Name + ".SaveValue not found"); continue; }
                    h.Patch(m, prefix: new HarmonyMethod(typeof(Plugin), nameof(NoItemSavePrefix)));
                    done.Add(type.Name + ".SaveValue");
                }
                catch (Exception e) { Logger.LogWarning("Room memory: could not guard " + type.Name + ".SaveValue: " + e.Message); }
            }
        }

        static IDictionary ScenesOf(SceneData sd, string coll)
        {
            var cf = FieldUp(typeof(SceneData), coll);
            var c = cf != null ? cf.GetValue(sd) : null;
            if (c == null) return null;
            var sf = FieldUp(c.GetType(), "scenes");
            return sf != null ? sf.GetValue(c) as IDictionary : null;
        }

        // Поле по имени в самом классе или в любом из его предков (закрытые поля предков иначе не видны)
        static FieldInfo FieldUp(Type t, string name)
        {
            for (; t != null; t = t.BaseType)
            {
                var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f != null) return f;
            }
            return null;
        }

        static bool IsRoomKey(string k)
        {
            return k != null && roomMemScene != null && (k == roomMemScene || k == roomMemBase || k.StartsWith(roomMemScene + "_"));
        }

        // Бои, где комната не видит прошлых записей совсем, как будто героиня пришла впервые. Raging Conchfly: если
        // в сейве есть записи комнаты, босс не выходит; без записей и с непобеждённым боссом бой идёт. Coral Tower Battle:
        // арены запоминают, что пройдены, а нам нужны все четыре заново.
        static readonly HashSet<string> EmptyRoom = new HashSet<string> { "Raging Conchfly", "Coral Tower Battle" };

        // Перед боем: откладываем записи комнаты босса, комнате оставляем копию
        void RoomMemoryTake(Fight f)
        {
            RoomMemoryGiveBack("a new fight starts");
            dropWritesScene = f.Scene;
            try
            {
                var sd = SceneData.instance;
                if (sd == null) { Logger.LogWarning("Room memory: no scene data, left as it is"); return; }
                roomMemScene = f.Scene;
                roomMemBase = GameManager.GetBaseSceneName(f.Scene);
                int items = 0;
                foreach (var coll in RoomColls)
                {
                    var scenes = ScenesOf(sd, coll);
                    if (scenes == null) { Logger.LogWarning("Room memory: " + coll + " not found, left as it is"); continue; }
                    var keys = new List<string>();
                    foreach (var k in scenes.Keys) if (IsRoomKey(k as string)) keys.Add((string)k);
                    foreach (var k in keys)
                    {
                        var orig = scenes[k];
                        roomMem.Add(new RoomMem { Coll = coll, Key = k, Orig = orig });
                        scenes.Remove(k);
                        var d = orig as IDictionary;
                        if (d == null) continue;
                        items += d.Count;
                        if (EmptyRoom.Contains(f.Name)) continue;
                        scenes[k] = CloneRoom(d);
                    }
                }
                Logger.LogInfo("Room memory: " + items + " saved states of " + roomMemBase + " put aside, the room sees " + (EmptyRoom.Contains(f.Name) ? "none of them" : "a copy"));
            }
            catch (Exception e) { Logger.LogError("Room memory: could not put aside: " + e); }
        }

        // Копия записей одной комнаты: и словарь, и сами записи новые (игра меняет записи на месте)
        static IDictionary CloneRoom(IDictionary orig)
        {
            var copy = (IDictionary)Activator.CreateInstance(orig.GetType());
            var clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (DictionaryEntry e in orig) copy[e.Key] = e.Value == null ? null : clone.Invoke(e.Value, null);
            return copy;
        }

        // После боя: выбрасываем записанное комнатой, возвращаем отложенное
        void RoomMemoryGiveBack(string why)
        {
            if (roomMemScene == null) return;
            try
            {
                var sd = SceneData.instance;
                int dropped = 0, back = 0;
                if (sd != null)
                {
                    foreach (var coll in RoomColls)
                    {
                        var scenes = ScenesOf(sd, coll);
                        if (scenes == null) continue;
                        var keys = new List<string>();
                        foreach (var k in scenes.Keys) if (IsRoomKey(k as string)) keys.Add((string)k);
                        foreach (var k in keys)
                        {
                            var d = scenes[k] as IDictionary;
                            if (d != null) dropped += d.Count;
                            scenes.Remove(k);
                        }
                        foreach (var m in roomMem)
                        {
                            if (m.Coll != coll) continue;
                            scenes[m.Key] = m.Orig;
                            var d = m.Orig as IDictionary;
                            if (d != null) back += d.Count;
                        }
                    }
                }
                Logger.LogInfo("Room memory: " + back + " saved states of " + roomMemBase + " put back, " + dropped
                    + " states of the fight copy dropped (" + why + ")");
            }
            catch (Exception e) { Logger.LogError("Room memory: could not put back: " + e); }
            roomMem.Clear();
            roomMemScene = null; roomMemBase = null;
        }

        // Комната scene (или её дополнительная сцена) сейчас под запретом записи: это комната боя a или комната прошлого боя b
        internal static bool DropsWrites(string scene, string a, string b)
        {
            if (scene == null) return false;
            if (a != null && (scene == a || scene.StartsWith(a + "_"))) return true;
            if (b != null && (scene == b || scene.StartsWith(b + "_"))) return true;
            return false;
        }

        // Объект комнаты хочет записать своё состояние в сейв. Объектам комнаты боя не даём: с начала боя и до тех пор,
        // пока игрок снова не окажется в настоящей комнате (иначе бой у статуи отметил бы комнату босса как пройденную).
        public static bool NoItemSavePrefix(MonoBehaviour __instance)
        {
            try
            {
                if ((dropWritesScene == null && dropWritesAlso == null) || __instance == null) return true;
                string n = __instance.gameObject.scene.name;
                if (n == null) return true;
                return !DropsWrites(n, dropWritesScene, dropWritesAlso);
            }
            catch { return true; }
        }
    }
}
