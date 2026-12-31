// ============================================================================
//  CogFlies.cs: уже выпущенные мушки (Cogwork Flier, в коде игры ClockworkHatchling) летят за героиней в следующий бой пантеона.
//  Сама игра переносит их через смену комнаты (DontDestroyOnLoad). Убирал их мод: между боями он снимает с героини эффекты
//  комнаты (AfterFightCleanup -> ClearEffectsLite), а по этому же событию CLEAR EFFECTS пропадают и мушки.
//  Пока мод идёт из боя в бой, мушки это событие не слушают. Комната отдыха, конец забега и новый бой из Зала убирают их как раньше.
//  Кто включает: NextInSequence (Pantheon.cs); выключают Arrive и ReturnToHall (Fights.cs).
// ============================================================================
using System;
using HarmonyLib;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        internal static bool keepFlies;

        void InitCogFlies()
        {
            var h = new Harmony("sova.symphony.cogflies");
            int n = 0;
            // ClearEffects() зовёт сама заготовка мушки, ClearEffectInstant() — выход из комнаты-воспоминания.
            // ClearEffects(bool) не трогаем: он убирает мушек, когда инструмент снят.
            foreach (var m in new[] { AccessTools.Method(typeof(ClockworkHatchling), "ClearEffects", Type.EmptyTypes),
                                      AccessTools.Method(typeof(ClockworkHatchling), "ClearEffectInstant") })
            {
                if (m == null) continue;
                try { h.Patch(m, prefix: new HarmonyMethod(typeof(Plugin), nameof(KeepFliesPrefix))); n++; }
                catch (Exception e) { Logger.LogWarning("Pantheon: " + m.Name + " of the cogflies was not changed: " + e.Message); }
            }
            if (n < 2) Logger.LogWarning("Pantheon: the cogflies may not carry over to the next fight (" + n + " of 2 methods found)");
        }

        public static bool KeepFliesPrefix() { return !keepFlies; }

        static int FliesOut()
        {
            return UnityEngine.Object.FindObjectsByType<ClockworkHatchling>(FindObjectsSortMode.None).Length;
        }

        // Героиня на месте: мушки снова обычные
        void KeepFliesEnd()
        {
            if (!keepFlies) return;
            keepFlies = false;
            int n = FliesOut();
            if (n > 0) Logger.LogInfo("Pantheon: cogflies came along to the next fight: " + n);
        }
    }
}
