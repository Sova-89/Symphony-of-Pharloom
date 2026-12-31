// SpaPool.cs: настоящая лужа из бани Цитадели (сцена Song_10) в комнате отдыха: копия, лечение чуть быстрее.
// Перед первым входом в комнату отдыха мод на мгновение подгружает Song_10 (Addressables, ключ «Scenes/Song_10», как грузит сама игра),
// сразу выключает всю сцену, копирует Spa Region (FSM «Spa Region» и «Heal HP», свечение, пар, рябь, всплеск, звук),
// воду StillWater и поверхность Surface Water Region в свой шаблон и выгружает сцену. Шаблон живёт до выхода из игры.
// В комнате копия ставится на место маркера Silk_Pool (по ширине маркера), серый куб прячется.
// Лечение быстрее: все Wait в FSM «Heal HP» (и в «Spa Region») делятся на PoolHealSpeed.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const string SpaScene = "Song_10";
        const float SpaSurfaceY = 49.84f;   // уровень воды в Song_10 (Surface Water Region)
        const float PoolZoneMargin = 0.3f;  // зоны плавания и лечения шире маркера на столько (в игре они тоже шире чаши)
        float spaZoneMinX, spaZoneMaxX;     // зона плавания поставленной лужи, по x
        const float PoolHealSpeed = 1.6f;   // во сколько раз быстрее лечит, чем в игре
        static readonly string[] SpaParts = { "Spa Region", "StillWater", "Surface Water Region", "RestBench", "_SceneManager" };
        static readonly string[] PoolParts = { "Spa Region", "StillWater", "Surface Water Region" };

        GameObject spaTemplate;     // выключенный шаблон (DontDestroyOnLoad)
        bool spaTried, spaLoading;
        GameObject spaInRoom;       // копия в текущей комнате отдыха

        // Один раз за запуск: достать лужу из Song_10
        IEnumerator PreloadSpa()
        {
            if (spaTried) yield break;
            spaTried = true;
            object handle = null;
            Type addr = Type.GetType("UnityEngine.AddressableAssets.Addressables, Unity.Addressables");
            if (addr == null) { Logger.LogWarning("Spa: Addressables not found, the pool stays simple"); yield break; }
            try
            {
                var load = addr.GetMethods(BindingFlags.Public | BindingFlags.Static).FirstOrDefault(m => m.Name == "LoadSceneAsync"
                    && !m.IsGenericMethodDefinition && m.GetParameters().Length >= 2
                    && m.GetParameters()[0].ParameterType == typeof(object) && m.GetParameters()[1].ParameterType == typeof(LoadSceneMode));
                if (load == null) { Logger.LogWarning("Spa: LoadSceneAsync(key, mode) not found"); yield break; }
                var ps = load.GetParameters();
                var args = new object[ps.Length];
                args[0] = "Scenes/" + SpaScene; args[1] = LoadSceneMode.Additive;
                for (int i = 2; i < ps.Length; i++)
                    args[i] = ps[i].ParameterType == typeof(bool) ? (object)true
                        : ps[i].ParameterType == typeof(int) ? (object)100
                        : ps[i].HasDefaultValue && ps[i].DefaultValue != null ? ps[i].DefaultValue : Activator.CreateInstance(ps[i].ParameterType);
                spaLoading = true;
                SceneManager.sceneLoaded += OnSpaSceneLoaded;
                handle = load.Invoke(null, args);
            }
            catch (Exception e) { Logger.LogWarning("Spa: could not start loading " + SpaScene + ": " + e.Message); Cleanup(); yield break; }

            var isDone = handle.GetType().GetProperty("IsDone");
            float t = 0f;
            while (t < 15f && !(bool)isDone.GetValue(handle)) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null;   // sceneLoaded уже отработал: сцена выключена, шаблон снят
            Cleanup();
            if (spaTemplate == null) Logger.LogWarning("Spa: the pool was not copied from " + SpaScene + " (" + t.ToString("0.0") + " s)");

            // выгрузить Song_10
            try
            {
                var unload = addr.GetMethods(BindingFlags.Public | BindingFlags.Static).FirstOrDefault(m => m.Name == "UnloadSceneAsync"
                    && m.GetParameters().Length >= 1 && m.GetParameters()[0].ParameterType == handle.GetType());
                if (unload != null)
                {
                    var ps = unload.GetParameters();
                    var args = new object[ps.Length];
                    args[0] = handle;
                    for (int i = 1; i < ps.Length; i++)
                        args[i] = ps[i].ParameterType == typeof(bool) ? (object)true
                            : ps[i].HasDefaultValue && ps[i].DefaultValue != null ? ps[i].DefaultValue : Activator.CreateInstance(ps[i].ParameterType);
                    unload.Invoke(null, args);
                }
                else
                {
                    var sc = SceneManager.GetSceneByName(SpaScene);
                    if (sc.IsValid() && sc.isLoaded) SceneManager.UnloadSceneAsync(sc);
                }
            }
            catch (Exception e) { Logger.LogWarning("Spa: " + SpaScene + " was not unloaded: " + e.Message); }

            void Cleanup() { spaLoading = false; SceneManager.sceneLoaded -= OnSpaSceneLoaded; }
        }

        // Сцена Song_10 загрузилась: до первого кадра всё выключаем и копируем лужу
        void OnSpaSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!spaLoading || scene.name != SpaScene) return;
            try
            {
                var roots = scene.GetRootGameObjects();
                foreach (var r in roots) r.SetActive(false);
                var tpl = new GameObject("Symphony Spa Template");
                tpl.SetActive(false);
                DontDestroyOnLoad(tpl);
                int n = 0;
                foreach (var part in SpaParts)
                {
                    var src = roots.FirstOrDefault(r => r.name == part);
                    if (src == null) { Logger.LogWarning("Spa: no " + part + " in " + SpaScene); continue; }
                    var c = Instantiate(src, tpl.transform, true);
                    c.name = part;
                    n++;
                }
                if (n == 0) { Destroy(tpl); return; }
                spaTemplate = tpl;
                Logger.LogInfo("Spa: pool copied from " + SpaScene + " (" + n + " parts)");
            }
            catch (Exception e) { Logger.LogWarning("Spa: copy failed: " + e.Message); }
        }

        // Комната отдыха загружена: поставить лужу на место Silk_Pool. true, если поставили
        bool PlaceSpa()
        {
            if (spaInRoom != null) { Destroy(spaInRoom); spaInRoom = null; }
            if (spaTemplate == null || !hasPool) return false;
            try
            {
                var region = spaTemplate.transform.Find("Spa Region");
                var water = spaTemplate.transform.Find("StillWater");
                if (region == null) return false;
                // ширина: вода игры (StillWater) ужимается до ширины маркера
                float srcW = water != null ? Mathf.Abs(water.lossyScale.x) : 13.24f;
                float k = Mathf.Clamp(poolRect.width / srcW, 0.3f, 3f);
                // Хорнет стояла на дне вместо плавания. Замер по файлам: в бане игры зона плавания
                // (коробка Surface Water Region, x 61,59..73,32) шире чаши (63..73) и закрывает её от стенки до стенки.
                // У нас до 0.0.49 всё ставилось по точке объекта Spa Region (x 67,91), а центр воды у игры на 67,46, и зоны
                // ужимались как картинка воды. В тестовой комнате (яма x -9,68..3,81) зона плавания вышла -9,43..2,65:
                // справа 1,16 ямы без воды — там Хорнет выпадала из воды на невидимое дно и стояла на нём.
                // Теперь всё ставится по центру воды, а зоны (плавание, лечение) растянуты на всю ширину маркера с запасом.
                float srcCx = 67.455f, srcZoneW = 11.73f;
                var swr = spaTemplate.transform.Find("Surface Water Region");
                var swrCol = swr != null ? swr.GetComponent<BoxCollider2D>() : null;
                if (swrCol != null)
                {
                    srcCx = swr.position.x + swrCol.offset.x * swr.lossyScale.x;
                    srcZoneW = Mathf.Abs(swrCol.size.x * swr.lossyScale.x);
                }
                float kZone;
                SpaZone(poolRect.center.x, poolRect.width, srcZoneW, out kZone, out spaZoneMinX, out spaZoneMaxX);
                var anchorSrc = new Vector2(srcCx, SpaSurfaceY);
                var anchorDst = new Vector2(poolRect.center.x, poolRect.yMax);

                var root = new GameObject("Symphony Spa");
                SceneManager.MoveGameObjectToScene(root, roomScene);
                foreach (Transform part in spaTemplate.transform)
                {
                    if (Array.IndexOf(PoolParts, part.name) < 0) continue;   // скамейку ставит PlaceBench
                    var c = Instantiate(part.gameObject, root.transform, true);
                    c.name = part.name;
                    var d = (Vector2)part.position - anchorSrc;
                    float kk = part.name == "StillWater" ? k : kZone;   // картинка воды — по маркеру, зоны — шире
                    c.transform.position = new Vector3(anchorDst.x + d.x * kk, anchorDst.y + d.y, part.position.z);
                    var s = c.transform.localScale; c.transform.localScale = new Vector3(s.x * kk, s.y, s.z);
                    NoMaggots(c);           // до включения, пока Start у воды не отработал
                    c.SetActive(true);
                }
                spaInRoom = root;
                if (water != null) DressPool(root.transform.Find("StillWater"));

                // серый куб маркера больше не нужен
                foreach (var r in roomScene.GetRootGameObjects())
                    foreach (var t in r.GetComponentsInChildren<Transform>(true))
                        if (t.name == "Silk_Pool") foreach (var rend in t.GetComponents<Renderer>()) rend.enabled = false;

                // хилл быстрее
                int waits = 0; string was = "";
                foreach (var f in root.GetComponentsInChildren<PlayMakerFSM>(true))
                {
                    if (f.FsmName != "Heal HP" && f.FsmName != "Spa Region") continue;
                    foreach (var st in f.FsmStates)
                        foreach (var a in st.Actions)
                            if (a is Wait w && w.time != null && w.time.Value > 0f)
                            {
                                if (was.Length < 200) was += f.FsmName + "/" + st.Name + " " + w.time.Value.ToString("0.###") + "; ";
                                w.time.Value /= PoolHealSpeed; waits++;
                            }
                }
                Logger.LogInfo("Spa: pool placed at " + anchorDst + ", water x" + k.ToString("0.00") + ", zones x" + kZone.ToString("0.00")
                    + "; swim zone x " + spaZoneMinX.ToString("0.00") + ".." + spaZoneMaxX.ToString("0.00") + " (pool " + poolRect.xMin.ToString("0.00") + ".." + poolRect.xMax.ToString("0.00")
                    + "); waits sped up x" + PoolHealSpeed + ": " + waits + " (" + was + ")");
                return true;
            }
            catch (Exception e)
            {
                Logger.LogWarning("Spa: placing failed, simple pool instead: " + e.Message);
                if (spaInRoom != null) { Destroy(spaInRoom); spaInRoom = null; }
                return false;
            }
        }
    
        // У воды игры есть MaggotRegion: личинки включаются по зоне карты (mapZoneMask). Лужа ставится сразу при загрузке комнаты,
        // когда игра ещё может считать зоной комнату прошлого боя. После Гроала это Желчные воды: лужа вешала личинок.
        // Здесь личинки у лужи выключены всегда: сам компонент (его Start не подпишется на вход в воду) и его ответ IsActive.
        void NoMaggots(GameObject part)
        {
            foreach (var m in part.GetComponentsInChildren<MaggotRegion>(true))
            {
                m.enabled = false;
                string was = "?";
                try
                {
                    was = m.IsActive.ToString();
                    HarmonyLib.AccessTools.Field(typeof(MaggotRegion), "overrideActive")
                        .SetValue(m, new TeamCherry.SharedUtils.OverrideBool { IsEnabled = true, Value = false });
                }
                catch (Exception e) { Logger.LogWarning("Spa: the maggot switch was not set: " + e.Message); }
                var gm = GameManager.SilentInstance;
                Logger.LogInfo("Spa: maggots of the water are off on " + part.name + " (map zone " + (gm != null ? gm.GetCurrentMapZone() : "?")
                    + ", would have been on: " + was + ")");
            }
        }

        // Зона плавания для лужи шириной poolW с центром poolCx: во сколько раз растянуть зону игры (шириной srcZoneW)
        // и где окажутся её края. Отдельной функцией, чтобы стенд мог проверить числа.
        internal static void SpaZone(float poolCx, float poolW, float srcZoneW, out float kZone, out float minX, out float maxX)
        {
            kZone = Mathf.Clamp((poolW + PoolZoneMargin) / srcZoneW, 0.3f, 3f);
            minX = poolCx - srcZoneW * kZone * 0.5f;
            maxX = poolCx + srcZoneW * kZone * 0.5f;
        }

        // ===== Что Хорнет делает в луже (для лога, 0.0.50) =====
        // Плавать её заставляет сама игра (SurfaceWaterRegion → HeroWaterController); мод только смотрит и пишет в лог,
        // когда она вошла в воду, вышла из неё, или стоит в яме, а не плывёт — с числами, по которым видно почему.
        HeroWaterController heroWater;
        bool spaWasInWater, spaDryNoted;
        float spaDryFor;

        void SpaWatch(HeroController hero)
        {
            if (!spaActive || hero == null) return;
            if (heroWater == null) heroWater = hero.GetComponent<HeroWaterController>();
            if (heroWater == null) return;
            bool inWater = heroWater.IsInWater;
            if (inWater != spaWasInWater)
            {
                spaWasInWater = inWater; spaDryFor = 0f; spaDryNoted = false;
                Logger.LogInfo("Spa: the hero " + (inWater ? "swims" : "is out of the water") + SpaNote(hero));
            }
            var p = hero.transform.position;
            // стоя на полу комнаты, она на 1,57 выше края лужи; ниже 1,2 — значит, уже в яме
            bool inPit = p.x > poolRect.xMin && p.x < poolRect.xMax && p.y < poolRect.yMax + 1.2f;
            if (inWater || !inPit) { spaDryFor = 0f; if (!inPit) spaDryNoted = false; return; }
            spaDryFor += Time.deltaTime;
            if (spaDryFor < 0.5f || spaDryNoted) return;
            spaDryNoted = true;
            Logger.LogWarning("Spa: the hero is in the pool but does not swim" + SpaNote(hero));
        }

        string SpaNote(HeroController hero)
        {
            try
            {
                var p = hero.transform.position; var pd = PlayerData.instance;
                return " (hero " + p.x.ToString("0.00") + ", " + p.y.ToString("0.00") + "; water mark y " + poolRect.yMax.ToString("0.00")
                    + ", swims at y " + (poolRect.yMax + 0.4f).ToString("0.00") + ", entry refused below y " + (poolRect.yMax - 0.1f).ToString("0.00") + " near the sides"
                    + "; swim zone x " + spaZoneMinX.ToString("0.00") + ".." + spaZoneMaxX.ToString("0.00")
                    + "; on ground " + hero.cState.onGround + ", invincible " + (pd != null && pd.isInvincible) + ")";
            }
            catch (Exception) { return ""; }
        }

        // ===== Скамейка: RestBench из той же бани, как в Gods of Pharloom (у них из Peak_12) =====
        GameObject benchInRoom;

        // Поставить игровую скамейку на маркер Bench. true, если поставили
        bool PlaceBench()
        {
            if (benchInRoom != null) { Destroy(benchInRoom); benchInRoom = null; }
            if (spaTemplate == null || !hasBench) return false;
            var src = spaTemplate.transform.Find("RestBench");
            if (src == null) return false;
            try
            {
                var b = Instantiate(src.gameObject);
                b.name = BenchMarker;   // под этим именем скамейка записана в сейв как точка возрождения
                SceneManager.MoveGameObjectToScene(b, roomScene);
                b.transform.position = new Vector3(benchRect.center.x, benchRect.center.y, src.position.z);
                b.SetActive(true);
                // низ картинки скамейки — на низ маркера
                var sr = b.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null)
                {
                    float dy = benchRect.yMin - sr.bounds.min.y;
                    b.transform.position += new Vector3(0f, dy, 0f);
                }
                DressBench(b);   // после выравнивания: сиденье остаётся на своей высоте
                benchInRoom = b;
                // серый куб маркера прячем
                HideMarker("Bench");
                // сохранение игры на скамейке выключаем (как в GoP); сейв и так защищён модом
                int off = 0;
                // в комнате отдыха (посреди забега) скамейка не сохраняет; в Атриуме и Зале сохраняет, как обычная
                if (curScene == SceneRest)
                foreach (var f in b.GetComponentsInChildren<PlayMakerFSM>(true))
                {
                    if (f.FsmName != "Bench Control") continue;
                    foreach (var st in f.FsmStates)
                        if (st.Name == "Save Game")
                            foreach (var a in st.Actions) { a.Enabled = false; off++; }
                }
                Logger.LogInfo("Bench: game bench placed at " + b.transform.position + ", save actions turned off: " + off);
                return true;
            }
            catch (Exception e)
            {
                Logger.LogWarning("Bench: placing failed, simple bench instead: " + e.Message);
                if (benchInRoom != null) { Destroy(benchInRoom); benchInRoom = null; }
                return false;
            }
        }

        void HideMarker(string name)
        {
            foreach (var r in roomScene.GetRootGameObjects())
                foreach (var t in r.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) foreach (var rend in t.GetComponents<Renderer>()) rend.enabled = false;
        }

        // ===== Вид скамейки и лужи: картинки bench и pool из файла symphony_room_art внутри DLL (собирает Tools/pack_room_art.py) =====
        // Свой файл в BepInEx\plugins\Symphony\Textures (bench.png, pool.png) важнее вшитого. Не вышло — остаётся картинка игры.
        const string RoomArt = "symphony_room_art";
        readonly Dictionary<string, Texture2D> roomArt = new Dictionary<string, Texture2D>();
        Sprite benchSprite;
        Material poolMaterial;

        internal static byte[] ReadRoomArt(string key)
        {
            // картинки рычажка статуй лежат отдельно: их собирает Tools/pack_lever_art.py
            using (var s = typeof(Plugin).Assembly.GetManifestResourceStream(key.StartsWith("lever_") ? "symphony_lever_art" : RoomArt))
            {
                if (s == null) return null;
                var map = Loadout.Pack.ReadIndex(s);
                return map != null && map.ContainsKey(key) ? Loadout.Pack.ReadPng(s, map, key) : null;
            }
        }

        // Картинка читается один раз за запуск
        Texture2D RoomPicture(string key)
        {
            Texture2D tex;
            if (roomArt.TryGetValue(key, out tex)) return tex;
            string path = Path.Combine(Path.Combine(Path.GetDirectoryName(Info.Location), "Textures"), key + ".png");
            bool own = File.Exists(path);
            if (own) tex = Loadout.Pack.FromPng(File.ReadAllBytes(path));
            if (own && tex == null) { Logger.LogWarning("Room art: " + path + " is not a picture, the built-in one is used"); own = false; }
            if (tex == null) tex = Loadout.Pack.FromPng(ReadRoomArt(key));
            roomArt[key] = tex;
            Logger.LogInfo("Room art: " + key + (tex == null ? " not found, the game's picture stays" : (own ? " from the Textures folder " : " built in ") + tex.width + "x" + tex.height));
            return tex;
        }

        // Одна и та же картинка стоит на самой скамейке и на её подсвеченной копии (Lit): меняем везде, где она
        void DressBench(GameObject bench)
        {
            try
            {
                var main = bench.GetComponent<SpriteRenderer>();
                var tex = RoomPicture("bench");
                if (tex == null || main == null || main.sprite == null) return;
                var old = main.sprite;
                if (benchSprite == null)
                {
                    var pivot = new Vector2(old.pivot.x / old.rect.width, old.pivot.y / old.rect.height);
                    // та же ширина на экране, что у картинки игры
                    benchSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, tex.width / (old.rect.width / old.pixelsPerUnit), 0, SpriteMeshType.FullRect);
                }
                int n = 0;
                foreach (var r in bench.GetComponentsInChildren<SpriteRenderer>(true))
                    if (r.sprite == old) { r.sprite = benchSprite; n++; }
                Logger.LogInfo("Room art: bench put on " + n + " renderers");
            }
            catch (Exception e) { Logger.LogWarning("Room art: the bench keeps the game's look: " + e.Message); }
        }

        // Вода игры — плоскость со своим шейдером, ему чужая картинка не подходит: ставим обычный материал.
        // Ширину берём по стенкам ямы, чтобы тёмная вода не заходила на плиты пола.
        void DressPool(Transform water)
        {
            try
            {
                var mr = water == null ? null : water.GetComponent<MeshRenderer>();
                var tex = RoomPicture("pool");
                if (tex == null || mr == null) return;
                if (poolMaterial == null)
                {
                    var shader = Shader.Find("Sprites/Default");
                    if (shader == null) { Logger.LogWarning("Room art: no shader for the pool, the game's water stays"); return; }
                    poolMaterial = new Material(shader) { mainTexture = tex };
                }
                float minX = poolRect.xMin, maxX = poolRect.xMax;
                var from = new Vector2(poolRect.center.x, poolRect.yMax - 1f);
                float reach = poolRect.width * 0.5f + 1f;
                var left = Physics2D.Raycast(from, Vector2.left, reach, 1 << 8);
                var right = Physics2D.Raycast(from, Vector2.right, reach, 1 << 8);
                PoolSides(from.x, left.collider != null ? left.distance : -1f, right.collider != null ? right.distance : -1f, ref minX, ref maxX);
                mr.sharedMaterial = poolMaterial;
                float was = mr.bounds.size.x;
                if (was > 0.01f)
                {
                    var s = water.localScale; water.localScale = new Vector3(s.x * (maxX - minX) / was, s.y, s.z);
                    var p = water.position; water.position = new Vector3((minX + maxX) * 0.5f, p.y, p.z);
                }
                Logger.LogInfo("Room art: pool water x " + minX.ToString("0.00") + ".." + maxX.ToString("0.00"));
            }
            catch (Exception e) { Logger.LogWarning("Room art: the pool keeps the game's look: " + e.Message); }
        }

        // Стенка слишком близко (меньше четверти ямы) — это не край ямы, остаёмся на маркере
        internal static void PoolSides(float cx, float left, float right, ref float minX, ref float maxX)
        {
            float least = (maxX - minX) * 0.25f;
            if (left > least) minX = cx - left;
            if (right > least) maxX = cx + right;
        }
}
}
