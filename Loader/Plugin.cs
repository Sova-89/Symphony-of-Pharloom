// Symphony Loader: Атриум и Зал богов из AssetBundle внутри Silksong + бои от статуй.
// Бои: Bosses.cs (таблица и порядок статуй), Fights.cs (общее), BossPatches.cs + GopPort.cs + GopShim.cs (запуск и ход боёв,
// как в Gods of Pharloom), Rooms.cs (правила комнат), Session.cs + RoomMemory.cs (защита сейва).
// Клавиши: [Keys] EnterAtrium (F6) войти в Атриум из любого места, [Keys] Leave (B) выйти (ExitKey.cs).
// Внутри: у двери нажми [Keys] DoorKey (по умолчанию стрелка вверх).
// Сейв защищён, пока игрок внутри мода (см. Session.cs).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;

namespace SymphonyLoader
{
    [BepInPlugin("sova.symphony.loader", "Symphony Loader", Plugin.Ver)]
    public partial class Plugin : BaseUnityPlugin
    {
        internal const string Ver = "1.0.0";
        const string BundleFile = "symphony_rooms";
        const string SceneAtrium = "SymphonyAtrium";
        const string SceneHall = "SymphonyHall";
        // Комната строится в Unity около (0,0); сдвигаем её далеко от настоящих комнат игры.
        static readonly Vector3 Offset = new Vector3(3000f, 3000f, 0f);

        class Door
        {
            public string Name;
            public Vector2 Center;   // мировые координаты (с учётом Offset)
            public Vector2 Half;
        }

        class Gear
        {
            public Transform T;
            public float Speed;   // градусов в секунду, знак = направление
        }
        class Fight
{
    public string Statue;   // имя статуи в Зале (как в Unity)
    public string Name;     // название боя (для подсказки у статуи)
    public string Scene;    // настоящая комната босса в игре
    public string Boss;     // имя объекта босса в комнате
    public int Hp;          // здоровье босса в нашем бою
    public bool Act3;       // босс третьего акта: комната грузится в «чёрном» состоянии мира
    public Vector2 Entry;   // где в ней появится герой
    public string Title;    // ключ названия босса в игре (лист Titles); пусто = в подсказке пишется Name
    public string TitleText; // найденное по ключу название (заполняется при первом показе)
    public string TitleLang; // язык игры, на котором оно найдено
}
        const string FightGate = "gh_fight_entry";
        Fight currentFight;

// Таблица боёв Fights лежит в файле Bosses.cs

// FindFight (какой бой сейчас стоит на статуе) лежит в StatueVariants.cs
        

        readonly List<Gear> gears = new List<Gear>();
        ConfigEntry<KeyCode> keyAtrium;
        ConfigEntry<KeyCode> keyDoor;
        ConfigEntry<float> windSpeed;
        bool inWind;                                    // сейчас включён восходящий поток у героя
        readonly List<Rect> winds = new List<Rect>();   // зоны Wind_N: поток воздуха поднимает героя вверх
        AssetBundle bundle;
        bool busy;
        bool inRoom;
        Scene roomScene;
        string curScene;
        bool upWasDown;                       // «вверх» из настроек игры был нажат в прошлом кадре
        string lastNear = "";
        Vector3 savedHeroPos;
        Vector3 spawnWorld;
        Rect camBounds;                       // мировые границы камеры (Rect: x,y = низ-лево)
        bool hasCamBounds;
        readonly List<Door> doors = new List<Door>();
        float fade;                           // 0..1, чёрный экран
        string flash = "";
        float flashUntil;
        internal static Plugin self;
        internal static void Log(string text) { if (self != null) self.Logger.LogInfo(text); }

