// ============================================================================
//  HazardLeft.cs: гибель от воды, шипов или лавы не уезжает вместе с Хорнет в следующую комнату.
//  Без этого: гибель в бурной воде у второго капитана (Radiant, один удар смертелен), в Зале Хорнет
//  проваливалась сквозь платформы и не слушалась.
//  Игра на время такой гибели ставит cState.hazardDeath (через 3 секунды это отбирает управление) и у бурной воды
//  выключает героине столкновения с землёй, а возвращает всё своей корутиной через 1,8 секунды.
//  Мод уводит героиню раньше, смена комнаты корутину обрывает, и вернуть некому. Возвращаем сами.
// ============================================================================
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const int GroundLayerBit = 1 << 8;   // слой земли: его игра исключает у героини в бурной воде (HeroWaterController.SwimBegin)
        static readonly FieldInfo hazardRoutine = typeof(HeroController).GetField("hazardRespawnRoutine", BindingFlags.Instance | BindingFlags.NonPublic);

        internal static int WithGround(int excluded) { return excluded & ~GroundLayerBit; }

        // Зовётся перед каждым переходом мода (FreeHero) и ещё раз, когда героиня уже стоит в новой комнате.
        // Если гибели не было, ничего не делает.
        internal static void ClearHazard(string when)
        {
            var hero = HeroController.SilentInstance;
            if (hero == null) return;
            try
            {
                var col = hero.GetComponent<Collider2D>();
                bool noGround = col != null && WithGround(col.excludeLayers) != (int)col.excludeLayers;
                if (!noGround && !hero.cState.hazardDeath) return;

                var water = hero.GetComponent<HeroWaterController>();
                if (water != null) water.ExitWaterRegionIfInside();   // останавливает корутину бурной воды, иначе она затемнит экран
                var routine = hazardRoutine == null ? null : hazardRoutine.GetValue(hero) as Coroutine;
                if (routine != null)
                {
                    hero.StopCoroutine(routine);   // иначе игра перенесла бы героиню на место из прошлой комнаты
                    hazardRoutine.SetValue(hero, null);
                }
                if (col != null) col.excludeLayers = WithGround(col.excludeLayers);
                hero.HazardRespawnReset();         // возврат игры: признак гибели, слой, картинка, область урона
                hero.cState.hazardRespawning = false;
                hero.AffectedByGravity(true);
                hero.RegainControl();
                if (self != null) self.Logger.LogInfo("Hazard: the hero left in the middle of a hazard death, set free (" + when + (noGround ? ", the floor was off" : "") + ")");
            }
            catch (Exception e)
            {
                if (self != null) self.Logger.LogError("Hazard: the hero was not set free (" + when + "): " + e);
            }
        }

        // Выход клавишей: если Хорнет как раз упала в воду или на шипы, сначала игра вернёт её (не дольше 4 секунд)
        IEnumerator QuitAfterHazard()
        {
            yield return StartCoroutine(HazardEnds());   // AfterDeath.cs
            yield return StartCoroutine(ReturnToHall(0f));
        }
    }
}
