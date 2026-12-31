// ============================================================================
//  BenchWindow.cs: окно снаряжения и вериг, когда Хорнет сидит на скамейке Атриума или Зала.
//  На скамейке управление у игры, поэтому окно раньше не открывалось. Теперь открывается, если скамейка в покое
//  (состояние Resting автомата «Bench Control»). Этот автомат сам слушает стрелки, прыжок и удар и поднял бы Хорнет,
//  пока игрок ходит по окну. Поэтому, пока окно открыто, его ежекадровая работа стоит (ManualUpdate).
//  Выключать сам компонент нельзя: включённый снова, он начал бы с первого состояния.
//  Комната отдыха сюда не доходит: всю симфонию окно закрыто (Gear.cs).
// ============================================================================
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        PlayMakerFSM heldBench;   // скамейка, которую держит открытое окно
        int benchFree;            // сколько кадров после закрытия ещё держать: клавиша, закрывшая окно, не должна поднять Хорнет

        // Скамейка, на которой Хорнет сейчас спокойно сидит; null, если не сидит, садится, встаёт или смотрит карту
        static PlayMakerFSM RestingBench(PlayerData pd)
        {
            if (pd == null || !pd.atBench) return null;
            foreach (var fsm in PlayMakerFSM.FsmList)
                if (fsm != null && fsm.isActiveAndEnabled && fsm.FsmName == "Bench Control" && fsm.Fsm.ActiveStateName == "Resting") return fsm;
            return null;
        }

        void HoldBench(PlayMakerFSM bench)
        {
            if (heldBench != null && heldBench != bench) heldBench.Fsm.ManualUpdate = false;
            heldBench = bench;
            bench.Fsm.ManualUpdate = true;
            benchFree = 2;
            Logger.LogInfo("Gear: opened on the bench, the bench waits");
        }

        void BenchWindowTick(bool open)
        {
            if ((object)heldBench == null) return;
            if (heldBench == null) { heldBench = null; return; }   // комната выгружена вместе со скамейкой
            if (open || benchFree-- > 0) return;
            heldBench.Fsm.ManualUpdate = false;
            heldBench = null;
        }
    }
}