        void Awake()
        {
            var cfgLang = Config.Bind("General", "Language", "auto",
                new ConfigDescription("Язык надписей мода: auto (по языку системы), ru или en. Меняется после перезапуска игры. "
                    + "Mod text language: auto (system language), ru or en. Restart the game to apply",
                    new AcceptableValueList<string>("auto", "ru", "en")));
            Loadout.L.Mode = cfgLang.Value;
            InitKeysConfig();   // вход и выход (ExitKey.cs)
            keyDoor = Config.Bind("Keys", "DoorKey", KeyCode.UpArrow,
                "Кнопка, чтобы открыть дверь (дополнительно к кнопке «вверх» из настроек самой игры)");
            InitBackdropConfig();   // Backdrop.cs
            windSpeed = Config.Bind("Hall", "WindSpeed", 80f,
                "Скорость подъёма в потоке воздуха (объекты Wind_N в комнате), юнитов в секунду. Поднимает, только когда раскрыт плащ: прыжок и ещё раз прыжок");
            InitBindsConfig();   // привязки (Binds.cs): настройки заводим до чистки старых ключей
            InitGearConfig();    // снаряжение (Gear.cs): то же
            InitDifficultyConfig();   // сложность боя (Difficulty.cs): то же
            InitPantheonConfig();     // состав пантеона (Pantheon.cs): то же
            InitHallMusic();          // музыка в комнатах мода (HallMusic.cs)
            InitPerfConfig();         // замер нагрузки (Perf.cs): то же
            self = this;
            logSource = Logger;
            SceneManager.sceneLoaded += OnSceneLoaded;
            InitFights();
            InitSession();
            InitDreamHeal();     // боссы грёз не лечат между боями (FightFixes.cs)
            InitToolLock();      // в бою мода менять снаряжение нельзя (ToolLock.cs)
            InitBinds();
            InitCogFlies();      // выпущенные мушки идут в следующий бой пантеона (CogFlies.cs)
            InitDifficulty();    // три сложности у статуй (Difficulty.cs)
            // CameraController не выключаем (у него есть OnDisable, но нет OnEnable: после выключения он ломается).
            // Вместо этого после его LateUpdate ставим камеру на героя, пока мы в комнате.
            new Harmony("sova.symphony.loader").Patch(
                AccessTools.Method(typeof(CameraController), "LateUpdate"),
                postfix: new HarmonyMethod(typeof(Plugin), nameof(CameraPostfix)));
            cfgZeroSilk = Config.Bind("Fights", "ZeroSilkAtStart", true,
                "Бой из Зала и пантеон начинаются с пустой катушкой шёлка. true (по умолчанию): шёлк обнуляется. false: с каким шёлком пришёл, с таким и начинаешь");
            InitFallRescue();                                      // падение из комнаты мода (TimeGuard.cs)
            SoarFast.Init(Config, Logger);                         // окрыляющий шёлк в комнатах мода (SoarFast.cs)
            InitFastEntry(new Harmony("sova.symphony.entry"));     // вход в комнаты мода без пауз игры (FastEntry.cs)
            InitHome();   // зеркало в доме Хорнет (HomeAnnex.cs): до InitSceneHost
            InitSceneHost(new Harmony("sova.symphony.scenes"));   // комнаты мода грузит сама игра (SceneHost.cs)
            InitBuildMemory();   // последний билд надевается при входе (BuildMemory.cs), тоже до DropOldSettings
            InitResume();        // до DropOldSettings: настройка должна быть объявлена (Resume.cs)
            DropOldSettings();
            InitOverlay();   // рисование: отдельный компонент, включён только когда есть что рисовать (Perf.cs)
            EscapeGuard.Init();   // Escape закрывает окно мода и не открывает паузу (EscapeGuard.cs)
            Logger.LogInfo("Symphony Loader " + Ver + " loaded. Enter key: " + keyAtrium.Value + ", leave key: " + keyExit.Value + ", door key: " + keyDoor.Value
                + ", leave wait: " + LeaveDelay.ToString("0.0#") + " s, enemy armor in fights: " + (KeepArmor ? "on" : "off")
                + ", gear and binds window key: " + keyBinds.Value + ", binds on: " + BindList()
                + ", skills turned off by the gear window: " + (GearSkillsOff.Length > 0 ? GearSkillsOff : "none"));
        }

