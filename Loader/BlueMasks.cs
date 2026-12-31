// ============================================================================
//  BlueMasks.cs: живокровь (синие маски) при переходе в следующий бой симфонии и в комнату отдыха.
//  Между боями мод возвращает сейв, а это полное лечение (HeroController.MaxHealth). По нему игра шлёт HERO HEALED FULL,
//  и каждая синяя маска на экране лопается. Число healthBlue мод потом возвращал, а самих масок на экране уже не было.
//  Теперь число набирает сама игра: автомат «Blue Health Control» строки здоровья за каждую маску из очереди
//  прибавляет единицу к healthBlue и рисует маску. Фиолетовые (отравленные) остаются фиолетовыми.
// ============================================================================
using System;
using System.Collections;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        int blueSync;       // номер последнего возврата: прежний, если он ещё идёт, прекращается
        int bluePoison;     // сколько синих масок были отравлены в конце боя

        // Зовётся до RestoreSnapshot: после полного лечения игра этого уже не помнит
        void RememberPoison()
        {
            try { var hero = HeroController.instance; bluePoison = hero != null ? Mathf.Max(0, hero.PoisonHealthCount) : 0; }
            catch (Exception) { bluePoison = 0; }
        }

        // Зовётся после SyncHud вместо простой записи числа
        void CarryBlue(int blue)
        {
            blueSync++;
            var pd = PlayerData.instance;
            if (pd == null || blue <= 0) return;
            PlayMakerFSM row = BlueRow();
            if (row == null)
            {
                pd.healthBlue = blue;   // как раньше: масок не видно, но защита есть
                Logger.LogWarning("Blue masks: the health row of the HUD was not found, " + blue + " kept without a picture");
                return;
            }
            StartCoroutine(BlueBack(row, blue, Mathf.Min(blue, bluePoison), blueSync));
        }

        static PlayMakerFSM BlueRow()
        {
            var cams = GameCameras.instance;
            var hud = cams != null ? cams.hudCanvasSlideOut : null;
            var health = hud != null ? hud.transform.Find("Health") : null;
            if (health == null || !health.gameObject.activeInHierarchy) return null;
            foreach (var fsm in health.GetComponents<PlayMakerFSM>())
                if (fsm.FsmName == "Blue Health Control") return fsm;
            return null;
        }

        static bool BlueRowReady(PlayMakerFSM row) { return row != null && row.Fsm.ActiveStateName == "Idle"; }

        IEnumerator BlueBack(PlayMakerFSM row, int blue, int poison, int sync)
        {
            var gm = GameManager.instance;
            var pd = PlayerData.instance;
            // старые маски лопаются 0,2–0,3 с; пока они есть, новые встали бы правее своего места
            float until = Time.unscaledTime + 1.5f;
            while (Time.unscaledTime < until && (BlueHealth.ActiveCount > 0 || !BlueRowReady(row))) yield return null;
            if (sync != blueSync || gm == null || pd == null) yield break;
            pd.healthBlue = 0;
            gm.QueuedBlueHealth = 0;
            for (int i = 0; i < poison; i++)
            {
                until = Time.unscaledTime + 1f;
                while (Time.unscaledTime < until && !BlueRowReady(row)) yield return null;
                if (sync != blueSync) yield break;
                if (BlueRowReady(row)) row.SendEvent("ADD PURPLE HEALTH");
                yield return null;
            }
            until = Time.unscaledTime + 1f;
            while (Time.unscaledTime < until && !BlueRowReady(row)) yield return null;
            if (sync != blueSync) yield break;
            if (blue > poison && BlueRowReady(row))
            {
                gm.QueuedBlueHealth = blue - poison;
                row.SendEvent("ADD QUEUED BLUE HEALTH");
            }
            until = Time.unscaledTime + 2f;
            while (Time.unscaledTime < until && (gm.QueuedBlueHealth > 0 || !BlueRowReady(row))) yield return null;
            if (sync != blueSync) yield break;
            // очередь не разобрана (строка здоровья занята): число важнее картинки
            if (gm.QueuedBlueHealth > 0 || !BlueRowReady(row)) { gm.QueuedBlueHealth = 0; pd.healthBlue = Mathf.Max(pd.healthBlue, blue); }
            Logger.LogInfo("Blue masks: carried over " + blue + (poison > 0 ? " (" + poison + " poisoned)" : "")
                + ", now " + pd.healthBlue + ", on screen " + BlueHealth.ActiveCount);
        }
    }
}
