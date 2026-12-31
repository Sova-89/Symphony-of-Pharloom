// ============================================================================
//  MaggotWater.cs: личинки не остаются на Хорнет, если комнату сменили, пока она в воде (бой с Гроалом).
//  Вода с личинками (MaggotRegion) включает личинки на экране, запрет на восстановление шёлка
//  и расход шёлка при входе, а выключает только когда героиня вышла из воды сама. Мод уводит её прямо из воды,
//  комната выгружается, и выключить некому: вид личинок остаётся, а шёлк они не едят и лечением не снимаются.
//  Поэтому, когда такая вода выключается вместе с героиней внутри, вызываем её же обычный выход.
//  Только пока мод ведёт игрока; обычная игра не меняется.
// ============================================================================
using System;
using System.Reflection;
using HarmonyLib;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const BindingFlags MaggotOwn = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly FieldInfo maggotHero = typeof(MaggotRegion).GetField("insideHero", MaggotOwn);
        static readonly MethodInfo maggotExit = typeof(MaggotRegion).GetMethod("OnHeroExitedWater", MaggotOwn);

        void InitMaggotWater()
        {
            if (maggotHero == null || maggotExit == null)
            {
                Logger.LogWarning("Maggots: the game's water has changed, maggots may stay on the hero after a fight");
                return;
            }
            GuardFight(new Harmony("sova.symphony.maggots"), typeof(MaggotRegion).GetMethod("OnDisable", MaggotOwn), nameof(MaggotWaterOff), null);
        }

        // Перед MaggotRegion.OnDisable: комната выгружается или вода исчезла
        public static void MaggotWaterOff(MaggotRegion __instance)
        {
            if (!session) return;
            try
            {
                var hero = maggotHero.GetValue(__instance) as HeroController;
                if (hero == null) return;
                maggotExit.Invoke(__instance, new object[] { hero });
                hero.SetIsMaggoted(false);
                if (self != null) self.Logger.LogInfo("Maggots: the hero was in the water when the room went away, taken off");
            }
            catch (Exception e)
            {
                if (self != null) self.Logger.LogWarning("Maggots: not taken off with the water: " + (e.InnerException ?? e).Message);
            }
        }
    }
}