        // Настройки прошлых версий, которых в этой версии уже нет, BepInEx хранит в файле дальше и отдаёт их значения
        // любой новой настройке с тем же именем. Так LeaveDelay = 3 из 0.4.0 отменила ускорение возврата в 0.4.4.
        // Все настройки этой версии к этому месту уже объявлены, остальное в файле лишнее: убираем.
        void DropOldSettings()
        {
            try
            {
                var prop = typeof(ConfigFile).GetProperty("OrphanedEntries", System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                var old = prop == null ? null : prop.GetValue(Config, null) as System.Collections.IDictionary;
                if (old == null || old.Count == 0) return;
                var names = new List<string>();
                var drop = new List<object>();
                foreach (var k in old.Keys)
                {
                    // выбор варианта у статуи настройка заводит только при первом рычаге (StatueVariants.cs): это не старый ключ
                    if (k.ToString().StartsWith("Statues.Variant_")) continue;
                    names.Add(k.ToString()); drop.Add(k);
                }
                if (drop.Count == 0) return;
                foreach (var k in drop) old.Remove(k);
                Config.Save();
                Logger.LogInfo("Settings: old keys removed from the settings file: " + string.Join(", ", names.ToArray()));
            }
            catch (Exception e) { Logger.LogWarning("Settings: could not remove old keys: " + e.Message); }
        }

        public static void CameraPostfix(CameraController __instance)
        {
            if (self == null || !self.inRoom) return;
            var hero = HeroController.instance;
            if (hero == null) return;
            var p = hero.transform.position;
            var t = __instance.transform;
            float x = p.x, y = p.y + 1f;
            if (self.hasCamBounds)
            {
                var cam = __instance.GetComponent<Camera>();
                if (cam == null) cam = Camera.main;
                if (cam != null)
                {
                    float halfH, halfW;
                    if (cam.orthographic) halfH = cam.orthographicSize;
                    else halfH = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Abs(t.position.z);
                    halfW = halfH * cam.aspect;
                    var b = self.camBounds;
                    x = (b.width <= halfW * 2f) ? b.center.x : Mathf.Clamp(x, b.xMin + halfW, b.xMax - halfW);
                    y = (b.height <= halfH * 2f) ? b.center.y : Mathf.Clamp(y, b.yMin + halfH, b.yMax - halfH);
                }
            }
            t.position = new Vector3(x, y, t.position.z);
        }

        // Поток воздуха как в самой игре: зайдя в зону Wind_N, говорим герою «ты в восходящем потоке» (EnterUpdraft),
        // а вышла из зоны (или ушла из комнаты) говорим ExitUpdraft. Поднимает её сама игра, но только когда раскрыт плащ
        // (прыжок, ещё раз прыжок), как в обычных потоках воздуха Силксонга.
        void FixedUpdate()
        {
            SoarFast.Tick(inRoom && roomReady);
            var hero = HeroController.instance;
            if (hero == null) { inWind = false; return; }
            bool inside = false;
            if (inRoom && !busy && winds.Count > 0)
            {
                var hp = hero.transform.position;
                var pos = new Vector2(hp.x, hp.y);
                foreach (var w in winds)
                    if (w.Contains(pos)) { inside = true; break; }
            }
            if (inside && !inWind)
            {
                hero.EnterUpdraft(windSpeed.Value);
                inWind = true;
                Logger.LogInfo("Hall: enter updraft");
            }
            else if (!inside && inWind)
            {
                hero.ExitUpdraft();
                inWind = false;
                Logger.LogInfo("Hall: exit updraft");
            }
        }

        // Выключает поток, если он был включён (при выходе из комнаты и смене комнаты)
        void StopWind()
        {
            if (!inWind) return;
            inWind = false;
            var hero = HeroController.instance;
            if (hero != null) hero.ResetUpdraft();
        }

        float heroGoneSince = -1f;   // с какого момента героя нет (выход в меню)

        void Update()
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            try { Tick(); }
            finally { PerfFrame(System.Diagnostics.Stopwatch.GetTimestamp() - t0); }
        }

