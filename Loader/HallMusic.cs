// HallMusic.cs: музыка в комнатах мода. Что играет в Атриуме, Зале и комнате отдыха, игрок выбирает в окне снаряжения,
// страница «Музыка» (LoadoutMusic.cs). Своих файлов с музыкой в моде нет: темы берутся из самой игры при запуске.
//
// Тема игры — это метка MusicCue (Assets/Audio/MusicCues/<имя>.asset): до шести дорожек, играющих вместе. Какие дорожки
// слышно, решает снимок музыкального микшера игры (Normal: основная и подложка; Silent: ничего). Поэтому для каждой темы
// в таблице записан и свой снимок. Метки берём через Addressables, без ссылки на его сборку: всё через отражение.
//
// 0.9.1: управляющий комнатой у нас копия из бани Song_10, а у неё снимок Silent с переходом 8 с: музыка в комнатах мода
// сама затихала через несколько секунд после входа. Теперь снимок ставит мод.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Audio;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        internal class Theme
        {
            public string Id;        // имя метки музыки в игре, оно же пишется в настройки
            public string Zone;      // ключ названия места в игре (лист Map Zones); пусто = название Ru / En
            public string Ru, En;    // название, если игра своего не дала
            public string Mix;       // снимок микшера, под которым тема звучит
        }

        const string ThemeDefault = "Cogwork Core", ThemeSilence = "None";
        const string MixNormal = "Normal", MixSilent = "Silent";

        static Theme T(string id, string zone, string ru, string en, string mix = MixNormal)
        {
            return new Theme { Id = id, Zone = zone, Ru = ru, En = en, Mix = mix };
        }

        // Темы на выбор, в этом порядке они стоят в окне. Новую можно просто дописать: имя метки, ключ места, названия, снимок.
        internal static readonly Theme[] Themes =
        {
            T("Cogwork Core", "COG_CORE", "Главный механизм", "Cogwork Core", "Cogwork Main"),
            T("CitadelHalls", "HIGH_HALLS", "Хоровые палаты", "Choral Chambers"),
            T("CitadelHang", "HANG", "Верхние палаты", "High Halls"),
            T("Enclave", "ENCLAVE", "Уголок Песни", "Songclave"),
            T("Vaults", "LIBRARY", "Шепчущие катакомбы", "Whispering Vaults"),
            T("Memorium", "ARBORIUM", "Мемориум", "Memorium"),
            T("Cradle", "CRADLE", "Колыбель", "The Cradle", "Cradle Normal"),
            T("Red Memory", "MEMORY_RED", "Красное видение", "Red Memory", "Red Memory Deepnest"),
            T("Memory", "MEMORY", "Видение", "Memory"),
            T("Cloverland", "CLOVER", "Вердания", "Verdania"),
            T("Belltown", "BELLTOWN", "Звонвилль", "Bellhart"),
            T("Shrine", "BELLSHRINE", "Звонкий алтарь", "Bellshrine"),
            T("Bonetown", "BONETOWN", "Костяная Низина", "Bone Bottom"),
            T("MossCave", "MOSS_CAVE", "Мшистый грот", "Moss Grotto"),
            T("Shellwood", "SHELLWOOD_THICKET", "Панцирный лес", "Shellwood"),
            T("Greymoor", "GREYMOOR", "Мрачная топь", "Greymoor", "Normal Greymoor"),
            T("Deep Docks", "DOCKS", "Глубокие доки", "Deep Docks"),
            T("Hunters Trail", "HUNTERS_NEST", "Путь охотника", "Hunter's March"),
            T("Coral_Gorge", "JUDGE_STEPS", "Подточенные ступени", "Blasted Steps"),
            T("Peak", "PEAK", "Гора Фей", "Mount Fay", "Peak Main"),
            T("Chapel", "", "Капелла", "Chapel"),
            T("Bay", "PHARLOOM_BAY", "Фарлумская бухта", "Pharloom Bay"),
            T("BayIsland", "", "Острова-близнецы", "Twin Isles"),
            T("BayKelpCave", "KELP_FOREST", "Затопленные впадины", "Drowned Depths"),
            T("BayIslandFort", "BAY_FORT", "Крепость разбойников", "Scourer's Fort"),
            T("BayMansion", "", "«Солёный прибой»", "Saltbreak Manor"),
            T("BayArmada", "", "Армада Синекровных", "Blueblood Armada", "Main Only"),
            T("BayTavern", "", "Таверна в бухте", "Bay tavern"),
            T("Title", "", "Главное меню", "Main menu"),
            T(ThemeSilence, "", "Без музыки", "No music"),
        };

        internal static readonly string[] MusicRooms = { SceneAtrium, SceneHall, SceneRest };
        static readonly string[] MusicRoomKeys = { "Atrium", "Hall", "Rest" };
        static readonly ConfigEntry<string>[] cfgTheme = new ConfigEntry<string>[3];

        void InitHallMusic()
        {
            // прежняя настройка [Hall] Music = false значила «без музыки»: переносим её в новые
            var old = Config.Bind("Hall", "Music", true, "");
            string first = old.Value ? ThemeDefault : ThemeSilence;
            Config.Remove(old.Definition);
            for (int i = 0; i < cfgTheme.Length; i++)
                cfgTheme[i] = Config.Bind("Music", MusicRoomKeys[i], first,
                    "Какая тема игры играет в комнате. Меняется в окне снаряжения, страница «Музыка». Имена: "
                    + string.Join(", ", Themes.Select(x => x.Id).ToArray()));
        }

        // ---------- таблица ----------
        internal static Theme ThemeById(string id)
        {
            foreach (var t in Themes) if (t.Id == id) return t;
            return null;
        }

        // Номер комнаты в MusicRooms; чужая комната (пробная) считается Атриумом
        internal static int MusicRoom(string scene) { return Mathf.Max(0, Array.IndexOf(MusicRooms, scene)); }

        // Тема из настроек; незнакомое имя (опечатка в файле) = тема по умолчанию
        internal static Theme RoomTheme(int room)
        {
            var e = room >= 0 && room < cfgTheme.Length ? cfgTheme[room] : null;
            return ThemeById(e != null ? e.Value : ThemeDefault) ?? ThemeById(ThemeDefault);
        }

        // Название места берём у самой игры, на языке игрока
        internal static string ThemeName(Theme t)
        {
            if (t.Zone.Length > 0)
                try
                {
                    string v = OneLine(GameText.Get(t.Zone, "Map Zones"));
                    if (v.Length > 0) return v;
                }
                catch (Exception) { }
            return Loadout.L.T(t.Ru, t.En);
        }

        // «Главный <br>механизм» -> «Главный механизм»
        internal static string OneLine(string s)
        {
            return string.Join(" ", (s ?? "").Replace("<br>", " ").Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries));
        }

        // ---------- загрузка тем из игры ----------
        Dictionary<string, object> themePlaces;                                             // имя метки -> где она в каталоге игры
        readonly Dictionary<string, MusicCue> themeCues = new Dictionary<string, MusicCue>();   // готовые к игре
        readonly List<object> themeHandles = new List<object>();                            // держим, чтобы игра не выгрузила звук
        readonly HashSet<string> themeFailed = new HashSet<string>();
        MethodInfo themeLoad;

        // Есть ли тема в этой копии игры (темы бухты есть только с дополнением)
        internal bool ThemeInGame(Theme t)
        {
            FindThemes();
            return themePlaces.ContainsKey(t.Id) && !themeFailed.Contains(t.Id);
        }

        internal static string CueNameOf(string path)
        {
            if (path == null || path.IndexOf("MusicCues/", StringComparison.Ordinal) < 0 || !path.EndsWith(".asset", StringComparison.Ordinal)) return null;
            int from = path.LastIndexOf('/') + 1;
            return path.Substring(from, path.Length - from - ".asset".Length);
        }

        // Один раз за запуск: где в каталоге Addressables лежат темы из таблицы
        void FindThemes()
        {
            if (themePlaces != null) return;
            themePlaces = new Dictionary<string, object>();
            try
            {
                var addr = Type.GetType("UnityEngine.AddressableAssets.Addressables, Unity.Addressables");
                if (addr == null) { Logger.LogWarning("Music: Addressables not found"); return; }
                themeLoad = addr.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .First(m => m.Name == "LoadAssetAsync" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1
                        && m.GetParameters()[0].ParameterType.Name == "IResourceLocation")
                    .MakeGenericMethod(typeof(MusicCue));
                var locators = addr.GetProperty("ResourceLocators", BindingFlags.Public | BindingFlags.Static).GetValue(null) as IEnumerable;
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                if (locators != null)
                    foreach (var loc in locators)
                    {
                        var locate = loc.GetType().GetMethod("Locate");
                        var keys = loc.GetType().GetProperty("Keys").GetValue(loc) as IEnumerable;
                        if (keys == null || locate == null) continue;
                        foreach (var k in keys)
                        {
                            var args = new object[] { k, typeof(MusicCue), null };
                            bool ok;
                            try { ok = (bool)locate.Invoke(loc, args); } catch { continue; }
                            var list = args[2] as IList;
                            if (!ok || list == null) continue;
                            foreach (var l in list)
                            {
                                string name = CueNameOf(l.GetType().GetProperty("InternalId").GetValue(l) as string);
                                if (name != null && !themePlaces.ContainsKey(name) && ThemeById(name) != null) themePlaces[name] = l;
                            }
                            if (themePlaces.Count == Themes.Length) break;
                        }
                        if (themePlaces.Count == Themes.Length) break;
                    }
                Logger.LogInfo("Music: themes found in the game: " + themePlaces.Count + " of " + Themes.Length + " in "
                    + Loadout.Host.Ms(System.Diagnostics.Stopwatch.GetTimestamp() - t0) + " ms"
                    + (themePlaces.Count < Themes.Length ? ", missing: " + string.Join(", ", Themes.Where(x => !themePlaces.ContainsKey(x.Id)).Select(x => x.Id).ToArray()) : ""));
            }
            catch (Exception e) { Logger.LogWarning("Music: the themes of the game were not found: " + e); }
        }

        // Грузит тему без остановки игры. Ждать на месте (WaitForCompletion) во время загрузки комнаты нельзя:
        // игра замирает намертво (чёрный экран при входе в Атриум).
        IEnumerator LoadTheme(string id)
        {
            FindThemes();
            if (themeCues.ContainsKey(id) || themeFailed.Contains(id) || !themePlaces.ContainsKey(id)) yield break;
            object handle = null;
            try { handle = themeLoad.Invoke(null, new[] { themePlaces[id] }); }
            catch (Exception e) { Logger.LogWarning("Music: could not start loading '" + id + "': " + e.Message); }
            if (handle == null) { themeFailed.Add(id); yield break; }
            var isDone = handle.GetType().GetProperty("IsDone");
            float t = 0f;
            while (t < 10f && !(bool)isDone.GetValue(handle, null)) { t += Time.unscaledDeltaTime; yield return null; }
            if (themeCues.ContainsKey(id)) yield break;   // пока ждали, её загрузил второй вызов
            MusicCue cue = null;
            try
            {
                if ((bool)isDone.GetValue(handle, null)) cue = handle.GetType().GetProperty("Result").GetValue(handle, null) as MusicCue;
                if (cue != null)
                {
                    // Своя копия без «замен»: в третьем акте игра подменяет темы Звонвилля, Хоровых палат и грота другими
                    // или одной подложкой, а здесь должно звучать то, что выбрано.
                    var own = Instantiate(cue);
                    own.name = cue.name;
                    own.hideFlags = HideFlags.HideAndDontSave;
                    var alt = AccessTools.Field(typeof(MusicCue), "alternatives");
                    if (alt != null) alt.SetValue(own, null);
                    own.Preload(gameObject);
                    cue = own;
                }
            }
            catch (Exception e) { Logger.LogWarning("Music: '" + id + "' did not load: " + e.Message); cue = null; }
            if (cue != null) { themeCues[id] = cue; themeHandles.Add(handle); } else themeFailed.Add(id);
            Logger.LogInfo("Music: theme '" + id + "' " + (cue != null ? "loaded" : "not loaded") + " in " + t.ToString("0.0") + " s");
        }

        // До загрузки комнаты мода (SceneHost.cs): её тема и «тишина», через которую мод достаёт микшер игры
        IEnumerator PreloadRoomMusic(string scene)
        {
            yield return StartCoroutine(LoadTheme(ThemeSilence));
            var t = RoomTheme(MusicRoom(scene));
            yield return StartCoroutine(LoadTheme(t.Id));
            if (!themeCues.ContainsKey(t.Id)) yield return StartCoroutine(LoadTheme(ThemeDefault));
        }

        // ---------- включить и выключить ----------
        // Тема комнаты, если загружена; не загрузилась = тема по умолчанию, нет и её = null
        MusicCue RoomCue(string scene, out Theme theme)
        {
            theme = RoomTheme(MusicRoom(scene));
            MusicCue cue;
            if (themeCues.TryGetValue(theme.Id, out cue) && cue != null) return cue;
            theme = ThemeById(ThemeDefault);
            return themeCues.TryGetValue(theme.Id, out cue) ? cue : null;
        }

        // Снимок музыкального микшера по имени. Микшер берём у снимка метки «None»: он есть в игре всегда.
        AudioMixerSnapshot MusicMix(string name)
        {
            MusicCue none;
            if (!themeCues.TryGetValue(ThemeSilence, out none) || none == null || none.Snapshot == null) return null;
            AudioMixerSnapshot found = null;
            try { if (none.Snapshot.audioMixer != null) found = none.Snapshot.audioMixer.FindSnapshot(name); }
            catch (Exception e) { Logger.LogWarning("Music: mixer state '" + name + "' was not found: " + e.Message); }
            return found != null ? found : name == MixSilent ? null : none.Snapshot;
        }

        void PlayTheme(Theme theme, MusicCue cue, string why)
        {
            var gm = GameManager.SilentInstance;
            if (gm == null || gm.AudioManager == null || cue == null) return;
            bool same = gm.AudioManager.CurrentMusicCue == cue;
            gm.AudioManager.ApplyMusicCue(cue, 0f, 0f, false);   // та же самая тема не начинается заново
            var mix = MusicMix(theme.Mix);
            if (mix != null) gm.AudioManager.ApplyMusicSnapshot(mix, 0f, 0.8f);
            if (!same) Logger.LogInfo("Music: '" + theme.Id + "' (" + why + "), mixer state " + (mix != null ? mix.name : "unchanged"));
        }

        // Комната мода собрана
        void HallMusicOn(string scene)
        {
            Theme theme;
            var cue = RoomCue(scene, out theme);
            PlayTheme(theme, cue, scene);
        }

        // То же для управляющего комнатой: он ставит музыку ещё раз, когда камера встала на героя
        void RoomManagerMusic(CustomSceneManager sm, string scene)
        {
            Theme theme;
            var cue = RoomCue(scene, out theme);
            if (cue == null) return;
            var type = typeof(CustomSceneManager);
            AccessTools.Field(type, "musicCue").SetValue(sm, cue);
            var mix = MusicMix(theme.Mix);
            if (mix == null) return;
            AccessTools.Field(type, "musicSnapshot").SetValue(sm, mix);
            AccessTools.Field(type, "musicDelayTime").SetValue(sm, 0f);
            AccessTools.Field(type, "musicTransitionTime").SetValue(sm, 0.8f);
        }

        // Уходим в бой или из мода: тема стихает вместе с экраном, дальше музыку ставит комната игры
        void HallMusicOff()
        {
            var gm = GameManager.SilentInstance;
            MusicCue none;
            if (!inRoom || gm == null || gm.AudioManager == null || !themeCues.TryGetValue(ThemeSilence, out none) || none == null) return;
            var silent = MusicMix(MixSilent);
            if (silent != null) gm.AudioManager.ApplyMusicSnapshot(silent, 0f, 0.3f);
            gm.AudioManager.ApplyMusicCue(none, 0.35f, 0f, false);
            // комната без своего снимка не должна остаться немой: через полсекунды возвращаем обычный
            var normal = MusicMix(MixNormal);
            if (normal != null) gm.AudioManager.ApplyMusicSnapshot(normal, 0.5f, 0.05f);
        }

        // ---------- выбор в окне (LoadoutMusic.cs) ----------
        int themeAsk;   // номер последней просьбы: пока тема грузилась, могли выбрать другую

        internal static bool MusicAudible { get { return self != null && self.inRoom && !self.busy; } }
        internal static int MusicRoomNow { get { return MusicAudible ? MusicRoom(self.curScene) : -1; } }

        internal static void ChooseTheme(int room, Theme theme)
        {
            if (room < 0 || room >= cfgTheme.Length || theme == null) return;
            if (cfgTheme[room] != null) cfgTheme[room].Value = theme.Id;
            Log("Music: " + MusicRoomKeys[room] + " = " + theme.Id);
            Listen(theme);
        }

        // Включить тему сразу, чтобы её услышать. Только в комнатах мода: музыку самой игры не трогаем.
        internal static void Listen(Theme theme)
        {
            if (!MusicAudible) return;
            self.StartCoroutine(self.ListenRoutine(theme, ++self.themeAsk));
        }

        // Окно или страницу закрыли: снова играет тема той комнаты, где стоит Хорнет
        internal static void ListenOver()
        {
            if (MusicAudible) Listen(RoomTheme(MusicRoom(self.curScene)));
        }

        IEnumerator ListenRoutine(Theme theme, int ask)
        {
            yield return StartCoroutine(LoadTheme(ThemeSilence));
            yield return StartCoroutine(LoadTheme(theme.Id));
            MusicCue cue;
            if (ask != themeAsk || !MusicAudible || !themeCues.TryGetValue(theme.Id, out cue)) yield break;
            PlayTheme(theme, cue, "chosen in the window");
        }
    }
}
