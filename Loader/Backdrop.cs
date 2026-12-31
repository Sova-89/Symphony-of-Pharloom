// Backdrop.cs: дальний план Главного механизма за комнатами мода. ПРОБА (0.0.51).
// Размытые тёмные шестерни в зелёной дымке с тёплыми огнями. Берутся из игры на лету (как лужа и скамейка),
// а не вшиваются картинками в мод.
// Как: один раз за запуск игра подгружает комнату-источник (с 0.0.58 это Cog_08, раньше Cog_05), мод до первого кадра выключает её, копирует к себе дальние
// наборы (шестерни, металл, фонарь), «плоскость размытия» и управляющего комнатой, потом комнату выгружает.
// В своей комнате копии ставятся за ней по центру рамки камеры; если комната больше набора, набор повторяется.
// Что неизвестно до игры: заработает ли размытие дальнего плана (BlurPlane игры) в комнате мода и как ляжет цвет
// (он идёт от управляющего комнатой-источником). Выключается в настройках: [Look] CogBackdrop = false.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        // Комната-источник: Cog_08 (высокая шахта: кольца на рельсах, фонари на цепях). Раньше брался Cog_05:
        // там дальний план беднее (36 картинок шестерён, решётка, один фонарь), и у её управляющего комнатой darknessLevel = 1 —
        // «тёмная комната», игра оставляет свет только кругом у героини. У Cog_08 darknessLevel = 0, цвет и яркость те же.
        const string BackdropScene = "Cog_08";
        // Корневые объекты дальнего плана — по началу имени (в Cog_08 их по несколько: «huge_bg_cog_set», «… (2)», «… (3)»):
        // шестерни z 16..60, свет в дымке z 18..95, фонари на цепях z 16, цилиндры z 12..24. Стены шахты (cog_metal_wall_plain) не берём.
        // 0.0.60: цилиндры (cog_cylinder) убраны: вместо них выходила ярко-розовая колонна.
        // Тело цилиндра — сетка (MeshRenderer) со своим материалом из набора, который игра выгружает вместе с Cog_08;
        // без материала Unity рисует розовым. У остальных частей только картинки с общими материалами, они целы.
        internal static readonly string[] BackdropParts = { "huge_bg_cog_set", "cog_bg_light", "cog_chain_lamp_set", "large_cog_set" };
        const string BackdropBlur = "BlurPlane";
        const string BackdropManager = "_SceneManager";
        const float BackdropMinZ = 5f;                    // ближе этого — не фон
        const float BackdropMargin = 12f;                 // картинки шире своих точек привязки
        Vector2 backdropCenter, backdropSize;             // центр и размер набора: считаются при копировании
        readonly List<string> backdropNames = new List<string>();   // скопированные части (кроме размытия и управляющего)

        // Включён ли объект внутри своего корня (сам корень мы выключили, он не в счёт)
        static bool OnUnder(Transform t, Transform root)
        {
            for (var x = t; x != null && x != root; x = x.parent)
                if (!x.gameObject.activeSelf) return false;
            return true;
        }

        internal static bool IsBackdropPart(string rootName)
        {
            foreach (var p in BackdropParts)
                if (rootName == p || rootName.StartsWith(p + " (", StringComparison.Ordinal) || rootName.StartsWith(p + "_", StringComparison.Ordinal)) return true;
            return false;
        }

        ConfigEntry<bool> cfgBackdrop;
        GameObject backdropTemplate;
        bool backdropTried, backdropLoading;

        void InitBackdropConfig()
        {
            // Фон из игры по умолчанию выключен: комнаты показывают то, что собрано в Unity. Ключ новый (GameBackdrop),
            // потому что у старого (CogBackdrop) в файле настроек осталось true, а BepInEx отдаёт старые значения.
            cfgBackdrop = Config.Bind("Look", "GameBackdrop", false,
                "Дальний план Главного механизма (шестерни в дымке, фонари) за комнатами мода, берётся из игры на лету. "
                + "false (по умолчанию): его нет, комнаты выглядят так, как собраны в Unity. true: включить");
        }

        IEnumerator PreloadBackdrop()
        {
            if (backdropTried || cfgBackdrop == null || !cfgBackdrop.Value) yield break;
            backdropTried = true;
            float t0 = Time.realtimeSinceStartup;
            object handle = null;
            Type addr = Type.GetType("UnityEngine.AddressableAssets.Addressables, Unity.Addressables");
            if (addr == null) { Logger.LogWarning("Backdrop: Addressables not found, rooms stay without the backdrop"); yield break; }
            try
            {
                var load = addr.GetMethods(BindingFlags.Public | BindingFlags.Static).FirstOrDefault(m => m.Name == "LoadSceneAsync"
                    && !m.IsGenericMethodDefinition && m.GetParameters().Length >= 2
                    && m.GetParameters()[0].ParameterType == typeof(object) && m.GetParameters()[1].ParameterType == typeof(LoadSceneMode));
                if (load == null) { Logger.LogWarning("Backdrop: LoadSceneAsync(key, mode) not found"); yield break; }
                var ps = load.GetParameters();
                var args = new object[ps.Length];
                args[0] = "Scenes/" + BackdropScene; args[1] = LoadSceneMode.Additive;
                for (int i = 2; i < ps.Length; i++)
                    args[i] = ps[i].ParameterType == typeof(bool) ? (object)true
                        : ps[i].ParameterType == typeof(int) ? (object)100
                        : ps[i].HasDefaultValue && ps[i].DefaultValue != null ? ps[i].DefaultValue : Activator.CreateInstance(ps[i].ParameterType);
                backdropLoading = true;
                SceneManager.sceneLoaded += OnBackdropSceneLoaded;
                handle = load.Invoke(null, args);
            }
            catch (Exception e)
            {
                Logger.LogWarning("Backdrop: could not start loading " + BackdropScene + ": " + e.Message);
                backdropLoading = false; SceneManager.sceneLoaded -= OnBackdropSceneLoaded;
                yield break;
            }

            var isDone = handle.GetType().GetProperty("IsDone");
            float t = 0f;
            while (t < 15f && !(bool)isDone.GetValue(handle)) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null;   // sceneLoaded уже отработал: сцена выключена, шаблон снят
            backdropLoading = false; SceneManager.sceneLoaded -= OnBackdropSceneLoaded;
            if (backdropTemplate == null) Logger.LogWarning("Backdrop: nothing was copied from " + BackdropScene + " (" + t.ToString("0.0") + " s)");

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
                    var sc = SceneManager.GetSceneByName(BackdropScene);
                    if (sc.IsValid() && sc.isLoaded) SceneManager.UnloadSceneAsync(sc);
                }
            }
            catch (Exception e) { Logger.LogWarning("Backdrop: " + BackdropScene + " was not unloaded: " + e.Message); }
            Logger.LogInfo("Backdrop: preload took " + (Time.realtimeSinceStartup - t0).ToString("0.0") + " s");
        }

        // Комната-источник загрузилась: до первого кадра всё выключаем и копируем дальний план
        void OnBackdropSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!backdropLoading || scene.name != BackdropScene) return;
            try
            {
                var roots = scene.GetRootGameObjects();
                var wasOn = new HashSet<GameObject>();
                foreach (var r in roots) { if (r.activeSelf) wasOn.Add(r); r.SetActive(false); }
                var tpl = new GameObject("Symphony Backdrop Template");
                tpl.SetActive(false);
                DontDestroyOnLoad(tpl);
                int parts = 0, sprites = 0, dropped = 0, otherOff = 0;
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                backdropNames.Clear();
                foreach (var src in roots)
                {
                    if (!wasOn.Contains(src) || !IsBackdropPart(src.name)) continue;
                    int far = 0;
                    foreach (var sr in src.GetComponentsInChildren<SpriteRenderer>(true))
                        if (sr.enabled && sr.transform.position.z >= BackdropMinZ && OnUnder(sr.transform, src.transform)) far++;
                    if (far == 0) continue;                    // у этого корня дальних картинок нет
                    var c = Instantiate(src, tpl.transform, true);
                    c.name = "part " + parts + " " + src.name;
                    backdropNames.Add(c.name);
                    parts++;
                    // всё, что рисуется не картинкой (сетки, частицы, линии), выключаем: их материалы уйдут вместе с комнатой-источником
                    foreach (var r in c.GetComponentsInChildren<Renderer>(true))
                        if (!(r is SpriteRenderer) && r.enabled) { r.enabled = false; otherOff++; }
                    foreach (var sr in c.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        var p = sr.transform.position;
                        if (p.z < BackdropMinZ) { if (sr.enabled) { sr.enabled = false; dropped++; } continue; }   // ближние детали фоном не идут
                        // 0.0.59: выключенные в самой игре картинки не считаем. В 0.0.58 они считались, а лежат они далеко в стороне:
                        // набор «вырос» до 819 x 1530 с центром в (285, 709) вместо ~133 x 233 с центром в (43, 60), и фон уехал мимо комнаты.
                        if (!sr.enabled || !OnUnder(sr.transform, c.transform)) continue;
                        sprites++;
                        if (p.x < minX) minX = p.x; if (p.x > maxX) maxX = p.x;
                        if (p.y < minY) minY = p.y; if (p.y > maxY) maxY = p.y;
                    }
                }
                foreach (var name in new[] { BackdropBlur, BackdropManager })
                {
                    var src = roots.FirstOrDefault(r => r.name == name);
                    if (src == null) { Logger.LogWarning("Backdrop: '" + name + "' not found in " + BackdropScene); continue; }
                    var c = Instantiate(src, tpl.transform, true);
                    c.name = name;
                }
                if (sprites == 0) { Destroy(tpl); Logger.LogWarning("Backdrop: no far pictures found in " + BackdropScene); return; }
                backdropCenter = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
                backdropSize = new Vector2(maxX - minX + 2f * BackdropMargin, maxY - minY + 2f * BackdropMargin);
                backdropTemplate = tpl;
                if (backdropSize.x > 300f || backdropSize.y > 400f)
                    Logger.LogWarning("Backdrop: the set looks too big (" + backdropSize.x.ToString("0") + " x " + backdropSize.y.ToString("0") + "), expected about 133 x 233; it may sit off the room");
                Logger.LogInfo("Backdrop: copied from " + BackdropScene + ": " + parts + " parts, " + sprites + " far pictures (" + dropped + " near ones and " + otherOff + " non-picture renderers switched off); set centre "
                    + backdropCenter.x.ToString("0") + ", " + backdropCenter.y.ToString("0") + ", size " + backdropSize.x.ToString("0") + " x " + backdropSize.y.ToString("0")
                    + "; " + BackdropLightNote(tpl.transform.Find(BackdropManager)));
            }
            catch (Exception e) { Logger.LogWarning("Backdrop: copy failed: " + e); }
        }

        // Что у управляющего комнатой со светом (для лога): темнота, яркость, насыщенность
        static string BackdropLightNote(Transform manager)
        {
            if (manager == null) return "no scene manager";
            try
            {
                foreach (var mb in manager.GetComponents<MonoBehaviour>())
                {
                    if (mb == null) continue;
                    var t = mb.GetType();
                    var fDark = t.GetField("darknessLevel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (fDark == null) continue;
                    var fInt = t.GetField("defaultIntensity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    var fSat = t.GetField("saturation", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    return "light of the room: darkness " + fDark.GetValue(mb) + ", brightness " + (fInt != null ? Convert.ToSingle(fInt.GetValue(mb)).ToString("0.00") : "?")
                        + ", saturation " + (fSat != null ? Convert.ToSingle(fSat.GetValue(mb)).ToString("0.00") : "?");
                }
            }
            catch (Exception e) { return "light of the room not read: " + e.Message; }
            return "light of the room: no darkness field";
        }

        // Управляющий комнатой из Cog_08 (цвет и свет Главного механизма) или null
        Transform BackdropSceneManager()
        {
            if (cfgBackdrop == null || !cfgBackdrop.Value || backdropTemplate == null) return null;
            return backdropTemplate.transform.Find(BackdropManager);
        }

        // Ставит дальний план за комнатой. room — рамка камеры комнаты (в мире).
        void PlaceBackdrop(Scene scene, string sceneName, bool hasRoom, Rect room)
        {
            if (cfgBackdrop == null || !cfgBackdrop.Value || backdropTemplate == null || !hasRoom) return;
            try
            {
                var holder = new GameObject("Symphony Backdrop");
                SceneManager.MoveGameObjectToScene(holder, scene);
                // дальний план из-за перспективы «съезжает» медленнее комнаты, поэтому с запасом
                float stepX = backdropSize.x * 0.85f, stepY = backdropSize.y * 0.85f;
                int nx = Mathf.Max(1, Mathf.CeilToInt((room.width + 20f) / stepX));
                int ny = Mathf.Max(1, Mathf.CeilToInt((room.height + 10f) / stepY));
                while (nx * ny > 6) { if (nx > ny) nx--; else ny--; }
                int placed = 0;
                for (int ix = 0; ix < nx; ix++)
                    for (int iy = 0; iy < ny; iy++)
                    {
                        var shift = new Vector3(room.center.x + (ix - (nx - 1) * 0.5f) * stepX - backdropCenter.x,
                                                room.center.y + (iy - (ny - 1) * 0.5f) * stepY - backdropCenter.y, 0f);
                        foreach (var name in backdropNames)
                        {
                            var part = backdropTemplate.transform.Find(name);
                            if (part == null) continue;
                            var c = Instantiate(part.gameObject, holder.transform);
                            c.name = name + " " + ix + "." + iy;
                            c.transform.position = part.position + shift;
                            c.SetActive(true);
                            placed++;
                        }
                    }
                // плоскость размытия: всё, что дальше неё, игра рисует размытым
                string blurNote = "no blur plane";
                var blur = backdropTemplate.transform.Find(BackdropBlur);
                if (blur != null)
                {
                    var b = Instantiate(blur.gameObject, holder.transform);
                    b.name = BackdropBlur;
                    // Плоскость игры — 10 x 10 на единицу масштаба, повёрнута: ширина в мире = 10 * scale.z, высота = 10 * scale.x
                    // (Cog_08: 111 x 220 при комнате 72 x 160; Cog_05: 149 x 60 при 104 x 45). Берём с тем же запасом.
                    float w = room.width * 1.5f + 10f, h = room.height * 1.4f + 10f;
                    b.transform.position = new Vector3(room.center.x, room.center.y, blur.position.z);
                    var s = b.transform.localScale; b.transform.localScale = new Vector3(h / 10f, s.y, w / 10f);
                    b.SetActive(true);
                    blurNote = "blur plane at z " + blur.position.z.ToString("0.0") + ", " + w.ToString("0") + " x " + h.ToString("0");
                }
                // Лог: фон скопирован (72 картинки) и поставлен, но у комнат
                // свои сплошные задники (Backdrop, PitBackdrop, в Зале полосы Bg внутри Backdrop) на z 4–5 — ближе, чем
                // плоскость размытия (5,7) и шестерни (12+), и они всё закрывали. Раз фон из игры стоит, свои задники выключаем.
                int hidden = 0;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        if (t.name == "Backdrop" || t.name == "PitBackdrop")
                            foreach (var sr in t.GetComponentsInChildren<SpriteRenderer>(true))
                                if (sr.enabled) { sr.enabled = false; hidden++; }
                Logger.LogInfo("Backdrop: placed in " + sceneName + ": " + nx + " x " + ny + " sets (" + placed + " parts), room " + room.width.ToString("0") + " x " + room.height.ToString("0") + "; " + blurNote
                    + "; the room's own backdrop pictures switched off: " + hidden);
            }
            catch (Exception e) { Logger.LogWarning("Backdrop: placing failed in " + sceneName + ": " + e); }
        }
    }
}