        void Tick()
        {
            TimeWatchTick();   // TimeGuard.cs: часы игры не должны стоять без паузы
            CheckFightWon();
            RegisterRespawnPoints();   // SceneHost.cs: один раз, как только игра загрузила свой список комнат
            ResumeTick();   // Resume.cs: вышли из игры в моде — при загрузке сейва сразу в Атриум
            EndMusicHold();
            BindsTick();   // текущие здоровье и шёлк не выше пределов привязок (Binds.cs)
            DarknessTick();    // темнота экрана в комнате мода = темнота комнаты (TimeGuard.cs)
            FallTick();        // упала за край комнаты мода — назад к скамейке (TimeGuard.cs)
            EquipCloseTick();  // билд, собранный в Атриуме и Зале без скамейки (ToolLock.cs)
            BenchKeepTick();   // крест, надетый на скамейке мода, остаётся (TimeGuard.cs)
            BuildTick();       // билд прошлого захода надеть, новый запомнить (BuildMemory.cs)
            // сейв грузится прямо в комнату мода: героя игра ставит не сразу, это не «герой пропал»
            bool loadingIn = sessionFromLoad && !roomReady;
            if (!loadingIn && (inRoom || session || currentFight != null) && HeroController.instance == null)
            {
                // выход в главное меню и т.п.: если героя нет уже секунду, сбрасываем состояние
                if (heroGoneSince < 0f) heroGoneSince = Time.unscaledTime;
                if (Time.unscaledTime - heroGoneSince < 1f) return;
                inRoom = false; busy = false; fade = 0f; CloseGearWindow("hero vanished"); ClosePick("hero vanished"); seq = null; runDiffs = null; seqReturn = false;
                returning = false; ClearFight(); EndSession("hero vanished");
                Logger.LogWarning("Atrium: hero vanished, state reset");
                heroGoneSince = -1f;
                return;
            }
            heroGoneSince = -1f;
            if (inRoom)
                foreach (var g in gears)
                    if (g.T != null) g.T.Rotate(0f, 0f, g.Speed * Time.deltaTime);

            if (busy || returning) return;
            if (PickUpdate()) return;         // окошко выбора сложности у статуи открыто
            if (GearWindowUpdate()) return;   // окно снаряжения и привязок открыто: остальные клавиши мода ждут

            if (LeaveKeyDown())   // снаружи клавиша входа, в моде клавиша выхода (ExitKey.cs)
            {
                if (GopTakesKey(LeaveKeyNow())) return;
                // на паузе часы игры стоят, и переход, начатый с паузы, не заканчивается (TimeGuard.cs)
                if ((currentFight != null || inRoom) && GamePaused())
                {
                    Logger.LogInfo("Atrium: key ignored, the game is paused (" + TimeNote() + ")");
                    Flash(InventoryOpen() ? Loadout.L.T("Сначала закрой инвентарь", "Close the inventory first") : Loadout.L.T("Сначала сними паузу", "Unpause the game first"));
                    return;
                }
                if (currentFight != null) { QuitFight(); return; }   // кнопка выхода в бою = уйти из боя в Зал
                if (inRoom && curScene == SceneRest && seq != null) { StartCoroutine(Run(QuitRest())); return; }   // конец забега (RestRoom.cs)
                if (inRoom && curScene == SceneRest && seq == null) { StartCoroutine(Run(LeaveRestVisit())); return; }   // в комнате отдыха без забега: назад в Атриум
                if (!inRoom)
                {
                    // игра показывает ролик или меняет комнату: вход в мод сейчас сломал бы её
                    var gmNow = GameManager.SilentInstance;
                    string whyNot = null;
                    if (gmNow == null) whyNot = "no game";
                    else if (gmNow.IsInSceneTransition || gmNow.GameState != GlobalEnums.GameState.PLAYING) whyNot = gmNow.GameState.ToString();
                    // сцена, которую ведёт сама комната (вступление новой игры, концовка): игра в это время запрещает паузу.
                    // Если войти в мод посреди такой сцены, при возврате комната начнёт её заново с чёрным экраном.
                    else if (PlayerData.instance != null && PlayerData.instance.disablePause) whyNot = "a scripted scene is running (pause is disabled)";
                    if (whyNot != null)
                    {
                        Logger.LogInfo("Atrium: key ignored, the game is not in normal play (" + whyNot + ")");
                        if (HeroController.SilentInstance != null) Flash(Loadout.L.T("Сейчас войти нельзя: игра показывает сцену. Дождись её конца", "You can't enter now: a cutscene is playing. Wait for it to end"));
                        return;
                    }
                }
                StartCoroutine(Run(inRoom ? Leave() : Enter()));
                return;
            }
            if (!inRoom) return;
            var gmTick = GameManager.SilentInstance;
            if (gmTick == null || gmTick.IsInSceneTransition || gmTick.GameState != GlobalEnums.GameState.PLAYING) return;

            var hero = HeroController.instance;
            // «вверх» читаем и из самой игры (твоя кнопка из настроек, хоть W, хоть стрелка, хоть геймпад), и по физической кнопке DoorKey
            bool upNow = hero.vertical_input > 0.5f;
            bool upPressed = upNow && !upWasDown;
            upWasDown = upNow;
            LeverUpdate(hero);
            RestUpdate(hero);
            var hp = (Vector2)hero.transform.position;
            Door near = null;
            foreach (var d in doors)
                if (Mathf.Abs(hp.x - d.Center.x) <= d.Half.x + 0.3f && Mathf.Abs(hp.y - d.Center.y) <= d.Half.y + 1.5f)
                { near = d; break; }

            string nearName = near != null ? near.Name : "";
            if (nearName != lastNear)
            {
                lastNear = nearName;
                if (nearName.Length > 0) Logger.LogInfo("Room: near " + nearName + ", hero " + (hero.transform.position - Offset));
            }
            if (near == null) return;
            if (near.Name == "Door_Next") { RestDoorNext(); return; }   // дверь комнаты отдыха: просто зайти
            if (Input.GetKeyDown(keyDoor.Value) || upPressed) OnDoor(near.Name);
        }

