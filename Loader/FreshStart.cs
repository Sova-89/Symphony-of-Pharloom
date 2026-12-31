// ============================================================================
//  FreshStart.cs: бой из Зала или Атриума начинается с чистого листа.
//  1) Снаряжение, которое игрок поменял в комнатах мода (в том числе другим модом), запоминается как своё:
//     раньше после боя мод возвращал сейв к виду на входе, и полученная техника пропадала.
//  2) Здоровье полное, живокровных масок нет, инструменты заряжены, выпущенные мухи убраны.
//  Между боями пантеона и из комнаты отдыха ничего этого нет.
//  Что менять: NotGear (какие значения сейва снаряжением не считаются).
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        // Части имён значений, которые в комнатах мода меняет сама игра
        static readonly string[] NotGear = {
            "respawn", "health", "silk", "blackThread", "environmentType", "mapZone", "disablePause", "SeenBindPrompt",
            "FisherWalker", "scenes", "Journal", "playTime",
        };

        internal static bool IsNotGear(string name)
        {
            // нынешний шёлк не снаряжение, а катушки, их части и сердца (silkMax, silkSpoolParts, silkRegenMax) — снаряжение
            if (name.StartsWith("silkMax", StringComparison.Ordinal) || name.StartsWith("silkSp", StringComparison.Ordinal)
                || name.StartsWith("silkRegenMax", StringComparison.Ordinal)
                || name.StartsWith("maxHealth", StringComparison.Ordinal)) return false;
            foreach (var part in NotGear)
                if (name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        void FreshStart(PlayerData pd)
        {
            if (!session || pd == null) return;
            try
            {
                var kept = RememberGear(pd);
                if (kept.Count > 0) Logger.LogInfo("Fight: changed in the rooms of the mod and kept: " + string.Join(", ", kept.ToArray()));
            }
            catch (Exception e) { Logger.LogError("Fight: the gear was not remembered: " + e); }
            try
            {
                int blue = pd.healthBlue;
                var lists = new List<string>();
                DeepRestore(pd, lists);
                if (ClearChargesOverride(pd)) lists.Add("tool charges of the memory room");
                if (lists.Contains("Tools") || lists.Contains("ToolLiquids") || lists.Contains("tool charges of the memory room"))
                    ToolItemManager.ReportAllBoundAttackToolsUpdated();
                var hero = HeroController.instance;
                if (hero != null)
                {
                    hero.ClearEffectsInstant();   // мухи и другие помощники; так же игра убирает их сама
                    hero.MaxHealth();             // заодно снимает живокровные маски
                }
                SyncHud("fight start: fresh");
                Logger.LogInfo("Fight: fresh start, health " + pd.health + ", blue masks removed " + blue
                    + (lists.Count > 0 ? "; put back: " + string.Join(", ", lists.ToArray()) : ""));
            }
            catch (Exception e) { Logger.LogError("Fight: the start was not reset: " + e); }
        }

        /// Вносит нынешнее снаряжение в запомненный вид сейва. Возвращает имена изменённых значений.
        internal static List<string> RememberGear(PlayerData pd)
        {
            var kept = new List<string>();
            foreach (var f in new List<FieldInfo>(snapshot.Keys))
            {
                if (IsNotGear(f.Name)) continue;
                var now = f.GetValue(pd);
                if (Equals(now, snapshot[f])) continue;
                snapshot[f] = now;
                kept.Add(f.Name);
            }
            foreach (var d in deep)
            {
                if (d.Kind != 3 || IsNotGear(d.Field.Name)) continue;   // словари «имя -> запись»: инструменты, гербы, предметы
                object holder = d.Field.GetValue(pd);
                var cur = holder == null ? null : d.Inner.GetValue(holder) as IDictionary;
                if (cur == null) continue;
                var old = new Dictionary<object, object>();
                foreach (var e in (List<DictionaryEntry>)d.Copy) old[e.Key] = e.Value;
                var fresh = new List<DictionaryEntry>();
                bool changed = cur.Count != old.Count;
                foreach (DictionaryEntry e in cur)
                {
                    object was, now = e.Value;
                    bool had = old.TryGetValue(e.Key, out was);
                    if (had && now is ToolItemsData.Data)
                    {
                        // потраченное в Зале не запоминаем: заряды вернутся к прежним; пополненное остаётся
                        var t = (ToolItemsData.Data)now;
                        t.AmountLeft = Math.Max(t.AmountLeft, ((ToolItemsData.Data)was).AmountLeft);
                        now = t;
                    }
                    if (!had || !Equals(was, now)) changed = true;
                    fresh.Add(new DictionaryEntry(e.Key, now));
                }
                if (!changed) continue;
                d.Copy = fresh;
                kept.Add(d.Field.Name);
            }
            return kept;
        }
    }
}
