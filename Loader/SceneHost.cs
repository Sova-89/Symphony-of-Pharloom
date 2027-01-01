// SceneHost.cs: комнаты мода как настоящие комнаты игры (0.0.44, как в Gods of Pharloom —
// идея та же, код свой).
// Раньше Атриум, Зал и комната отдыха подгружались поверх настоящей комнаты игры. Теперь игра грузит их сама:
//  - перехват SceneLoad.BeginRoutine: когда игра просит комнату с нашим именем, вместо поиска среди своих файлов
//    (Addressables «Scenes/имя») она получает сцену из бандла мода; все события загрузки (FetchComplete, WillActivate,
//    ActivationComplete, Complete, StartCalled, Finish) шлются в том же порядке, поэтому игра сама выгружает прошлую
//    комнату, ставит героя на вход и включает экран;
//  - в комнату кладётся то, без чего игра комнату не принимает: управляющий комнатой (CustomSceneManager, копия из бани
//    Song_10 вместе со скамейкой и лужей) и объект TileMap с размерами комнаты;
//  - вход героя — дверь игры (TransitionPoint) на маркере Spawn / двери / статуе;
//  - раз комната настоящая, на скамейке в Атриуме и Зале игра сохраняется, и сейв грузится прямо в них.
// Если мод убрать, сейв, сохранённый на такой скамейке, игра загрузить не сможет (комнаты нет) — так же, как у GoP.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const string RoomGate = "symphony_room_entry";
        const float TileMapSize = 8192f;   // «размер комнаты» для игры: наши комнаты стоят на Offset (3000, 3000)

        string pendingSpawn;     // куда поставить героя в комнате, которая грузится
        bool roomReady;          // комната собрана (BuildRoom), ждём, пока игра поставит героя
        bool leavingMod;         // идём из мода в настоящую комнату игры
        bool sessionFromLoad;    // сессия началась с загрузки сейва прямо в комнату мода

        static bool IsOwnScene(string n) { return n == SceneAtrium || n == SceneHall || n == SceneRest; }

        void InitSceneHost(Harmony h)
        {
            try
            {
                var m = AccessTools.Method(typeof(SceneLoad), "BeginRoutine");
                if (m == null) { Logger.LogError("Rooms: SceneLoad.BeginRoutine was not found, the rooms of the mod will not load"); return; }
                h.Patch(m, prefix: new HarmonyMethod(typeof(Plugin), nameof(BeginRoutinePrefix)));
                SceneManager.sceneLoaded += OnOwnSceneLoaded;
                Logger.LogInfo("Rooms: the game loads the rooms of the mod itself (SceneLoad.BeginRoutine)");
            }
            catch (Exception e) { Logger.LogError("Rooms: could not hook the scene loading: " + e); }
        }

        public static bool BeginRoutinePrefix(SceneLoad __instance, ref IEnumerator __result)
        {
            if ((object)self == null || __instance == null) return true;
            string name;
            try { name = __instance.TargetSceneName; } catch { return true; }
            if (!IsOwnScene(name)) return true;
            __result = self.OwnBeginRoutine(__instance, name);
            return false;
        }

        // Gods of Pharloom вешается на SceneLoad.Begin и грузит все комнаты своей копией загрузчика: наш перехват
        // BeginRoutine тогда не вызывается, комнаты мода ищутся среди файлов игры и переход висит вечно.
        // Для наших комнат его префикс пропускаем, и Begin отрабатывает как в игре. Остальные переходы не трогаем.
        bool gopHooked;
        void HookGop()
        {
            if (gopHooked) return;
            try
            {
                var t = AccessTools.TypeByName("Gods_Of_Pharloom.GodsOfPharloomMod");
                var m = t == null ? null : AccessTools.Method(t, "Prefix", new[] { typeof(SceneLoad) });
                if (m == null) return;
                new Harmony("sova.symphony.gop").Patch(m, prefix: new HarmonyMethod(typeof(Plugin), nameof(GopBeginPrefix)));
                gopHooked = true;
                Logger.LogInfo("Rooms: Gods of Pharloom is installed, its scene loader stays out of the rooms of the mod");
            }
            catch (Exception e) { Logger.LogError("Rooms: could not step around Gods of Pharloom, turn it off to enter the mod: " + e); }
        }

        public static bool GopBeginPrefix(SceneLoad __0, ref bool __result)
        {
            if (__0 == null) return true;
            string name;
            try { name = __0.TargetSceneName; } catch { return true; }
            if (!IsOwnScene(name)) return true;
            // имя текущей комнаты GoP запоминает в том же префиксе: записываем за него
            var f = AccessTools.Field(AccessTools.TypeByName("Gods_Of_Pharloom.GodsOfPharloomMod"), "currentSceneName");
            if (f != null && f.IsStatic) f.SetValue(null, name);
            __result = true;   // пусть идёт обычный SceneLoad.Begin
            return false;
        }

        // все моды уже загружены: GoP может идти в списке после нас
        void Start() { HookGop(); }

        // ---- события SceneLoad (у игры это закрытые поля-делегаты) ----
        static void Fire(SceneLoad load, string ev)
        {
            try
            {
                var f = AccessTools.Field(typeof(SceneLoad), ev);
                var d = f == null ? null : f.GetValue(load) as Delegate;
                if (d != null) d.DynamicInvoke();
            }
            catch (Exception e)
            {
                var inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                if (self != null) self.Logger.LogWarning("Rooms: the game's " + ev + " step failed, going on: " + inner.GetType().Name + ": " + inner.Message);
            }
        }

        static bool LoadFlag(SceneLoad load, string prop)
        {
            try { return (bool)AccessTools.Property(typeof(SceneLoad), prop).GetValue(load, null); }
            catch { return true; }
        }

        // То же, что SceneLoad.BeginRoutine игры, но сцена берётся из бандла мода
        // Отметки времени по шагам загрузки комнаты (0.0.55): цель — переход около 0,4 с, а из ~0,9 с возврата
        // 0,8 с уходит на саму смену комнаты. Чтобы резать не наугад, мод пишет в лог, сколько занял каждый шаг.
        readonly List<KeyValuePair<string, float>> loadMarks = new List<KeyValuePair<string, float>>();
        void LoadMark(string step) { loadMarks.Add(new KeyValuePair<string, float>(step, Time.realtimeSinceStartup)); }
        string LoadMarksNote()
        {
            if (loadMarks.Count < 2) return "";
            var sb = new System.Text.StringBuilder();
            for (int i = 1; i < loadMarks.Count; i++)
                sb.Append(i > 1 ? ", " : "").Append(loadMarks[i].Key).Append(' ').Append(((loadMarks[i].Value - loadMarks[i - 1].Value) * 1000f).ToString("0"));
            return sb.ToString();
        }

        IEnumerator OwnBeginRoutine(SceneLoad load, string name)
        {
            LoadMark("game started the load");
            yield return null;
            float t = 0f;
            while (!LoadFlag(load, "IsFetchAllowed") && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }

            if (bundle == null)
            {
                string how;
                bundle = LoadRooms(out how);
                if (bundle == null) Logger.LogError("Rooms: the rooms of the mod could not be loaded: " + how);
                else Logger.LogInfo("Atrium: rooms loaded (" + how + "), scenes: " + string.Join(", ", bundle.GetAllScenePaths()));
            }
            if (!session)
            {
                // сейв загружен прямо в комнату мода (сохранились на скамейке в Атриуме или Зале)
                BeginSession();
                sessionFromLoad = true;
                pendingSpawn = null;
                ReadExit();
                Logger.LogInfo("Rooms: the save starts inside the mod (" + name + "); the way out leads to " + (returnScene ?? "?") + " " + savedHeroPos);
            }
            roomReady = false;
            LoadMark("fetch allowed");
            if (spaTemplate == null) yield return StartCoroutine(EndPendingPreloads());   // иначе подгрузка бани встанет в очередь за ними
            yield return StartCoroutine(PreloadSpa());   // скамейка, лужа и управляющий комнатой из бани, один раз за запуск
            yield return StartCoroutine(PreloadBackdrop());   // Backdrop.cs: дальний план Главного механизма, один раз за запуск
            yield return StartCoroutine(PreloadRoomMusic(name)); // тема комнаты (HallMusic.cs): грузим заранее и без остановки игры

            LoadMark("preloads");
            AsyncOperation op = null;
            try
            {
                op = SceneManager.LoadSceneAsync(name, LoadSceneMode.Additive);
                if (op != null) op.allowSceneActivation = false;
            }
            catch (Exception e) { Logger.LogError("Rooms: " + name + " did not start loading: " + e.Message); }
            if (op == null) Logger.LogError("Rooms: " + name + " is not in the bundle of the mod");
            t = 0f;
            while (op != null && op.progress < 0.9f && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }
            LoadMark("room file read");
            Fire(load, "FetchComplete");
            // игра заранее подгружает соседние комнаты и держит их «на паузе»; пока они висят, наша сцена не включится
            yield return StartCoroutine(EndPendingPreloads());
            yield return null;
            t = 0f;
            while (!LoadFlag(load, "IsActivationAllowed") && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }

            // догруженные части прошлой комнаты (арены боссов) выгружает сама игра
            IList tempOps = null;
            try
            {
                var f = AccessTools.Field(typeof(SceneLoad), "_tempOps");
                tempOps = f == null ? null : f.GetValue(null) as IList;
                var unload = typeof(SceneAdditiveLoadConditional).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "Unload" && m.GetParameters().Length == 2 && m.GetParameters()[0].ParameterType == typeof(Scene));
                if (unload != null && tempOps != null) unload.Invoke(null, new object[] { SceneManager.GetActiveScene(), tempOps });
            }
            catch (Exception e) { Logger.LogWarning("Rooms: extra parts of the last room were not unloaded: " + e.Message); }

            LoadMark("activation allowed");
            Fire(load, "WillActivate");
            if (op != null)
            {
                op.allowSceneActivation = true;
                t = 0f;
                while (!op.isDone && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }
            }
            LoadMark("room switched on and built");
            Fire(load, "ActivationComplete");   // игра выгружает прошлую комнату и читает размеры новой
            if (tempOps != null)
            {
                var wait = new List<object>();
                foreach (var o in tempOps) wait.Add(o);
                foreach (var o in wait) { var en = o as IEnumerator; if (en != null) yield return en; }
                try { tempOps.Clear(); } catch { }
            }
            LoadMark("last room unloaded");
            Fire(load, "Complete");             // игра находит управляющего комнатой и начинает комнату
            yield return null;
            Fire(load, "StartCalled");
            try
            {
                var clean = AccessTools.Method(AccessTools.TypeByName("ScenePreloader"), "Cleanup");
                if (clean != null) clean.Invoke(null, null);
            }
            catch (Exception e) { Logger.LogWarning("Rooms: preloader cleanup failed: " + e.Message); }
            try { AccessTools.Property(typeof(SceneLoad), "IsFinished").SetValue(load, true, null); }
            catch (Exception e) { Logger.LogWarning("Rooms: could not mark the load finished: " + e.Message); }
            LoadMark("game started the room");
            Fire(load, "Finish");               // игра ставит героя и включает экран
        }

        IEnumerator EndPendingPreloads()
        {
            IEnumerator end = null;
            try
            {
                var type = AccessTools.TypeByName("ScenePreloader");
                var has = type == null ? null : AccessTools.Property(type, "HasPendingOperations");
                var force = type == null ? null : AccessTools.Method(type, "ForceEndPendingOperations");
                if (has != null && force != null && (bool)has.GetValue(null, null)) end = force.Invoke(null, null) as IEnumerator;
            }
            catch (Exception e) { Logger.LogWarning("Rooms: pending preloads were not ended: " + e.Message); }
            if (end != null) yield return StartCoroutine(end);
        }

        // Наша сцена загрузилась (до первого кадра): собираем комнату
        void OnOwnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (leavingMod && scene.name == returnScene)
            {
                try
                {
                    MakeGate(scene, ReturnGate, savedHeroPos);
                    Logger.LogInfo("Return: scene " + scene.name + " loaded, gate made at " + savedHeroPos);
                }
                catch (Exception e) { Logger.LogError("Return: could not make the gate: " + e); }
                return;
            }
            if (!IsOwnScene(scene.name)) return;
            try { BuildRoom(scene); }
            catch (Exception e) { Logger.LogError("Room " + scene.name + ": could not be set up: " + e); }
        }

        // Разбирает маркеры комнаты, ставит дверь входа, управляющего комнатой, скамейку, лужу, рычаги
        void BuildRoom(Scene scene)
        {
            string sceneName = scene.name;
            roomScene = scene;
            curScene = sceneName;
            dropWritesAlso = null;
            dropWritesScene = null;   // комната боя выгружена

            doors.Clear();
            gears.Clear();
            StopWind(); winds.Clear();
            hasCamBounds = false;
            RestClear();
            if (sceneName == SceneHall) DressHallDoor(scene);              // HallDoor.cs: до разбора маркеров, дверь сдвигается
            var spawns = new Dictionary<string, Vector3>();
            foreach (var r in scene.GetRootGameObjects())
            {
                r.transform.position += Offset;
                foreach (var t in r.GetComponentsInChildren<Transform>(true))
                {
                    var n = t.name;
                    var p = t.position;
                    var s = t.lossyScale;
                    if (n == "Spawn" || n.StartsWith("Spawn_")) spawns[n] = p;
                    else if (n == "CameraBounds")
                    {
                        camBounds = new Rect(p.x - s.x * 0.5f, p.y - s.y * 0.5f, s.x, s.y);
                        hasCamBounds = true;
                    }
                    else if (n.StartsWith("Gear_"))
                    {
                        int num;
                        int.TryParse(n.Substring(5), out num);
                        float size = Mathf.Max(0.5f, Mathf.Abs(s.x));
                        gears.Add(new Gear { T = t, Speed = (num % 2 == 0 ? 1f : -1f) * 20f / size });
                    }
                    else if (n.StartsWith("Wind_"))
                        winds.Add(new Rect(p.x - s.x * 0.5f, p.y - s.y * 0.5f, s.x, s.y));
                    else if (n == "Bench" || (sceneName == SceneRest && n == "Silk_Pool")) RestMarker(n, p, s);   // RestRoom.cs
                    else if (n.StartsWith("Statue_") && FindFight(n) == null) { }   // статуя без боя: не дверь, ни подсказки, ни окошка
                    else if (n.StartsWith("Door_") || n.StartsWith("Statue_"))
                        doors.Add(new Door { Name = n, Center = new Vector2(p.x, p.y), Half = new Vector2(Mathf.Abs(s.x) * 0.5f, Mathf.Abs(s.y) * 0.5f) });
                }
            }

            FixGround(scene);   // RoomGround.cs: твёрдые края по рисунку

            string spawnName = pendingSpawn;
            Vector3 sp = default(Vector3);
            string how = "marker";
            if (spawnName != null && spawns.TryGetValue(spawnName, out sp)) { }
            else if (spawnName != null && spawnName.StartsWith("Spawn_") && TryDoorSpawn("Door_" + spawnName.Substring(6), out sp)) how = "door";
            else if (spawnName != null && spawnName.StartsWith("At_") && TryDoorSpawn(spawnName.Substring(3), out sp)) how = "statue";
            else if (!spawns.TryGetValue("Spawn", out sp)) { sp = Offset + new Vector3(0f, 2f, 0f); how = "default"; }
            spawnWorld = sp;

            AddSceneManager(scene);
            PlaceBackdrop(scene, sceneName, hasCamBounds, camBounds);   // Backdrop.cs
            AddTileMap(scene);
            MakeGate(scene, RoomGate, spawnWorld);

            if (sceneName == SceneHall) BuildLevers(scene); else levers.Clear();
            if (sceneName == SceneHall) BuildPortraits(scene);             // StatuePortraits.cs: фигуры боссов из журнала игры
            if (sceneName == SceneAtrium) BuildDoorBacks(scene);           // DoorBackdrop.cs: фон из жгутов шёлка и когти за дверями
            if (sceneName == SceneAtrium) BuildDoorBinds(scene);           // DoorBinds.cs: вериги, с которыми пройдены симфонии
            exitWalk = false;
            if (sceneName == SceneAtrium) BuildExitPath(scene);            // ExitPath.cs: выход без двери, в красный свет
            if (PlaceBench()) doors.RemoveAll(d => d.Name == "Bench");   // SpaPool.cs: настоящая скамейка на маркер Bench
            if (sceneName == SceneRest) RestRoomLoaded();
            RoomCameraBuilt(scene);   // RoomCamera.cs
            HallMusicOn(sceneName);
            Logger.LogInfo("Room " + sceneName + ": spawn=" + how + " " + (spawnWorld - Offset)
                + " camBounds=" + hasCamBounds + " interactables=" + doors.Count + " gears=" + gears.Count);
            inRoom = true;
            upWasDown = true;
            lastNear = "";
            roomReady = true;
            StartCoroutine(RoomSafety(scene));
        }

        // Управляющий комнатой: копия из бани (SpaPool.cs кладёт её в шаблон). Без него игра не начинает комнату.
        void AddSceneManager(Scene scene)
        {
            try
            {
                // цвет и свет комнаты: управляющий из комнаты-источника фона (Cog_08), если фон включён и подгрузился (Backdrop.cs), иначе из бани
                var src = BackdropSceneManager();
                bool cogLook = src != null;
                if (src == null) src = spaTemplate != null ? spaTemplate.transform.Find("_SceneManager") : null;
                GameObject go;
                if (src == null)
                {
                    // запасной вариант: пустой управляющий комнатой (баня не подгрузилась)
                    Logger.LogWarning("Rooms: no scene manager to copy (the bath did not preload), an empty one is made; the room may look or sound wrong");
                    go = new GameObject("_SceneManager");
                    go.SetActive(false);
                    go.tag = "SceneManager";
                    go.AddComponent<CustomSceneManager>();
                }
                else go = Instantiate(src.gameObject);
                go.name = "_SceneManager";
                if (cogLook) Logger.LogInfo("Rooms: colour and light of the room are taken from " + BackdropScene);
                SceneManager.MoveGameObjectToScene(go, scene);
                var sm = go.GetComponent<CustomSceneManager>();
                if (sm != null)
                {
                    // зона на карте: Cogwork Core; музыка: тема, выбранная для комнаты
                    try
                    {
                        var fz = AccessTools.Field(typeof(CustomSceneManager), "mapZone");
                        if (fz != null && Enum.IsDefined(fz.FieldType, "COG_CORE")) fz.SetValue(sm, Enum.Parse(fz.FieldType, "COG_CORE"));
                        NameRoomInSave(sm);   // в слоте сохранения: Красное видение (ReturnSpot.cs)
                    }
                    catch (Exception e) { Logger.LogWarning("Rooms: map zone was not set: " + e.Message); }
                    try
                    {
                        RoomManagerMusic(sm, scene.name);   // HallMusic.cs
                    }
                    catch (Exception e) { Logger.LogWarning("Rooms: room music was not set: " + e.Message); }
                    RedLook(sm);
                }
                go.SetActive(true);
            }
            catch (Exception e) { Logger.LogWarning("Rooms: scene manager was not added: " + e.Message); }
        }

        // Свет и цвет комнаты как в Красном воспоминании (числа из его управляющего комнатой, Memory_Red)
        void RedLook(CustomSceneManager sm)
        {
            try
            {
                var t = typeof(CustomSceneManager);
                int done = 0;
                done += SetLook(t, sm, "darknessLevel", 0);
                done += SetLook(t, sm, "saturation", 0.72f);
                done += SetLook(t, sm, "defaultColor", new Color(0.838f, 0.754f, 0.647f, 1f));
                done += SetLook(t, sm, "defaultIntensity", 0.8f);
                done += SetLook(t, sm, "heroLightColor", new Color(1f, 0.947f, 0.853f, 0.228f));
                done += SetLook(t, sm, "heroSaturationOffset", 0f);
                done += SetLook(t, sm, "blurPlaneVibranceOffset", 0.8f);
                Logger.LogInfo("Rooms: light of the room set as in the red memory, values set: " + done + " of 7; darkness 0");
            }
            catch (Exception e) { Logger.LogWarning("Rooms: light of the room was not set: " + e.Message); }
        }

        static int SetLook(Type t, object sm, string name, object value)
        {
            var f = AccessTools.Field(t, name);
            if (f == null) return 0;
            try { f.SetValue(sm, f.FieldType.IsEnum ? Enum.ToObject(f.FieldType, value) : Convert.ChangeType(value, f.FieldType)); return 1; }
            catch
            {
                try { f.SetValue(sm, value); return 1; } catch { return 0; }
            }
        }

        // Объект TileMap: по нему игра узнаёт размеры комнаты. Выключен: рисовать и строить ему нечего.
        void AddTileMap(Scene scene)
        {
            try
            {
                var type = AccessTools.TypeByName("tk2dTileMap");
                if (type == null) { Logger.LogWarning("Rooms: tk2dTileMap type not found"); return; }
                var go = new GameObject("TileMap");
                go.SetActive(false);
                SceneManager.MoveGameObjectToScene(go, scene);
                go.tag = "TileMap";
                var tm = go.AddComponent(type);
                AccessTools.Field(type, "width").SetValue(tm, (int)TileMapSize);
                AccessTools.Field(type, "height").SetValue(tm, (int)TileMapSize);
            }
            catch (Exception e) { Logger.LogWarning("Rooms: tile map was not added: " + e.Message); }
        }

        // Страховка: если после загрузки герой оказался вне комнаты (не нашлась точка возрождения), ставим его на вход
        IEnumerator RoomSafety(Scene scene)
        {
            float t = 0f;
            var gm = GameManager.SilentInstance;
            while (t < 20f && (gm == null || gm.IsInSceneTransition || gm.GameState != GlobalEnums.GameState.PLAYING || HeroController.instance == null))
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
            var hero = HeroController.instance;
            if (hero == null || !inRoom || roomScene != scene) yield break;
            var hp = hero.transform.position;
            bool outside = hasCamBounds
                ? hp.x < camBounds.xMin - 5f || hp.x > camBounds.xMax + 5f || hp.y < camBounds.yMin - 5f || hp.y > camBounds.yMax + 5f
                : (hp - spawnWorld).magnitude > 500f;
            if (!outside) yield break;
            Logger.LogWarning("Room " + scene.name + ": the hero was put outside the room at " + hp + ", moved to the entry");
            var rb = hero.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
            hero.transform.position = new Vector3(spawnWorld.x, spawnWorld.y, hp.z);
        }

        // Переход в комнату мода: его делает сама игра. Ждём, пока комната соберётся и игра поставит героя.
        IEnumerator GoRoom(string sceneName, string spawnName)
        {
            loadOk = false;
            int menu = menuTicket;   // вышли в меню: переход больше не наш (MenuReset.cs)
            var gm = GameManager.SilentInstance;
            if (gm == null) { Logger.LogError("Room " + sceneName + ": no game"); yield break; }
            if (bundle == null)
            {
                string how;
                bundle = LoadRooms(out how);
                if (bundle != null) Logger.LogInfo("Atrium: rooms loaded (" + how + "), scenes: " + string.Join(", ", bundle.GetAllScenePaths()));
            }
            if (bundle == null || !HasSceneIn(bundle, sceneName)) { Logger.LogError("Room " + sceneName + " is not in the bundle"); yield break; }
            float t = 0f;
            while (gm.IsInSceneTransition && menu == menuTicket && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            if (menu != menuTicket) yield break;
            pendingSpawn = spawnName;
            roomReady = false;
            inRoom = false;
            doors.Clear(); gears.Clear(); StopWind(); winds.Clear();
            loadMarks.Clear();
            LoadMark("start");
            FastEntryBegin();   // паузы входа игры не нужны: экран чёрный (FastEntry.cs)
            try
            {
                FreeHero();
                gm.BeginSceneTransition(new GameManager.SceneLoadInfo
                {
                    SceneName = sceneName,
                    EntryGateName = RoomGate,
                    EntrySkip = true,
                    Visualization = GameManager.SceneLoadVisualizations.Default
                });
            }
            catch (Exception e) { FastEntryEnd(); Logger.LogError("Room " + sceneName + ": the game refused the transition: " + e.Message); yield break; }
            t = 0f; float note = 3f;
            while (menu == menuTicket && t < 25f && (!roomReady || gm.IsInSceneTransition || gm.GameState != GlobalEnums.GameState.PLAYING || HeroController.instance == null))
            {
                t += Time.unscaledDeltaTime;
                if (t >= note)
                {
                    note += 3f;
                    var h = HeroController.instance;
                    Logger.LogWarning("Room " + sceneName + ": still waiting, " + t.ToString("0") + " s: room built " + roomReady + ", transition " + gm.IsInSceneTransition
                        + ", hero " + (h == null ? "none" : "at " + h.transform.position) + "; " + TimeNote());
                }
                yield return null;
            }
            if (menu != menuTicket) yield break;
            FastEntryEnd();
            if (!roomReady) { Logger.LogError("Room " + sceneName + ": did not load"); yield break; }
            LoadMark("hero placed, play");
            ClearHazard("in " + sceneName);   // HazardLeft.cs
            SyncDarkness("on entering " + sceneName);   // темнота прошлой комнаты на экране не остаётся (TimeGuard.cs)
            Logger.LogInfo("Rooms: " + sceneName + " took " + ((loadMarks[loadMarks.Count - 1].Value - loadMarks[0].Value) * 1000f).ToString("0") + " ms; by step, ms: " + LoadMarksNote()
                + "; entry pauses of the game skipped: " + entryWaitsCut + "; " + "time x" + Time.timeScale.ToString("0.##"));
            var cc = GameCameras.instance != null ? GameCameras.instance.cameraController : null;
            if (cc != null) { RoomCameraLimits(cc); RoomCameraSnap(cc); }   // RoomCamera.cs
            loadOk = true;
        }

        // ---- куда ведёт выход из мода: помним между запусками игры (сейв может начинаться прямо в Атриуме) ----
        string ExitFile { get { return Path.Combine(BepInEx.Paths.ConfigPath, "sova.symphony.exit.txt"); } }

        void WriteExit()
        {
            try
            {
                int slot = SlotNow();
                var lines = File.Exists(ExitFile) ? File.ReadAllLines(ExitFile).Where(l => !l.StartsWith(slot + "|")).ToList() : new List<string>();
                var c = System.Globalization.CultureInfo.InvariantCulture;
                lines.Add(slot + "|" + returnScene + "|" + savedHeroPos.x.ToString("0.###", c) + "|" + savedHeroPos.y.ToString("0.###", c));
                File.WriteAllLines(ExitFile, lines.ToArray());
            }
            catch (Exception e) { Logger.LogWarning("Rooms: the way out was not written: " + e.Message); }
        }

        void ReadExit()
        {
            returnScene = null;
            try
            {
                int slot = SlotNow();
                var c = System.Globalization.CultureInfo.InvariantCulture;
                if (File.Exists(ExitFile))
                    foreach (var l in File.ReadAllLines(ExitFile))
                    {
                        var p = l.Split('|');
                        if (p.Length < 4 || p[0] != slot.ToString() || IsOwnScene(p[1]) || p[1].Length == 0) continue;
                        returnScene = p[1];
                        savedHeroPos = new Vector3(float.Parse(p[2], c), float.Parse(p[3], c), 0f);
                    }
            }
            catch (Exception e) { Logger.LogWarning("Rooms: the way out was not read: " + e.Message); }
            if (string.IsNullOrEmpty(returnScene))
            {
                // запасной выход: начало игры, место у входа в Мшистый грот
                returnScene = "Tut_01";
                savedHeroPos = new Vector3(47.94f, 4.57f, 0f);
            }
        }

        // Игра при загрузке сейва сверяет точку возрождения со своим списком комнат (SceneTeleportMap) и, не найдя её,
        // молча ставит героя в начало игры (Tut_01). Поэтому скамейки Атриума и Зала записываем в этот список.
        bool respawnPointsDone;
        const string BenchMarker = "RestBench";   // имя скамейки = имя точки возрождения в сейве

        void RegisterRespawnPoints()
        {
            if (respawnPointsDone) return;
            try
            {
                var type = AccessTools.TypeByName("SceneTeleportMap");
                var add = type == null ? null : AccessTools.Method(type, "AddRespawnPoint", new[] { typeof(string), typeof(string) });
                var inst = type == null ? null : AccessTools.Property(type, "Instance");
                if (add == null || inst == null) { respawnPointsDone = true; Logger.LogWarning("Rooms: the game's room list was not found, a save made on a bench of the mod will start in Tut_01"); return; }
                if (!(inst.GetValue(null, null) as UnityEngine.Object)) return;   // список ещё не загружен: попробуем позже
                add.Invoke(null, new object[] { SceneAtrium, BenchMarker });
                add.Invoke(null, new object[] { SceneHall, BenchMarker });
                respawnPointsDone = true;
                Logger.LogInfo("Rooms: the benches of the Atrium and the Hall are known to the game as respawn points");
            }
            catch (Exception e) { respawnPointsDone = true; Logger.LogWarning("Rooms: respawn points were not registered: " + e.Message); }
        }

        // Можно ли игре сохраниться сейчас: только в Атриуме и Зале, вне боя и пантеона (SavePrefix в Session.cs)
        static bool SaveAllowedInMod()
        {
            var p = self;
            if ((object)p == null) return false;
            return p.inRoom && (p.curScene == SceneAtrium || p.curScene == SceneHall) && p.currentFight == null && p.seq == null
                && !p.returning && !p.leavingMod && !p.restPending;
        }
    }
}