        // Название боя для окошка статуи. Берём его из самой игры по ключу (на языке игрока):
        // части _SUPER, _MAIN, _SUB из листа Titles, как у заставки с именем босса. Не нашлось = Name из таблицы.
        static string TitleOf(Fight f)
        {
            if (string.IsNullOrEmpty(f.Title)) return OwnTitlesRu.TryGetValue(f.Name, out string own) ? Loadout.L.T(own, f.Name) : f.Name;
            string lang = GameText.Lang;   // язык мода (GameText.cs)
            if (f.TitleText != null && f.TitleLang == lang) return f.TitleText;
            f.TitleLang = lang;
            string text = "";
            try
            {
                foreach (var part in new[] { "_SUPER", "_MAIN", "_SUB" })
                {
                    string key = f.Title + part;
                    string v = GameText.Get(key, "Titles");
                    if (!string.IsNullOrWhiteSpace(v)) text += (text.Length > 0 ? " " : "") + v.Trim();
                }
            }
            catch (Exception e) { self.Logger.LogWarning("Title '" + f.Title + "' could not be read: " + e.Message); text = ""; }
            f.TitleText = text.Length > 0 ? text : f.Name;
            // у двух боёв одно название в игре: дописываем, какой это из них (TitleNotes в Bosses.cs)
            for (int i = 0; text.Length > 0 && i < TitleNotes.GetLength(0); i++)
                if (f.Name.EndsWith(TitleNotes[i, 0])) { f.TitleText += " " + Loadout.L.T(TitleNotes[i, 1], TitleNotes[i, 0]); break; }
            self.Logger.LogInfo("Fight '" + f.Name + "': game title by key " + f.Title + " = " + (text.Length > 0 ? "'" + text + "'" : "not found"));
            return f.TitleText;
        }

        // Комнаты игры лежат по одной в файлах <имя комнаты строчными буквами>.bundle. Если папка с ними нашлась, а файла
        // комнаты в ней нет, у игрока версия игры без этой комнаты (например, без обновления Sea of Sorrow).
        // Бой тогда не начинаем: игра не смогла бы загрузить комнату, и экран остался бы чёрным.
        static bool SceneMissing(string scene)
        {
            try { return SceneMissingIn(Path.Combine(Application.streamingAssetsPath, "aa"), scene); }
            catch { return false; }
        }

        static bool SceneMissingIn(string aaDir, string scene)
        {
            if (string.IsNullOrEmpty(scene) || !Directory.Exists(aaDir)) return false;
            bool found = false;
            foreach (var platform in Directory.GetDirectories(aaDir))
            {
                string dir = Path.Combine(platform, "scenes_scenes_scenes");
                if (!Directory.Exists(dir)) continue;
                found = true;
                if (File.Exists(Path.Combine(dir, scene.ToLowerInvariant() + ".bundle"))) return false;
            }
            return found;   // папки с комнатами нет вовсе: не знаем, как устроена эта копия игры, бою не мешаем
        }

        void Flash(string msg)
        {
            flash = msg;
            flashUntil = Time.unscaledTime + 3f;
        }
        // 0.0.64: кокон смерти не должен стоять в бою. Игра ставит его в комнате,
        // имя которой записано в сейве (PlayerData.HeroCorpseScene; CustomSceneManager.Start). Сейв на время боя — как на входе
        // в мод, поэтому кокон из настоящей игры (или оставленный смертью в другом моде) появлялся в комнате своего босса.
        // На время боя запись очищается; после боя слепок сейва возвращает её, кокон в настоящей игре остаётся на месте.
        void HideDeathCocoon(PlayerData pd)
        {
            if (pd == null || string.IsNullOrEmpty(pd.HeroCorpseScene)) return;
            Logger.LogInfo("Fight: the death cocoon the save keeps in " + pd.HeroCorpseScene + " is hidden for the fight (the save gets it back after)");
            pd.HeroCorpseScene = "";
        }

        // 0.0.64: перед боем шёлк обнуляется.
        // Бой из Зала и первый бой пантеона начинаются с пустой катушкой; между боями пантеона шёлк переходит как раньше.
        bool zeroSilkNext;
        BepInEx.Configuration.ConfigEntry<bool> cfgZeroSilk;
        void ZeroSilkAtStart(PlayerData pd)
        {
            bool now = zeroSilkNext; zeroSilkNext = false;
            if (!now || pd == null || cfgZeroSilk == null || !cfgZeroSilk.Value) return;
            int was = pd.silk;
            pd.silk = 0; pd.silkParts = 0;
            SyncHud("fight start: silk set to zero");
            Logger.LogInfo("Fight: silk set to zero at the start (was " + was + ")");
        }

