// Resume.cs: «как точка сохранения»: при перезаходе героиня появляется в Атриуме.
// Мод не даёт игре сохраняться, пока ты в моде (так сейв не портится), поэтому после выхода из игры сейв грузится там,
// где была последняя настоящая скамейка. Теперь: если из игры вышли, находясь в моде, при следующей загрузке того же
// слота мод сам заводит героя в Атриум. Сам сейв не трогаем: метка лежит в своём файле (BepInEx\config\sova.symphony.resume.txt).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        ConfigEntry<bool> resumeInAtrium;
        bool resumeCheckPending = true;   // ждём первую загрузку сейва после запуска игры или выхода в меню
        bool resumeStarting;

        string ResumeFile { get { return Path.Combine(BepInEx.Paths.ConfigPath, "sova.symphony.resume.txt"); } }

        void InitResume()
        {
            resumeInAtrium = Config.Bind("Atrium", "ResumeInAtrium", true,
                "Вышел из игры, находясь в моде: при следующей загрузке того же сейва мод сам заводит в Атриум (как точка сохранения)");
        }

        HashSet<int> ReadResume()
        {
            var set = new HashSet<int>();
            try
            {
                if (File.Exists(ResumeFile))
                    foreach (var l in File.ReadAllLines(ResumeFile)) { int n; if (int.TryParse(l.Trim(), out n)) set.Add(n); }
            }
            catch (Exception e) { Logger.LogWarning("Resume: could not read " + ResumeFile + ": " + e.Message); }
            return set;
        }

        void WriteResume(HashSet<int> set)
        {
            try { File.WriteAllLines(ResumeFile, set.OrderBy(x => x).Select(x => x.ToString()).ToArray()); }
            catch (Exception e) { Logger.LogWarning("Resume: could not write " + ResumeFile + ": " + e.Message); }
        }

        // Зовётся из EndSession: из мода вышли в меню (или закрыли игру) — запомнить слот
        void MarkResume(string why, int slot)
        {
            if (resumeInAtrium == null || !resumeInAtrium.Value || slot <= 0) return;
            var set = ReadResume();
            if (set.Add(slot)) WriteResume(set);
            Logger.LogInfo("Resume: save slot " + slot + " will start in the Atrium next time (" + why + ")");
        }

        void OnApplicationQuit()
        {
            // Вылет при закрытии (ошибка игры): неотпущенная заморозка времени доживает до выгрузки, и её финализатор зовёт
            // Time.timeScale, когда Unity уже выгружен. Из пустого списка ей удалять нечего, и к Unity она не обращается.
            (fTimeControls?.GetValue(null) as IList)?.Clear();
            if (session) MarkResume("game closed inside the mod", SlotNow());
        }

        // Из Tick: сейв загружен, герой стоит — если у этого слота есть метка, заходим в Атриум
        void ResumeTick()
        {
            if (!resumeCheckPending || resumeStarting) return;
            var gm = GameManager.SilentInstance;
            if (gm == null || HeroController.SilentInstance == null || gm.IsInSceneTransition
                || gm.GameState != GlobalEnums.GameState.PLAYING) return;
            resumeCheckPending = false;
            int slot = SlotNow();
            var set = ReadResume();
            if (!set.Remove(slot)) return;
            WriteResume(set);
            if (resumeInAtrium == null || !resumeInAtrium.Value || session || inRoom || currentFight != null) return;
            resumeStarting = true;
            StartCoroutine(ResumeEnter(slot));
        }

        IEnumerator ResumeEnter(int slot)
        {
            yield return new WaitForSeconds(1f);   // игра ещё ставит героя и включает экран
            resumeStarting = false;
            var gm = GameManager.SilentInstance;
            if (gm == null || HeroController.SilentInstance == null || gm.IsInSceneTransition || inRoom || busy) yield break;
            Logger.LogInfo("Resume: save slot " + slot + " was left inside the mod, going to the Atrium");
            yield return StartCoroutine(Run(Enter()));
        }
    }
}
