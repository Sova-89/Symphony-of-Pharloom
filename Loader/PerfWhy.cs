// PerfWhy.cs: отчего был долгий кадр (0.0.53).
// Мод сам раскладывает долгие кадры (дольше 50 мс) на три кучки:
//   - загрузка: игра меняла комнату или мод вёл переход;
//   - сборка мусора: в этом кадре сработал сборщик (GC.CollectionCount изменился) — это мусор от модов и игры;
//   - прочее: ни того ни другого — кадр задержало что-то снаружи игры (другая программа, диск, перегрев) или сама отрисовка.
// И пишет, насколько была занята память компьютера (Windows, GlobalMemoryStatusEx): если под 90 % и выше — ей тесно.
// Итог добавляется к строке «Perf: …» в логе; отдельной строкой — только задержки от 200 мс без загрузки и мусора.
using System;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        [StructLayout(LayoutKind.Sequential)]
        struct MemStatus
        {
            public uint dwLength, dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GlobalMemoryStatusEx(ref MemStatus s);

        int whyLastGc = -1;
        int whyLoad, whyGc, whyOther;
        float whyWorstOther, whyLastStallAt = -100f;
        int whyMemLoadMax = -1; long whyFreeMinMb = -1;
        bool whyMemBroken;

        // Память компьютера сейчас: занято, % и свободно, МБ. false — узнать не вышло (не Windows)
        bool PcMemory(out int usedPercent, out long freeMb)
        {
            usedPercent = -1; freeMb = -1;
            if (whyMemBroken) return false;
            try
            {
                var m = new MemStatus(); m.dwLength = (uint)Marshal.SizeOf(typeof(MemStatus));
                if (!GlobalMemoryStatusEx(ref m)) { whyMemBroken = true; return false; }
                usedPercent = (int)m.dwMemoryLoad; freeMb = (long)(m.ullAvailPhys / (1024 * 1024));
                return true;
            }
            catch (Exception) { whyMemBroken = true; return false; }
        }

        // Каждый измеряемый кадр. slow — кадр дольше 50 мс
        void PerfWhyFrame(float dt, bool slow)
        {
            int g = GC.CollectionCount(0);
            bool collected = whyLastGc >= 0 && g != whyLastGc;
            whyLastGc = g;
            if (!slow) return;
            var gm = GameManager.SilentInstance;
            bool loading = returning || busy || leavingMod || gm == null || gm.IsInSceneTransition || gm.GameState != GlobalEnums.GameState.PLAYING;
            int used; long free;
            bool mem = PcMemory(out used, out free);
            if (mem)
            {
                if (used > whyMemLoadMax) whyMemLoadMax = used;
                if (whyFreeMinMb < 0 || free < whyFreeMinMb) whyFreeMinMb = free;
            }
            if (loading) { whyLoad++; return; }
            if (collected) { whyGc++; return; }
            whyOther++;
            if (dt > whyWorstOther) whyWorstOther = dt;
            if (dt >= 0.2f && Time.realtimeSinceStartup - whyLastStallAt > 10f)
            {
                whyLastStallAt = Time.realtimeSinceStartup;
                Logger.LogInfo("Perf: stall " + (dt * 1000f).ToString("0", CultureInfo.InvariantCulture) + " ms with no room change and no garbage collection"
                    + (mem ? "; PC memory " + used + "% used, " + free + " MB free" : "") + "; managed memory " + (GC.GetTotalMemory(false) / (1024 * 1024)) + " MB");
            }
        }

        // Добавка к строке «Perf: …» и сброс счётчиков
        string PerfWhyNote()
        {
            string s = "";
            if (whyLoad + whyGc + whyOther > 0)
                s = "; long frames by cause: room change " + whyLoad + ", garbage collection " + whyGc + ", other " + whyOther
                    + (whyOther > 0 ? " (longest " + (whyWorstOther * 1000f).ToString("0", CultureInfo.InvariantCulture) + " ms)" : "")
                    + (whyMemLoadMax >= 0 ? "; PC memory up to " + whyMemLoadMax + "% used, at least " + whyFreeMinMb + " MB free" : "");
            whyLoad = 0; whyGc = 0; whyOther = 0; whyWorstOther = 0f; whyMemLoadMax = -1; whyFreeMinMb = -1;
            return s;
        }
    }
}