            IEnumerator StartFight(Fight f)
{
    var gm = GameManager.SilentInstance;
    if (gm == null || gm.IsInSceneTransition) { Flash(Loadout.L.T("Сейчас нельзя начать бой", "You can't start a fight now")); yield break; }
    LogCrest("into the fight " + f.Name);
    if (SceneMissing(f.Scene))
    {
        Logger.LogWarning("Fight: the room " + f.Scene + " is not in this copy of the game, the fight is not started (" + f.Name + ")");
        Flash(Loadout.L.T("Этой комнаты нет в твоей версии игры", "Your version of the game does not have this room"));
        yield break;
    }
    bool fromOwnRoom = inRoom && (curScene == SceneHall || curScene == SceneAtrium);
    HallMusicOff();   // комната босса поставит свою музыку
    currentFight = f;
    if (seq != null) seqBinds &= BindMask();   // веригу сняли по дороге: этот забег её не засчитает (DoorBinds.cs)
    yield return FadeTo(1f, 0.3f);
    inRoom = false;
    doors.Clear(); gears.Clear();
    StopWind(); winds.Clear();
    var pd = PlayerData.instance;
    if (fromOwnRoom) FreshStart(pd);   // снаряжение запомнить, здоровье, инструменты и мух вернуть к началу (FreshStart.cs)
    if (pd != null) pd.blackThreadWorld = f.Act3;   // какой акт увидит комната; после боя сейв возвращается
    ResetFightState();
    HideDeathCocoon(pd);   // кокон смерти из настоящей игры в комнате боя не нужен
    ZeroSilkAtStart(pd);   // бой из Зала и пантеон начинаются с пустой катушкой
    ApplyFightPd(f, pd);   // и остальные значения сейва, по которым комната выбирает вступление (BossPatches.cs)
    BindsOnForFight(pd);   // привязки действуют и так (во всей игре): пишем в лог, с чем игрок идёт в бой
    RoomMemoryTake(f);     // память комнаты босса откладывается до конца боя (RoomMemory.cs)
    Logger.LogInfo("Fight: going to " + f.Scene + (f.Act3 ? " (act 3)" : ""));
    FreeHero();
    gm.BeginSceneTransition(new GameManager.SceneLoadInfo
    {
        SceneName = f.Scene,
        EntryGateName = FightGate,
        EntrySkip = true,
        Visualization = GameManager.SceneLoadVisualizations.Default
    });
}

// 0.9.6: сохранение загружено сидя на скамейке, и мод увёл героиню до того, как она проснулась.
// Скамейка игры на это время ставит isKinematic = true (тело не держит пол и не падает), а снимает только пробуждение.
// Без пробуждения флаг оставался до конца игры. Снимаем его перед каждым своим переходом.
internal static void FreeHero()
{
    ClearHazard("before the room change");   // HazardLeft.cs
    var hero = HeroController.SilentInstance;
    if (hero == null) return;
    var rb = hero.GetComponent<Rigidbody2D>();
    if (rb == null || !rb.isKinematic) return;
    rb.isKinematic = false;
    if (self != null) self.Logger.LogInfo("Rooms: the hero was still held by a bench (no gravity, no floor), set free before the room change");
}

void OnSceneLoaded(Scene scene, LoadSceneMode mode)
{
    if (currentFight == null || scene.name != currentFight.Scene) return;
    try
    {
        var go = new GameObject(FightGate);
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1f, 4f);
        col.enabled = false;
        var entry = currentFight.Entry;
        go.transform.position = new Vector3(entry.x, entry.y, 0f);
        SceneManager.MoveGameObjectToScene(go, scene);
        var tp = go.AddComponent<TransitionPoint>();
        tp.alwaysEnterRight = true;
        tp.alwaysEnterLeft = false;
        tp.respawnMarker = go.AddComponent<HazardRespawnMarker>();
        tp.targetScene = "";
        tp.entryPoint = "";
        tp.dontWalkOutOfDoor = true;
        tp.hardLandOnExit = false;
        tp.isADoor = true;
        tp.OnDoorEnter = new UnityEvent();
        tp.Activate();
        Logger.LogInfo("Fight: scene " + scene.name + " loaded, entry gate made at " + entry);
        StartCoroutine(FadeTo(0f, 0.5f));
        FightSceneReady(scene);
    }
    catch (System.Exception e)
    {
        Logger.LogError("Fight: could not make the entry gate: " + e);
    }
}
        void OnDoor(string name)
        {
            Logger.LogInfo("Room: door " + name);
            if (name == "Door_Exit") StartCoroutine(Run(Leave()));
            else if (name == "Door_Hall") StartCoroutine(Run(Goto(SceneHall, null)));
            else if (name == "Door_Atrium") StartCoroutine(Run(Goto(SceneAtrium, "Spawn_Hall")));
            else if (name == "Bench") RestBench();   // RestRoom.cs
            else if (DoorPantheon(name) > 0) OpenPantheonPick(DoorPantheon(name));   // пантеоны 1–4 (Pantheon.cs)
            else if (name.StartsWith("Door_P")) Flash(PantheonTitle(int.TryParse(name.Substring(6), out int fn) ? fn : 0) + Loadout.L.T(" пока закрыта", " is closed for now"));
            else if (name.StartsWith("Statue_"))
                {
                    var f = FindFight(name);
                    if (f != null) OpenPick(f);   // сначала выбор сложности (Difficulty.cs), бой начинает он
                    else Flash(Loadout.L.T("Статуя ", "Statue ") + name.Substring(7) + Loadout.L.T(": боя пока нет", ": no fight yet"));
                }
        }

