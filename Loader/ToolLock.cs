// Symphony of Pharloom: в бою мода снаряжение не меняется.
//
// Инвентарь игры решает, можно ли менять герб и инструменты, методом InventoryItemToolManager.CanChangeEquips:
// можно, если героиня сидит на скамейке или включена поблажка (своя у игры или у другого мода, например Equip Anywhere у DebugMod).
// Пока идёт бой мода, отвечаем «нельзя». В Атриуме и Зале отвечаем «можно» и без скамейки: билд под босса собирается на месте.
// В комнате отдыха (посреди забега) всё по-прежнему: только сидя на скамейке.
using System;
using System.Reflection;
using HarmonyLib;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        void InitToolLock()
        {
            int n = 0;
            try
            {
                var h = new Harmony("sova.symphony.toollock");
                foreach (var m in typeof(InventoryItemToolManager).GetMethods(BindingFlags.Instance | BindingFlags.Public
                    | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != "CanChangeEquips" || m.ReturnType != typeof(bool)) continue;
                    h.Patch(m, postfix: new HarmonyMethod(typeof(Plugin), nameof(NoEquipInFight)) { priority = Priority.Last });
                    // «можно» только у проверки без параметров: вторая сама её зовёт и сначала смотрит, не проклята ли героиня
                    if (m.GetParameters().Length == 0)
                        h.Patch(m, postfix: new HarmonyMethod(typeof(Plugin), nameof(EquipInModRooms)) { priority = Priority.First });
                    n++;
                }
            }
            catch (Exception e) { Logger.LogError("Tools: the lock during fights was not installed: " + e.Message); }
            if (n == 0) Logger.LogWarning("Tools: InventoryItemToolManager.CanChangeEquips not found, tools can be changed during fights");
        }

        internal static bool FreeEquip(bool session, bool inRoom, bool inFight, string scene)
        {
            return session && inRoom && !inFight && (scene == SceneAtrium || scene == SceneHall);
        }

        public static void EquipInModRooms(ref bool __result)
        {
            if (!__result && !ReferenceEquals(self, null) && FreeEquip(session, self.inRoom, self.currentFight != null, self.curScene)) __result = true;
        }

        // Инвентарь закрыт: если билд меняли не на скамейке, игра ещё не разослала «снаряжение сменилось». Без перемен вызов ничего не делает.
        bool equipInventoryWas;

        void EquipCloseTick()
        {
            bool open = InventoryOpen();
            bool closed = equipInventoryWas && !open;
            equipInventoryWas = open;
            if (!closed || !FreeEquip(session, inRoom, currentFight != null, curScene)) return;
            try { ToolItemManager.SendEquippedChangedEvent(false); }
            catch (Exception e) { Logger.LogWarning("Tools: the new build was not announced to the game: " + e.Message); }
        }

        // Postfix, а не prefix: он срабатывает и тогда, когда другой мод уже ответил за игру
        public static void NoEquipInFight(ref bool __result)
        {
            if (__result && !ReferenceEquals(self, null) && self.currentFight != null) __result = false;
        }
    }
}
