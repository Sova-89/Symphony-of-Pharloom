// HomeAnnex.cs: второй колокол у дома Хорнет в Звонвилле. Внутри зеркало: Хорнет играет перед ним, шёлк в раме
// светлеет, она теряет сознание и приходит в себя в Атриуме (HomeFaint.cs). Клавиша входа ([Keys] Atrium) работает как раньше.
//
// Файлы и сейв игры не меняются: пристройка ставится в загруженную комнату и пропадает вместе с ней.
// Сначала проверяем, что комната такая, какую мы знаем, потом меняем. Любая ошибка: все правки откатываются,
// дом остаётся обычным. Выключатель: [Home] Annex.
//
// Картинки, которых в комнате нет, лежат в symphony_home_art (Tools/pack_home_art.py). Нет файла: пристройки нет.
using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        internal const string HomeScene = "Belltown_Room_Spare";
        internal const string HomeTown = "Belltown";
        const string HomeArt = "symphony_home_art";

        // Проход и комната, в координатах сцены. Пол дома на высоте 6.
        internal const float HomeDoorTop = 9f;          // низ потолка прохода: ниже подставки у кадки (8,96), выше Хорнет
        internal const float HomeWallX = 31.5f;         // стена между домом и пристройкой кончается здесь
        internal const float HomeMirrorX = 35.6f, HomeMirrorY = 8.63f, HomeMirrorW = 3.25f, HomeGlassY = 9.17f;
        internal const float HomeCameraX = 35.7f;

        // Рамка, нарисованная для дома и пристройки разом: левый край, низ, ширина, высота (MASK в pack_home_art.py)
        internal static readonly Rect HomeMask = new Rect(17f, 3.4f, 27.4f, 14.6f);

        // Линия пола, стен и потолка комнаты игры (EdgeCollider2D на Chunk 0 0) и она же с проходом и пристройкой
        internal static readonly Vector2[] HomeEdgeOld =
        {
            new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(32f, 0f), new Vector2(32f, 26f), new Vector2(0f, 26f), new Vector2(0f, 10f),
            new Vector2(19f, 10f), new Vector2(19f, 11f), new Vector2(20f, 11f), new Vector2(20f, 16f), new Vector2(21f, 16f), new Vector2(21f, 17f),
            new Vector2(28f, 17f), new Vector2(28f, 16f), new Vector2(29f, 16f), new Vector2(29f, 10f), new Vector2(30f, 10f), new Vector2(30f, 6f),
            new Vector2(0f, 6f), new Vector2(0f, 1f),
        };
        internal static readonly Vector2[] HomeEdgeNew =
        {
            new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(55f, 0f), new Vector2(55f, 26f), new Vector2(0f, 26f), new Vector2(0f, 10f),
            new Vector2(19f, 10f), new Vector2(19f, 11f), new Vector2(20f, 11f), new Vector2(20f, 16f), new Vector2(21f, 16f), new Vector2(21f, 17f),
            new Vector2(28f, 17f), new Vector2(28f, 16f), new Vector2(29f, 16f), new Vector2(29f, 10f), new Vector2(29.34f, HomeDoorTop),
            // стены и свод второго колокола
            new Vector2(HomeWallX, HomeDoorTop), new Vector2(31.82f, 9.73f), new Vector2(31.86f, 11.94f), new Vector2(32.06f, 13.75f),
            new Vector2(32.52f, 14.65f), new Vector2(33.12f, 15.14f), new Vector2(33.94f, 15.45f), new Vector2(35.7f, 15.51f),
            new Vector2(37.46f, 15.45f), new Vector2(38.28f, 15.14f), new Vector2(38.88f, 14.65f), new Vector2(39.34f, 13.75f),
            new Vector2(39.54f, 11.94f), new Vector2(39.58f, 9.73f), new Vector2(39.98f, 8.93f), new Vector2(40.2f, 8.32f), new Vector2(40.42f, 6f),
            new Vector2(0f, 6f), new Vector2(0f, 1f),
        };
        // «Roof Collider»: плотный колокол вокруг дома (координаты сцены). Правая стена теперь начинается над проходом.
        internal static readonly Vector2[] HomeRoofOld =
        {
            new Vector2(22.77f, 16.61f), new Vector2(24.44f, 16.75f), new Vector2(26.37f, 16.68f), new Vector2(27.34f, 16.32f), new Vector2(28.04f, 15.74f),
            new Vector2(28.58f, 14.68f), new Vector2(28.82f, 12.55f), new Vector2(28.87f, 9.95f), new Vector2(29.34f, 9.01f), new Vector2(29.6f, 8.29f),
            new Vector2(29.87f, 5.1f), new Vector2(30.84f, 4.8f), new Vector2(32.26f, 20.42f), new Vector2(17.75f, 20.46f), new Vector2(17.43f, 18.17f),
            new Vector2(16.66f, 10.16f), new Vector2(16.24f, 9.55f), new Vector2(18.94f, 9.91f), new Vector2(19.66f, 10.62f), new Vector2(20.2f, 10.88f),
            new Vector2(20.36f, 13.75f), new Vector2(21.02f, 15.81f),
        };
        internal const int HomeRoofCutFrom = 8, HomeRoofCutTo = 12;   // эти точки заменяются на HomeRoofPatch
        internal static readonly Vector2[] HomeRoofPatch =
        { new Vector2(29.34f, HomeDoorTop), new Vector2(HomeWallX, HomeDoorTop), new Vector2(HomeWallX, 20.42f) };
        // «terrain collider»: стена справа, x 29,41..30,41, y 4,05..16,69. Остаётся только её часть над проходом.
        internal static readonly Rect HomeWallOld = new Rect(29.41f, 4.05f, 1f, 12.63f);

        ConfigEntry<bool> homeOn;
        Dictionary<string, Texture2D> homeArt;

        // Вызывать до InitSceneHost: место возврата нужно поправить раньше, чем там появится дверь.
        void InitHome()
        {
            homeOn = Config.Bind("Home", "Annex", true,
                "Пристройка с зеркалом в доме Хорнет в Звонвилле: сыграй перед зеркалом и попадёшь в Атриум. false: дом как в игре. Действует со следующего входа в дом. "
                + "The mirror room in Hornet's house in Bellhart: play your Needolin in front of the mirror to enter the Atrium. false: the house stays as in the game. Applies the next time you enter the house");
            SceneManager.sceneLoaded += OnHomeSceneLoaded;
        }

        void OnHomeSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            try
            {
                bool home = string.Equals(scene.name, HomeScene, StringComparison.OrdinalIgnoreCase);
                bool town = string.Equals(scene.name, HomeTown, StringComparison.OrdinalIgnoreCase);
                if (!home && !town) return;
                bool built = false;
                if (homeOn.Value && HomePictures()) built = home ? BuildHome(scene) : BuildHomeOutside(scene);
                // игрок ушёл в мод из пристройки, а теперь её нет: на том месте стена, ставим у кровати
                if (home && !built && leavingMod && savedHeroPos.x > 29f)
                {
                    Logger.LogInfo("Home: no annex, the way back moved from " + savedHeroPos + " into the house");
                    savedHeroPos = new Vector3(26f, savedHeroPos.y, savedHeroPos.z);
                }
            }
            catch (Exception e) { Logger.LogWarning("Home: " + e); }
        }

        // ---------- картинки ----------

        bool HomePictures()
        {
            if (homeArt != null) return homeArt.Count > 0;
            homeArt = new Dictionary<string, Texture2D>();
            var read = new Dictionary<string, Texture2D>();
            using (var s = typeof(Plugin).Assembly.GetManifestResourceStream(HomeArt))
            {
                var map = s == null ? null : Loadout.Pack.ReadIndex(s);
                foreach (var key in HomePicNames)
                {
                    var tex = map != null && map.ContainsKey(key) ? Loadout.Pack.FromPng(Loadout.Pack.ReadPng(s, map, key)) : null;
                    if (tex == null) { Logger.LogWarning("Home: no picture " + key + ", the house stays as it is"); return false; }
                    read[key] = tex;
                }
            }
            homeArt = read;
            return true;
        }

        internal static readonly string[] HomePicNames =
        { "mask", "veil", "mirror", "mirror_on", "table", "jar_a", "jar_b", "panel", "bell", "rope", "glow" };

        readonly Dictionary<string, Sprite> homeSprites = new Dictionary<string, Sprite>();

        internal Sprite HomeSprite(string key)
        {
            Sprite sp;
            if (homeSprites.TryGetValue(key, out sp) && sp != null) return sp;
            var t = homeArt[key];
            sp = Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect);
            sp.name = "symphony_" + key;
            return homeSprites[key] = sp;
        }

        // ---------- проверка комнаты ----------

        static T HomeNeed<T>(T thing, string what) where T : class
        {
            var u = thing as UnityEngine.Object;
            if (thing == null || (thing is UnityEngine.Object && u == null)) throw new InvalidOperationException("not found: " + what);
            return thing;
        }

        internal static bool HomeSame(IList<Vector2> have, IList<Vector2> want, Vector2 shift)
        {
            if (have.Count != want.Count) return false;
            for (int i = 0; i < want.Count; i++)
                if (Mathf.Abs(have[i].x + shift.x - want[i].x) > 0.05f || Mathf.Abs(have[i].y + shift.y - want[i].y) > 0.05f) return false;
            return true;
        }

        internal static Vector2[] HomeRoofNew()
        {
            var list = new List<Vector2>();
            for (int i = 0; i < HomeRoofOld.Length; i++)
            {
                if (i == HomeRoofCutFrom) list.AddRange(HomeRoofPatch);
                if (i < HomeRoofCutFrom || i > HomeRoofCutTo) list.Add(HomeRoofOld[i]);
            }
            return list.ToArray();
        }

        // Толща стен комнаты: чёрные клетки 1 x 1 на глубине 0. Они идут от стены дома до x 55 и закрыли бы и пристройку, и Хорнет в ней.
        // Убираем клетки в проходе и в пристройке; что вокруг них, закрывает общая рамка (HomeMask).
        internal static bool HomeTileOpen(float x, float y)
        { return y > 6f && ((x > 30f && x < 31f && y < 10f) || (x > 31f && x < 44f && y < 18f)); }

        internal static int[] HomeTilesLeft(Vector3[] spots, int[] triangles)
        {
            var left = new List<int>();
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                var c = (spots[triangles[i]] + spots[triangles[i + 1]] + spots[triangles[i + 2]]) / 3f;
                if (HomeTileOpen(c.x, c.y)) continue;
                left.Add(triangles[i]); left.Add(triangles[i + 1]); left.Add(triangles[i + 2]);
            }
            return left.ToArray();
        }

        // Копия клеток без открытых; сама картинка комнаты не меняется
        static Mesh HomeOpenTiles(MeshFilter tiles)
        {
            var was = tiles.sharedMesh;
            if (was == null || !was.isReadable) throw new InvalidOperationException("the black tiles of " + tiles.name + " cannot be read");
            var spots = was.vertices;
            for (int i = 0; i < spots.Length; i++) spots[i] = tiles.transform.TransformPoint(spots[i]);
            var all = was.triangles;
            var left = HomeTilesLeft(spots, all);
            if (left.Length == all.Length) throw new InvalidOperationException("the black tiles of " + tiles.name + " are not the ones we know");
            var mesh = Instantiate(was);
            mesh.name = "SymphonyHomeTiles";
            mesh.triangles = left;
            return mesh;
        }

        // ---------- дом внутри ----------

        bool BuildHome(Scene scene)
        {
            var undo = new List<Action>();
            GameObject holder = null;
            try
            {
                // 1. находим всё, что будем менять; комната не та, какую мы знаем: ничего не трогаем
                EdgeCollider2D edge = null, edgeRight = null;
                PolygonCollider2D roof = null;
                BoxCollider2D wall = null;
                CameraLockArea cam = null;
                EnviroRegion floor = null;
                var art = new Dictionary<string, SpriteRenderer>();
                SpriteRenderer frame = null, coverRight = null, coverTop = null, coverBottom = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var c in root.GetComponentsInChildren<EdgeCollider2D>(true))
                    {
                        if (c.name == "Chunk 0 0") edge = c;
                        else if (c.name == "Chunk 0 1") edgeRight = c;
                    }
                    if (root.name == "Roof Collider") roof = root.GetComponent<PolygonCollider2D>();
                    if (root.name == "terrain collider") wall = root.GetComponent<BoxCollider2D>();
                    if (root.name == "CameraLockArea") cam = root.GetComponent<CameraLockArea>();
                    if (root.name == "Enviro Region Simple") floor = root.GetComponent<EnviroRegion>();
                    foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        if (r.sprite == null) continue;
                        SpriteRenderer was;
                        // образцом берём видимый белый спрайт: у чёрных силуэтов та же картинка, но другой материал
                        if (!art.TryGetValue(r.sprite.name, out was) || (was.color.r < 0.1f && r.color.r > 0.1f)) art[r.sprite.name] = r;
                        if (r.sprite.name == "Hornet_bell_interior_0000_1") frame = r;
                        if (r.name == "black_solid 413 (1)") coverRight = r;
                        else if (r.name == "black_solid 413 (2)") coverTop = r;
                        else if (r.name == "black_solid 413 (3)") coverBottom = r;
                    }
                }
                HomeNeed(edge, "floor line"); HomeNeed(edgeRight, "right block"); HomeNeed(roof, "roof"); HomeNeed(wall, "right wall");
                HomeNeed(cam, "camera area"); HomeNeed(frame, "black frame");
                HomeNeed(coverRight, "right cover"); HomeNeed(coverTop, "top cover"); HomeNeed(coverBottom, "bottom cover");
                foreach (var name in new[] { "Hornet_bell_interior_0001_1", "Hornet_bell_interior_layered_0002_1", "Hornet_bell_interior_layered_0004_1",
                                             "hornet_rag_basic", "Hornet_bell_interior_0001_1_light_chain", "hornet_bell_floor" })
                    HomeNeed(art.ContainsKey(name) ? art[name] : null, name);

                var tiles = new[] { HomeNeed(edge.GetComponent<MeshFilter>(), "black tiles"), HomeNeed(edgeRight.GetComponent<MeshFilter>(), "right black tiles") };

                var edgeWas = edge.points;
                Vector2 edgeAt = (Vector2)edge.transform.position + edge.offset, roofAt = (Vector2)roof.transform.position + roof.offset;
                var roofWas = roof.points;
                if (!HomeSame(edgeWas, HomeEdgeOld, edgeAt)) throw new InvalidOperationException("the floor line is not the one we know (" + edgeWas.Length + " points)");
                if (!HomeSame(roofWas, HomeRoofOld, roofAt)) throw new InvalidOperationException("the roof is not the one we know (" + roofWas.Length + " points)");
                Vector2 wallSize = wall.size, wallShift = wall.offset;
                Vector3 wallPos = wall.transform.position, wallScale = wall.transform.lossyScale;
                if (Mathf.Abs(wallPos.x + wallShift.x * wallScale.x - HomeWallOld.center.x) > 0.1f || Mathf.Abs(wallSize.y * wallScale.y - HomeWallOld.height) > 0.1f)
                    throw new InvalidOperationException("the right wall is not the one we know");

                // 2. новое ставим выключенным, чтобы ошибка на полпути ничего не показала
                holder = new GameObject("SymphonyHome");
                holder.SetActive(false);
                SceneManager.MoveGameObjectToScene(holder, scene);
                var annex = holder.AddComponent<HomeAnnex>();
                annex.Fill(this, art, frame);
                foreach (var c in new[] { coverTop, coverBottom })
                {
                    var more = HomeClone(holder.transform, c);
                    more.transform.position = c.transform.position + new Vector3(29.5f, 0f, 0f);
                }

                // 3. правим комнату; каждая правка знает, как её отменить
                undo.Add(() => { edge.points = edgeWas; edgeRight.enabled = true; });
                edge.points = HomeMove(HomeEdgeNew, -edgeAt);
                edgeRight.enabled = false;

                foreach (var one in tiles)
                {
                    var filter = one;
                    var meshWas = filter.sharedMesh;
                    var mesh = HomeOpenTiles(filter);
                    annex.Own(mesh);
                    undo.Add(() => filter.sharedMesh = meshWas);
                    filter.sharedMesh = mesh;
                }

                undo.Add(() => roof.points = roofWas);
                roof.points = HomeMove(HomeRoofNew(), -roofAt);

                undo.Add(() => { wall.size = wallSize; wall.offset = wallShift; });
                float top = HomeWallOld.yMax;
                wall.size = new Vector2(wallSize.x, (top - HomeDoorTop) / wallScale.y);
                wall.offset = new Vector2(wallShift.x, ((top + HomeDoorTop) * 0.5f - wallPos.y) / wallScale.y);

                undo.Add(() => frame.enabled = true);
                frame.enabled = false;                       // её место занимает общая рамка (Fill)
                var coverWas = coverRight.transform.position;
                undo.Add(() => coverRight.transform.position = coverWas);
                float half = coverRight.bounds.extents.x;
                coverRight.transform.position = new Vector3(HomeMask.xMax - 0.8f + half, coverWas.y, coverWas.z);

                annex.LateCheck = () =>
                {
                    // игра могла пересобрать линию комнаты уже после загрузки: тогда ставим свою ещё раз
                    if (edge != null && edge.pointCount != HomeEdgeNew.Length)
                    { edge.points = HomeMove(HomeEdgeNew, -edgeAt); Logger.LogWarning("Home: the game rebuilt the floor line, set again"); }
                    if (edgeRight != null && edgeRight.enabled) { edgeRight.enabled = false; Logger.LogWarning("Home: the right block came back, turned off again"); }
                };

                // 4. вторая зона камеры поверх зоны дома: выходя из неё, игра сама вернёт камеру к дому
                var view = Instantiate(cam.gameObject);
                undo.Add(() => { if (view != null) Destroy(view); });
                view.name = "SymphonyHomeCamera";
                SceneManager.MoveGameObjectToScene(view, scene);
                view.transform.position = new Vector3(38.6f, cam.transform.position.y, cam.transform.position.z);
                var box = HomeNeed(view.GetComponent<BoxCollider2D>(), "camera box");
                box.offset = Vector2.zero;
                box.size = new Vector2(14f, 24f);            // x 31,6..45,6
                var area = view.GetComponent<CameraLockArea>();
                area.positionSpace = Space.World;
                area.cameraXMin = area.cameraXMax = HomeCameraX;
                area.cameraYMin = cam.positionSpace == Space.World ? cam.cameraYMin : cam.cameraYMin + cam.transform.position.y;
                area.cameraYMax = cam.positionSpace == Space.World ? cam.cameraYMax : cam.cameraYMax + cam.transform.position.y;
                area.priority = cam.priority + 1;

                if (floor != null)                           // шаги звучат как в доме
                {
                    var steps = Instantiate(floor.gameObject);
                    undo.Add(() => { if (steps != null) Destroy(steps); });
                    steps.name = "SymphonyHomeFloor";
                    SceneManager.MoveGameObjectToScene(steps, scene);
                    steps.transform.position = floor.transform.position + new Vector3(8.6f, 0f, 0f);
                    var sb = steps.GetComponent<BoxCollider2D>();
                    if (sb != null) sb.size = new Vector2(10.4f, sb.size.y);
                }

                holder.SetActive(true);
                Logger.LogInfo("Home: the mirror room is built, " + annex.Pieces + " pieces");
                return true;
            }
            catch (Exception e)
            {
                for (int i = undo.Count - 1; i >= 0; i--)
                    try { undo[i](); } catch (Exception x) { Logger.LogWarning("Home: could not undo a step: " + x.Message); }
                if (holder != null) Destroy(holder);
                Logger.LogWarning("Home: the mirror room was not built, the house stays as it is: " + e.Message);
                return false;
            }
        }

        static Vector2[] HomeMove(Vector2[] from, Vector2 by)
        {
            var to = new Vector2[from.Length];
            for (int i = 0; i < from.Length; i++) to[i] = from[i] + by;
            return to;
        }

        // Только картинка: без скриптов и коллайдеров образца
        internal static SpriteRenderer HomeClone(Transform parent, SpriteRenderer from)
        {
            var go = new GameObject("Home " + from.sprite.name);
            go.layer = from.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.position = from.transform.position;
            go.transform.rotation = from.transform.rotation;
            go.transform.localScale = from.transform.lossyScale;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = from.sprite;
            r.sharedMaterial = from.sharedMaterial;
            r.color = from.color;
            r.drawMode = from.drawMode;
            if (from.drawMode != SpriteDrawMode.Simple) r.size = from.size;
            r.sortingLayerID = from.sortingLayerID;
            r.sortingOrder = from.sortingOrder;
            return r;
        }

        internal SpriteRenderer HomePut(Transform parent, Sprite sprite, SpriteRenderer like, float x, float y, float z, float w, float h, float turn, Color tint, bool flip)
        {
            var go = new GameObject("Home " + sprite.name);
            go.layer = like.gameObject.layer;
            go.transform.SetParent(parent, false);
            var b = sprite.bounds;                          // картинка может быть не в середине спрайта
            float sx = w / b.size.x * (flip ? -1f : 1f), sy = (h > 0f ? h / b.size.y : w / b.size.x);
            var rot = Quaternion.Euler(0f, 0f, turn);
            go.transform.localScale = new Vector3(sx, sy, 1f);
            go.transform.localRotation = rot;
            go.transform.localPosition = new Vector3(x, y, z) - rot * new Vector3(b.center.x * sx, b.center.y * sy, 0f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sharedMaterial = like.sharedMaterial;
            r.color = tint;
            r.sortingLayerID = like.sortingLayerID;
            r.sortingOrder = like.sortingOrder;
            return r;
        }

        // ---------- город: малый колокол выглядывает из-за дома справа ----------

        bool BuildHomeOutside(Scene scene)
        {
            var made = new List<GameObject>();
            try
            {
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var house in root.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        if (house.sprite == null || house.sprite.name != "Hornet_bell_outer_0000_1") continue;
                        // Ребёнок самого дома: видно ровно тогда, когда виден дом, и висит вместе с ним. Всё в долях дома.
                        var b = house.sprite.bounds;
                        var holder = new GameObject("SymphonyHomeBell");
                        made.Add(holder);
                        holder.layer = house.gameObject.layer;
                        holder.transform.SetParent(house.transform, false);
                        float w = b.size.x * 0.623f, h = b.size.y * 0.714f;
                        float side = house.flipX ? -1f : 1f;
                        float x = b.center.x + side * (b.extents.x * 1.27f - w * 0.5f), y = b.min.y + b.size.y * 0.044f + h * 0.5f;
                        var dim = new Color(house.color.r * 0.9f, house.color.g * 0.9f, house.color.b * 0.9f, house.color.a);
                        const float back = 0.12f;
                        HomePut(holder.transform, HomeSprite("rope"), house, x, y + h * 0.47f + b.size.y * 0.75f, back + 0.01f, b.size.x * 0.027f, b.size.y * 1.5f, 0f, dim, false);
                        HomePut(holder.transform, HomeSprite("bell"), house, x, y, back, w, h, 0f, dim, false);
                        Logger.LogInfo("Home: the small bell hangs behind " + house.name + " at " + house.transform.position + ", house shown " + house.gameObject.activeInHierarchy);
                    }
                if (made.Count == 0) Logger.LogWarning("Home: Hornet's house was not found in the town, no small bell");
                return made.Count > 0;
            }
            catch (Exception e)
            {
                foreach (var go in made) if (go != null) Destroy(go);
                Logger.LogWarning("Home: the small bell was not hung: " + e.Message);
                return false;
            }
        }

        // ---------- вход через зеркало ----------

        // Те же запреты, что у клавиши входа (Plugin.cs, Tick)
        internal bool HomeMayEnter()
        {
            if (busy || returning || inRoom || leavingMod || currentFight != null) return false;
            if (gearWindow != null && gearWindow.Open) return false;
            var gm = GameManager.SilentInstance;
            if (gm == null || gm.IsInSceneTransition || gm.GameState != GlobalEnums.GameState.PLAYING) return false;
            // пока Хорнет играет, сама игра может держать паузу запрещённой: это не сцена
            return PlayerData.instance != null && (!PlayerData.instance.disablePause || HeroPerformanceRegion.IsPerforming);
        }

        internal void HomeEnter()
        {
            Logger.LogInfo("Home: the mirror takes Hornet to the Atrium");
            StartCoroutine(Run(HomeGo()));
        }

        System.Collections.IEnumerator HomeGo()
        {
            // Хорнет опускает инструмент до входа: иначе «занята игрой» попало бы в снимок сейва (Session.cs).
            // Тем же событием игра прекращает музыку при смене комнаты (HeroController.LeavingScene).
            if (HeroPerformanceRegion.IsPerforming) EventRegister.SendEvent(EventRegisterEvents.FsmCancel);
            int menu = menuTicket;
            yield return StartCoroutine(HomeFall());
            if (menu != menuTicket) { HomeAwake("left to the menu"); yield break; }
            float t = 0f;
            while (t < 1f && (HeroPerformanceRegion.IsPerforming || (PlayerData.instance != null && PlayerData.instance.disablePause)))
            { t += Time.unscaledDeltaTime; yield return null; }
            if (t >= 1f) Logger.LogWarning("Home: Hornet is still playing, entering anyway");
            homeFaint = true;            // в Атриуме Хорнет очнётся лёжа (HomeFaint.cs, зовёт Enter)
            yield return StartCoroutine(Enter());
            homeFaint = false;
            HomeAwake("entered");        // не вошли: управление всё равно возвращаем
        }
    }

    // Живёт в комнате дома: темнота пристройки, свет зеркала, нити
    class HomeAnnex : MonoBehaviour
    {
        const float ChargeTime = 1.8f, FadeTime = 0.7f;   // сколько играть до перехода; как быстро гаснет, если бросить
        const float Reach = 3f;                           // как близко к зеркалу стоять

        internal int Pieces;
        internal Action LateCheck;

        Plugin plugin;
        SpriteRenderer veil, glass, shade;
        readonly List<SpriteRenderer> lights = new List<SpriteRenderer>();
        readonly List<Color> lightTint = new List<Color>();
        readonly List<LineRenderer> threads = new List<LineRenderer>();
        readonly Vector3[] line = new Vector3[14];
        Material threadMat;
        float charge, dark = 1f, age, hold = 1f;   // hold: 1 нити держат Хорнет, 0 отпустили
        bool gone, entering;

        internal void Fill(Plugin p, Dictionary<string, SpriteRenderer> art, SpriteRenderer frame)
        {
            plugin = p;
            var white = Color.white;
            // стены, шторы, тряпки, гирлянда и ковёр: спрайты самого дома
            Own(art, "Hornet_bell_interior_0001_1", 35.9f, 10.6f, 3.76f, 10.6f, 10.2f, 0f, white, true);
            // проход: ближе к игроку, чем стены, иначе дымка комнаты съедает доски; огоньки ведут к зеркалу
            Pic("panel", frame, 30.45f, 7.9f, 2.6f, 2.5f, 5f, new Color(0.85f, 0.7f, 0.72f, 1f));
            Own(art, "Hornet_bell_interior_0001_1_light_chain", 30.55f, 8.9f, 1.2f, 2.7f, 1.35f, 0f, white, false);
            Own(art, "Hornet_bell_interior_layered_0002_1", 32.75f, 9.9f, 3f, 2.7f, 8f, 0f, white, false);
            Own(art, "Hornet_bell_interior_layered_0002_1", 38.9f, 10f, 3f, 2.9f, 8.2f, 0f, white, true);
            Own(art, "Hornet_bell_interior_layered_0004_1", 40f, 11.2f, 2.6f, 2.6f, 7.3f, 0f, white, false);
            Own(art, "hornet_rag_basic", 33.9f, 15f, 2.5f, 2.5f, 4.6f, 8f, new Color(0.45f, 0.27f, 0.3f, 1f), false);
            Own(art, "hornet_rag_basic", 36.6f, 15.6f, 2.5f, 2.5f, 4.6f, -4f, new Color(0.55f, 0.37f, 0.37f, 1f), false);
            Own(art, "hornet_rag_basic", 38.3f, 14.7f, 2.5f, 2.5f, 4.6f, -14f, new Color(0.4f, 0.25f, 0.28f, 1f), false);
            Own(art, "Hornet_bell_interior_0001_1_light_chain", 35.7f, 13.2f, 2.2f, 6.6f, 3.2f, 0f, white, false);
            Own(art, "hornet_bell_floor", 36.1f, 5.72f, -0.57f, 13.6f, 1.2f, 0f, white, true);
            Own(art, "hornet_bell_floor", 30.1f, 5.74f, -0.565f, 8f, 1.12f, 0f, white, false);   // стык пола дома и пристройки
            Pic("table", frame, 39.1f, 6.65f, 0.9f, 2.6f, 0f, white);
            Pic("jar_a", frame, 38.65f, 7.95f, 0.95f, 0.55f, 0f, white);
            Pic("jar_b", frame, 39.5f, 7.75f, 0.95f, 1.05f, 0f, white);
            Pic("glow", frame, 34.6f, 10f, 2f, 11f, 12f, new Color(0.85f, 0.62f, 0.52f, 0.16f));   // тёплый свет, как дымка в доме

            shade = Pic("veil", frame, 37.6f, 10.7f, 0.75f, 13.6f, 14.6f, new Color(1f, 1f, 1f, 0f));   // пока Хорнет играет, комната за зеркалом темнеет
            Pic("glow", frame, Plugin.HomeMirrorX, 6.3f, 0.62f, 4.6f, 4.6f, new Color(0f, 0f, 0f, 0.5f));   // тень под зеркалом
            Pic("mirror", frame, Plugin.HomeMirrorX, Plugin.HomeMirrorY, 0.6f, Plugin.HomeMirrorW, 0f, white);
            glass = Pic("mirror_on", frame, Plugin.HomeMirrorX, Plugin.HomeMirrorY, 0.59f, Plugin.HomeMirrorW, 0f, new Color(1f, 1f, 1f, 0f));
            Light(Pic("glow", frame, Plugin.HomeMirrorX, Plugin.HomeGlassY, 0.7f, 8.8f, 8.8f, new Color(0.95f, 0.32f, 0.28f, 0.38f)));
            Light(Pic("glow", frame, Plugin.HomeMirrorX, Plugin.HomeGlassY, 0.4f, 4f, 4f, new Color(1f, 0.7f, 0.64f, 0.2f)));

            // уступ колокола справа уходит в темноту мягко
            Pic("glow", frame, 40.6f, 9.5f, -0.7f, 5.4f, 5.6f, new Color(0f, 0f, 0f, 1f));
            Pic("glow", frame, 40.4f, 9.4f, -0.71f, 4.2f, 4.6f, new Color(0f, 0f, 0f, 1f));

            var m = Plugin.HomeMask;
            Pic("mask", frame, m.center.x, m.center.y, frame.transform.position.z, m.width, m.height, white);
            veil = Pic("veil", frame, 37.6f, 10.7f, -1.2f, 13.6f, 14.6f, white);   // x 30,8..44,4

            threadMat = new Material(frame.sharedMaterial) { mainTexture = Texture2D.whiteTexture };
            for (int i = 0; i < 11; i++)
            {
                var go = new GameObject("Home thread " + i);
                go.layer = frame.gameObject.layer;
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<LineRenderer>();
                l.sharedMaterial = threadMat;
                l.useWorldSpace = true;
                l.positionCount = line.Length;
                l.startWidth = 0.05f; l.endWidth = 0.03f;
                l.sortingLayerID = frame.sortingLayerID;
                l.sortingOrder = frame.sortingOrder;
                l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                l.receiveShadows = false;
                l.enabled = false;
                threads.Add(l);
            }
        }

        void Light(SpriteRenderer r)
        {
            lights.Add(r); lightTint.Add(r.color);
            r.color = Color.clear;
        }

        SpriteRenderer Own(Dictionary<string, SpriteRenderer> art, string name, float x, float y, float z, float w, float h, float turn, Color tint, bool flip)
        {
            Pieces++;
            return plugin.HomePut(transform, art[name].sprite, art[name], x, y, z, w, h, turn, tint, flip);
        }

        SpriteRenderer Pic(string key, SpriteRenderer like, float x, float y, float z, float w, float h, Color tint)
        {
            Pieces++;
            return plugin.HomePut(transform, plugin.HomeSprite(key), like, x, y, z, w, h, 0f, tint, false);
        }

        readonly List<Mesh> meshes = new List<Mesh>();
        internal void Own(Mesh mesh) { meshes.Add(mesh); }

        void OnDestroy()
        {
            if (threadMat != null) Destroy(threadMat);
            foreach (var m in meshes) if (m != null) Destroy(m);
        }

        void Update()
        {
            if (gone || plugin == null) return;
            try { Step(Time.deltaTime); }
            catch (Exception e)
            {
                gone = true;   // картинка остаётся, вход через зеркало выключается; клавиша входа работает
                Plugin.Log("Home: the mirror stopped: " + e);
            }
        }

        void Step(float dt)
        {
            age += dt;
            if (LateCheck != null && age > 0.5f) { var c = LateCheck; LateCheck = null; c(); }
            var hero = HeroController.SilentInstance;
            if (hero == null) return;
            var at = hero.transform.position;

            if (entering)   // светится до смены комнаты; войти не вышло: зеркало гаснет и ждёт снова
            {
                hold = Mathf.MoveTowards(hold, 0f, dt / 0.6f);   // Хорнет падает: шёлк её отпускает
                Show(at);
                if (plugin.HomeMayEnter()) { entering = false; charge = 0f; hold = 1f; }
                return;
            }

            float wantDark = Mathf.Clamp01((31.6f - at.x) / 2.4f) * 0.86f;
            dark = Mathf.MoveTowards(dark, wantDark, dt * 2.5f);
            veil.color = new Color(1f, 1f, 1f, dark);

            bool near = Mathf.Abs(at.x - Plugin.HomeMirrorX) <= Reach && at.y < 9f;
            bool plays = near && HeroPerformanceRegion.IsPerforming && plugin.HomeMayEnter();
            charge = Mathf.Clamp01(charge + (plays ? dt / ChargeTime : -dt / FadeTime));
            Show(at);
            if (charge >= 1f && plays)
            {
                entering = true;
                plugin.HomeEnter();
            }
        }

        void Show(Vector3 hero)
        {
            float k = charge * charge * (3f - 2f * charge);
            glass.color = new Color(1f, 1f, 1f, k);
            shade.color = new Color(1f, 1f, 1f, 0.55f * k);
            float beat = 1f + 0.08f * Mathf.Sin(age * 9f);
            for (int i = 0; i < lights.Count; i++) { var c = lightTint[i]; c.a = Mathf.Clamp01(c.a * k * beat); lights[i].color = c; }
            // нити выходят из зеркала одна за другой и дотягиваются до Хорнет
            for (int i = 0; i < threads.Count; i++)
            {
                var l = threads[i];
                float grow = Mathf.Clamp01((charge - 0.2f - 0.035f * i) / 0.42f);
                l.enabled = grow > 0f;
                if (grow <= 0f) continue;
                float a = i * 2.4f;
                var from = new Vector3(Plugin.HomeMirrorX + 0.28f * Mathf.Cos(a), Plugin.HomeGlassY + 0.28f * Mathf.Sin(a), 0.38f);
                var to = new Vector3(hero.x + 0.55f * Mathf.Sin(i * 1.7f), hero.y - 0.7f + 0.17f * i, -0.02f);
                float bend = 0.75f * Mathf.Sin(i * 3.1f + age * 1.6f);
                for (int j = 0; j < line.Length; j++)
                {
                    float t = grow * j / (line.Length - 1f);
                    line[j] = Vector3.Lerp(from, to, t) + new Vector3(0f, bend * Mathf.Sin(Mathf.PI * t), 0f);
                }
                l.SetPositions(line);
                var tint = new Color(1f, 0.93f, 0.89f, 0.6f * grow * hold);
                l.startColor = tint; l.endColor = new Color(tint.r, tint.g, tint.b, tint.a * 0.6f);
            }
        }
    }
}
