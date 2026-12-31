// LoadoutHost.cs: мост между окном снаряжения (файлы Loadout*, перенесены из Encore) и самим модом.
// Перенесённый код обращается только сюда: к привязкам (Binds.cs), к защите сейва (Session.cs), к логу и настройкам.
// Так файлы Loadout* остаются почти такими же, как в Encore, и их легко сверять и обновлять.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SymphonyLoader.Loadout
{
    internal static class Host
    {
        internal const int MaskCap = Plugin.MaskCap, SilkCap = Plugin.SilkCap;

        static BepInEx.Logging.ManualLogSource spare;

        /// Лог мода. Пока мод не запущен (стенд), лог свой, чтобы вызовы не падали.
        internal static BepInEx.Logging.ManualLogSource Log
        {
            get
            {
                var log = Plugin.LogSource;
                if (log != null) return log;
                if (spare == null) spare = new BepInEx.Logging.ManualLogSource("Symphony Gear");
                return spare;
            }
        }

        static readonly Dictionary<string, int> caughtCount = new Dictionary<string, int>();

        /// Ошибка в окне не должна ронять игру: пишем её в лог (первые три раза на каждое место) и идём дальше.
        internal static void Caught(string where, Exception ex)
        {
            int n;
            caughtCount.TryGetValue(where, out n);
            caughtCount[where] = ++n;
            if (n <= 3) Log.LogError("Gear: " + where + " (error " + n + "): " + ex);
        }

        /// Время в миллисекундах для лога.
        internal static string Ms(long ticks)
        {
            return (ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// Навыки, которые выключило окно (список кодов через запятую). Лежит в настройках мода, раздел [Gear].
        internal static string SkillsOff
        {
            get { return Plugin.GearSkillsOff; }
            set { Plugin.GearSkillsOff = BuildMath.NormalizeSkills(value); }
        }

        /// Привязка i включена? Порядок: 0 игла, 1 шёлк, 2 инструменты, 3 маски.
        internal static bool Bind(int i) { return Plugin.BindOn(i); }

        /// Включает или выключает привязку (настройка мода). После одной или нескольких смен зови BindsChanged.
        internal static void SetBind(int i, bool on) { Plugin.SetBind(i, on); }

        /// Привязки поменялись: текущие здоровье и шёлк под новые пределы, экран обновить.
        internal static void BindsChanged(string what) { Plugin.AfterBinds(what); }

        /// Герб и инструменты сейчас билд мода: он запомнится, а при выходе вернётся прежнее (BuildMemory.cs).
        internal static bool BuildKept { get { return Plugin.BuildKept; } }

        /// Идёт бой мода: снаряжение и привязки в нём не меняются.
        internal static bool InFight { get { return Plugin.InModFight; } }

        /// Герой есть (сейв загружен, идёт игра).
        internal static bool HeroReady { get { return HeroController.SilentInstance != null; } }

        /// Меняет снаряжение: выполняет change, следит, чтобы внутри мода изменение не откатилось после боя и при выходе,
        /// держит текущие здоровье и шёлк в новых пределах и обновляет экран.
        internal static void Keep(string what, Action change) { Plugin.GearChange(what, change); }

        /// Свой значок привязки из папки icons рядом с DLL (файла может не быть: тогда null и окно пишет название).
        internal static Texture2D BindIcon(int i) { return Plugin.BindIconTexture(i); }

        /// Клавиша, которой открывают и закрывают окно.
        internal static KeyCode WindowKey { get { return Plugin.WindowKey; } }

        // Досрочный выход из симфонии (ExitKey.cs), страница «Выход»
        internal static bool ExitOn { get { return Plugin.ExitOn; } set { Plugin.ExitOn = value; } }
        internal static KeyCode ExitKey { set { Plugin.ExitKey = value; } }
        internal static string ExitKeyName { get { return Plugin.ExitKeyName; } }

        // Музыка комнат мода (HallMusic.cs), страница «Музыка»
        internal static Plugin.Theme[] Themes { get { return Plugin.Themes; } }
        internal static bool ThemeInGame(Plugin.Theme t) { return Plugin.self != null && Plugin.self.ThemeInGame(t); }
        internal static string ThemeName(Plugin.Theme t) { return Plugin.ThemeName(t); }
        internal static Plugin.Theme RoomTheme(int room) { return Plugin.RoomTheme(room); }
        /// В какой комнате мода стоит Хорнет (0 Атриум, 1 Зал, 2 комната отдыха); -1 — не в комнате мода, выбранное не слышно.
        internal static int MusicRoomNow { get { return Plugin.MusicRoomNow; } }
        internal static void ChooseTheme(int room, Plugin.Theme t) { Plugin.ChooseTheme(room, t); }
        internal static void ListenOver() { Plugin.ListenOver(); }

        /// Папка для выгрузки картинок окна (рядом с DLL).
        internal static string ExportDir() { return Plugin.IconsExportDir(); }
    }
}