        // busy держится на всё время входа/выхода, в том числе при раннем выходе из них
        IEnumerator Run(IEnumerator inner)
        {
            int menu = menuTicket;
            busy = true;
            yield return StartCoroutine(inner);
            if (menu == menuTicket) busy = false;   // после выхода в меню busy уже снят и может быть занят новым входом (MenuReset.cs)
        }

        IEnumerator FadeTo(float target, float seconds)
        {
            float start = fade, t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                fade = Mathf.Lerp(start, target, Mathf.Clamp01(t / seconds));
                yield return null;
            }
            fade = target;
        }

        bool loadOk;

        static bool HasSceneIn(AssetBundle b, string name)
        {
            if (b == null) return false;
            foreach (var p in b.GetAllScenePaths())
                if (Path.GetFileNameWithoutExtension(p) == name) return true;
            return false;
        }

        IEnumerator Enter()
        {
            var heroNow = HeroController.instance;
            if (heroNow == null) { Logger.LogWarning("Atrium: no hero (load a save first)"); yield break; }

            yield return FadeTo(1f, 0.3f);

            if (bundle == null)
            {
                string how;
                bundle = LoadRooms(out how);   // файл рядом с DLL, иначе копия изнутри DLL (RoomsBundle.cs)
                if (bundle == null)
                {
                    Logger.LogError("Atrium: the rooms of the mod could not be loaded: " + how);
                    Flash(Loadout.L.T("Комнаты мода не загрузились. Пришли автору файл LogOutput.log", "The mod rooms did not load. Send LogOutput.log to the author"));
                    yield return FadeTo(0f, 0.3f);
                    yield break;
                }
                Logger.LogInfo("Atrium: rooms loaded (" + how + "), scenes: " + string.Join(", ", bundle.GetAllScenePaths()));
            }

            savedHeroPos = heroNow.transform.position;
            BeginSession();   // с этого места сейв защищён (Session.cs)
            sessionFromLoad = false;
            returnScene = GameManager.SilentInstance != null ? GameManager.SilentInstance.sceneName : null;
            WriteExit();      // куда ведёт выход из мода: пригодится, если сейв потом загрузится прямо в Атриум (SceneHost.cs)
            int menu = menuTicket;
            yield return StartCoroutine(GoRoom(SceneAtrium, null));
            if (menu != menuTicket) yield break;   // вышли в меню, пока комната грузилась
            if (!loadOk)
            {
                EndSession("could not enter");
                Flash(Loadout.L.T("Комнаты мода не загрузились. Пришли автору файл LogOutput.log", "The mod rooms did not load. Send LogOutput.log to the author"));
                yield return FadeTo(0f, 0.3f);
                yield break;
            }
            yield return null;
            yield return FadeTo(0f, 0.3f);
            Logger.LogInfo("Atrium: entered, hero at " + (HeroController.instance.transform.position - Offset) + " (was " + savedHeroPos + " in " + returnScene + ")");
            StartCoroutine(Watch());
        }

        bool TryDoorSpawn(string doorName, out Vector3 pos)
        {
            foreach (var d in doors)
                if (d.Name == doorName)
                {
                    pos = new Vector3(d.Center.x, d.Center.y - d.Half.y + 1.8f, 0f);
                    return true;
                }
            pos = default(Vector3);
            return false;
        }

        // Переход из одной нашей комнаты в другую (экран гаснет, старая сцена выгружается, новая грузится)
        IEnumerator Goto(string sceneName, string spawnName)
        {
            if (!HasSceneIn(bundle, sceneName))
            {
                Logger.LogWarning("Room " + sceneName + " is not in the bundle");
                Flash(Loadout.L.T("Комнаты нет в бандле: в Unity нажми 10, потом 5", "This room is not in the bundle: in Unity press 10, then 5"));
                yield break;
            }
            yield return FadeTo(1f, 0.3f);
            int menu = menuTicket;
            yield return StartCoroutine(GoRoom(sceneName, spawnName));   // переход делает сама игра (SceneHost.cs)
            if (menu != menuTicket) yield break;
            if (!loadOk)
            {
                Logger.LogError("Room " + sceneName + ": failed to load, leaving to the game");
                yield return StartCoroutine(Leave());
                yield break;
            }
            yield return null;
            yield return FadeTo(0f, 0.3f);
            Logger.LogInfo("Room: now in " + sceneName + ", hero at " + (HeroController.instance.transform.position - Offset));
            StartCoroutine(Watch());
        }

        IEnumerator Watch()
        {
            // Лог положения героя несколько секунд после входа: стоит ли на полу.
            for (int i = 0; i < 6 && inRoom; i++)
            {
                yield return new WaitForSeconds(0.5f);
                var hero = HeroController.instance;
                if (hero == null) yield break;
                Logger.LogInfo("Atrium: t=" + ((i + 1) * 0.5f) + " hero=" + (hero.transform.position - Offset));
            }
        }

        IEnumerator Leave()
        {
            int menu = menuTicket;
            HallMusicOff();   // музыку поставит настоящая комната
            yield return FadeTo(1f, 0.3f);
            var gm = GameManager.SilentInstance;
            if (string.IsNullOrEmpty(returnScene)) ReadExit();
            inRoom = false;
            curScene = null;
            doors.Clear();
            gears.Clear();
            StopWind(); winds.Clear();
            RestoreSnapshot("leaving the mod");
            // из мода в настоящую комнату ведёт сама игра; дверь на месте входа ставит OnOwnSceneLoaded (SceneHost.cs)
            leavingMod = true;
            Logger.LogInfo("Atrium: leaving to " + returnScene + " " + savedHeroPos);
            float t = 0f;
            while (gm != null && gm.IsInSceneTransition && menu == menuTicket && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            if (menu != menuTicket) yield break;
            bool went = false;
            try
            {
                FreeHero();
                gm.BeginSceneTransition(new GameManager.SceneLoadInfo
                {
                    SceneName = returnScene,
                    EntryGateName = ReturnGate,
                    EntrySkip = true,
                    Visualization = GameManager.SceneLoadVisualizations.Default
                });
                went = true;
            }
            catch (Exception e) { Logger.LogError("Atrium: the game refused the way out: " + e.Message); }
            t = 0f;
            yield return null;
            while (went && menu == menuTicket && t < 25f && (gm.IsInSceneTransition || gm.GameState != GlobalEnums.GameState.PLAYING || HeroController.instance == null
                   || SceneManager.GetActiveScene().name != returnScene))
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            if (menu != menuTicket) yield break;   // вышли в меню: это уже не наш сейв, бандл и сессию не трогаем
            leavingMod = false;
            sessionFromLoad = false;
            EndSession("left the mod");
            // Отпускаем бандл: так файл можно заменить, не закрывая игру, и следующий вход загрузит новую версию
            if (bundle != null) { bundle.Unload(true); bundle = null; }
            yield return null;
            yield return FadeTo(0f, 0.3f);
            Logger.LogInfo("Atrium: left, hero back at " + savedHeroPos + " in " + returnScene);
        }

        GUIStyle flashStyle;

        // Всё, что мод рисует на экране. Вызывает компонент SymphonyOverlay (Perf.cs), и только пока есть что рисовать.
        internal void DrawOverlay()
        {
            if (fade > 0.001f)
            {
                var old = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, fade);
                GUI.depth = -1000;
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = old;
            }
            if (gearWindow != null && gearWindow.Open)
            {
                GUI.depth = -1000;   // окно поверх надписей других модов
                try { gearWindow.Draw(); } catch (Exception e) { Loadout.Host.Caught("Window.Draw", e); }
                return;
            }
            DrawBinds();
            DrawDifficultyTag();
            DrawPantheonTag();
            DrawPick();
            // Надпись мода (почему нельзя войти, итог пантеона и т. п.) видна везде. До 0.0.14 она рисовалась только в комнатах
            // мода. Подсказок у дверей и статуй, «Победа!» и «Поражение» в моде нет.
            bool flashNow = Time.unscaledTime < flashUntil && !string.IsNullOrEmpty(flash);
            if (!flashNow) return;
            if (flashStyle == null)
            {
                flashStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold };
                flashStyle.normal.textColor = Color.white;
            }
            // тёмная подложка из того же текста: в комнате босса фон бывает светлым
            var r = new Rect(0, Screen.height * 0.70f, Screen.width, 50);
            var was = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), flash, flashStyle);
            GUI.color = new Color(1f, 0.85f, 0.4f, 1f);
            GUI.Label(r, flash, flashStyle);
            GUI.color = was;
        }
    }
}
