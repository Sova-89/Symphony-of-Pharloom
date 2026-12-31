// Symphony of Pharloom: снаряжение («гиры»). Стыковка окна снаряжения с модом.
//
// Само окно и его логика лежат в файлах Loadout*.cs: они перенесены из Encore (мод того же автора, MIT) почти без правок.
// Здесь то, что им нужно от Symphony:
//   - клавиша окна (та же, что была у окна привязок: по умолчанию B) и где окно можно открыть;
//   - запись изменений так, чтобы защита сейва (Session.cs) их не откатила;
//   - настройка [Gear] SkillsOff: какие навыки выключило окно.
//
// Гиры действуют во всей игре и пишутся в сейв, как в Encore. Кроме герба и инструментов, поменянных внутри мода:
// они билд мода, при выходе возвращается прежнее (BuildMemory.cs).
// Привязки — настройка мода, сейв не меняют.
//
// Как гиры уживаются с защитой сейва. Внутри мода (с входа по «[» до выхода) Session после каждого боя и при выходе
// возвращает значения сейва к запомненным на входе. Изменение снаряжения в Зале откатилось бы тем же путём.
// Поэтому GearChange сравнивает значения сейва до и после изменения и то, что изменилось, вносит и в запомненный вид.
// Вне мода ничего этого не нужно: значение просто меняется в памяти игры, на диск его пишет сама игра.
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        ConfigEntry<string> cfgSkillsOff;
        static string skillsOffTest = "";     // для стенда: настройки BepInEx там нет
        Loadout.Window gearWindow;

        void InitGearConfig()
        {
            cfgSkillsOff = Config.Bind("Gear", "SkillsOff", "",
                "Навыки, которые выключены в окне снаряжения (коды через запятую). Мод помнит их, чтобы то же окно могло их вернуть. Руками лучше не менять.");
        }

        internal static string GearSkillsOff
        {
            get { return (object)self != null && self.cfgSkillsOff != null ? self.cfgSkillsOff.Value : skillsOffTest; }
            set
            {
                if ((object)self != null && self.cfgSkillsOff != null) self.cfgSkillsOff.Value = value ?? "";
                else skillsOffTest = value ?? "";
            }
        }

        internal static bool InModFight
        {
            get { return (object)self != null && (self.currentFight != null || leaving || self.returning); }
        }

        internal static void SetBind(int i, bool on)
        {
            if (i < 0 || i >= BindCount) return;
            if (cfgBind[i] != null) cfgBind[i].Value = on; else bindTest[i] = on;
        }

        // Привязки поменялись в окне: текущие здоровье и шёлк под новые пределы, экран обновить
        internal static void AfterBinds(string what)
        {
            string trimmed = "";
            try { if (PlayerData.instance != null) trimmed = ClampNow(PlayerData.instance); }
            catch (Exception e) { Log("Binds: current values were not trimmed: " + e.Message); }
            Log("Binds: " + what + ", now: " + BindList() + (trimmed.Length > 0 ? " (" + trimmed + ")" : ""));
            if ((object)self != null) self.SyncHud(what);
        }

        // Меняет снаряжение из окна (см. заголовок файла)
        internal static void GearChange(string what, Action change)
        {
            var pd = PlayerData.instance;
            bool inSession = session;
            List<string> kept = GearChange(pd, change);
            Log("Gear: " + what + (inSession ? "; kept through the session: " + (kept.Count > 0 ? string.Join(", ", kept) : "nothing in the remembered values changed") : ""));
            if ((object)self != null) self.SyncHud("gear " + what);
        }

        // То же без лога и экрана. Возвращает имена значений сейва, внесённых в запомненный вид (вне мода список пуст).
        internal static List<string> GearChange(PlayerData pd, Action change)
        {
            Dictionary<FieldInfo, object> before = null;
            if (session && pd != null)
            {
                before = new Dictionary<FieldInfo, object>();
                foreach (var kv in snapshot)
                    try { before[kv.Key] = kv.Key.GetValue(pd); } catch { }
            }
            change();
            var kept = new List<string>();
            if (pd == null) return kept;
            TrimNow(pd);
            if (before == null) return kept;
            foreach (var kv in before)
            {
                object now;
                try { now = kv.Key.GetValue(pd); } catch { continue; }
                if (Equals(now, kv.Value)) continue;
                snapshot[kv.Key] = now;
                kept.Add(kv.Key.Name);
            }
            return kept;
        }

        // Текущие здоровье и шёлк не выше нынешних пределов (после уменьшения числа масок или катушки)
        internal static void TrimNow(PlayerData pd)
        {
            try { int cap = pd.CurrentMaxHealth; if (pd.health > cap) pd.health = cap; } catch (Exception) { }
            try { int cap = pd.CurrentSilkMax; if (pd.silk > cap) pd.silk = cap; } catch (Exception) { }
        }

        internal static string IconsExportDir()
        {
            var p = self;
            string dir = (object)p != null ? System.IO.Path.GetDirectoryName(p.Info.Location) : ".";
            return System.IO.Path.Combine(dir, Loadout.Pack.ExportFolder);
        }

        internal static Texture2D BindIconTexture(int i)
        {
            var p = self;
            if ((object)p == null || i < 0 || i >= BindCount) return null;
            if (!p.bindIconsTried) p.LoadBindIcons();
            return p.bindIcons[i];
        }

        // Клавиша окна. Возвращает true, пока окно открыто: остальной ввод мода в этот кадр не читается.
        // Окно открывается везде в игре, где герой под управлением игрока, кроме боёв мода.
        bool GearWindowUpdate()
        {
            var gm = GameManager.SilentInstance;
            var hero = HeroController.SilentInstance;
            bool can = gm != null && hero != null && currentFight == null && !leaving
                && gm.GameState == GlobalEnums.GameState.PLAYING && !gm.IsInSceneTransition;
            bool open = gearWindow != null && gearWindow.Open;
            BenchWindowTick(open);
            if (!open)
            {
                if (!Input.GetKeyDown(keyBinds.Value) || EncoreWindowOpen()) return false;   // в окне Encore это буква названия
                if (currentFight != null) { Logger.LogInfo("Gear: the window is not opened in a fight of the mod"); return false; }
                if (!can) return false;
                // Симфония идёт (комната отдыха тоже): вериги и снаряжение выбирают до неё
                if (seq != null)
                {
                    Logger.LogInfo("Gear: the window is not opened during a symphony");
                    Flash(Loadout.L.T("Во время симфонии вериги и снаряжение не меняются", "Bindings and gear cannot be changed during a symphony"));
                    return false;
                }
                // игра сама ведёт героя (сцена, разговор): в это время снаряжение не трогаем
                var pd = PlayerData.instance;
                // Скамейка Атриума и Зала тоже держит героя, но там окно нужно: Хорнет сидит и ничего не делает (BenchWindow.cs)
                PlayMakerFSM bench = RestingBench(pd);
                if ((hero.controlReqlinquished && bench == null) || (pd != null && (pd.disablePause || pd.isInventoryOpen)))
                {
                    Logger.LogInfo("Gear: the window is not opened while the game controls the hero");
                    return false;
                }
                if (gearWindow == null) gearWindow = new Loadout.Window();
                gearWindow.KeyName = KeyName(keyBinds.Value);
                gearWindow.Show();
                if (bench != null) HoldBench(bench);
                return true;
            }
            if (!can) { gearWindow.Close("the game moved on"); return true; }
            if (Input.GetKeyDown(keyBinds.Value)) { gearWindow.Close("key"); return true; }
            gearWindow.Update();
            if (gearWindow.Open)
            {
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                try { Loadout.Icons.Pump(); } catch (Exception e) { Loadout.Host.Caught("Icons.Pump", e); }
                PerfIcons(System.Diagnostics.Stopwatch.GetTimestamp() - t0);
            }
            return true;
        }

        void CloseGearWindow(string why)
        {
            if (gearWindow != null && gearWindow.Open) gearWindow.Close(why);
        }

        // Игра прячет курсор каждый кадр: пока окно открыто, возвращаем его в конце кадра
        void LateUpdate()
        {
            if (gearWindow != null && gearWindow.Open) gearWindow.KeepCursor();
            SyncOverlay();   // рисование включено, только пока есть что рисовать (Perf.cs)
        }
    }
}
