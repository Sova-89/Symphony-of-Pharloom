// DoorBackdrop.cs: фон за дверями симфоний в Атриуме: тёмные жгуты шёлка, красное свечение и когти вокруг каждой двери.
// Картинки door_back (общая для дверей 1–3), door_back4 и door_back5 лежат в symphony_room_art (дописывает Tools/pack_door_back.py).
// Своя картинка с тем же именем в папке Textures рядом с DLL важнее вшитой. Нет картинки: остаётся прежний фон комнаты.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const float DoorBackDepth = 0.03f;      // насколько фон дальше двери: дверь на Z 0,5, декор комнаты за ней с 0,55
        const string DoorSpire = "Loom_Room_0035_5";
        const int DoorSpireAt = 2;              // третья дверь: перед ней стоял чёрный шпиль

        // Кусок картинки за одной дверью. Края в клетках от середины двери; U — какая часть картинки по ширине.
        // Общая картинка разрезана между дверями: порядок рисования считается от середины куска, и каждый кусок держится своей двери.
        internal struct DoorBack
        {
            internal string Pic; internal float Left, Right, Bottom, Top, U0, U1;
            internal DoorBack(string pic, float left, float right, float bottom, float top, float u0, float u1)
            { Pic = pic; Left = left; Right = right; Bottom = bottom; Top = top; U0 = u0; U1 = u1; }
        }

        // Картинка нарисована в координатах комнаты (x0..x1, y0..y1), дверь стоит серединой в (x, y), кусок занимает from..to
        static DoorBack BackOf(string pic, float x, float y, float x0, float x1, float y0, float y1, float from, float to)
        { return new DoorBack(pic, from - x, to - x, y0 - y, y1 - y, (from - x0) / (x1 - x0), (to - x0) / (x1 - x0)); }

        internal static readonly DoorBack[] DoorBacks =
        {
            BackOf("door_back", 98.27f, 38.2f, 84f, 130f, 33.5f, 46f, 84f, 103.9f),
            BackOf("door_back", 109.52f, 38.2f, 84f, 130f, 33.5f, 46f, 103.9f, 115.4f),
            BackOf("door_back", 121.27f, 38.2f, 84f, 130f, 33.5f, 46f, 115.4f, 130f),
            BackOf("door_back4", 148.45f, 38.2f, 140f, 165f, 33.5f, 51f, 140f, 165f),
            BackOf("door_back5", 148.7f, 64.2f, 139f, 159f, 59.5f, 73.5f, 139f, 159f),
        };

        void BuildDoorBacks(Scene room)
        {
            try
            {
                var mats = new Dictionary<string, Material>();
                var log = new List<string>();
                int spires = 0;
                foreach (var root in room.GetRootGameObjects())
                    foreach (var door in root.GetComponentsInChildren<MeshRenderer>(false))
                    {
                        int n;
                        if (!door.name.StartsWith("DoorArt") || !int.TryParse(door.name.Substring(7), out n) || n < 0 || n >= DoorBacks.Length) continue;
                        if (!HangBack(door, DoorBacks[n], mats)) continue;
                        log.Add((n + 1).ToString());
                        if (n == DoorSpireAt) spires = HideSpires(room, door.transform.position);
                    }
                Logger.LogInfo("Door background: doors " + (log.Count == 0 ? "none" : string.Join(", ", log.ToArray())) + ", spires hidden " + spires);
            }
            catch (Exception e) { Logger.LogWarning("Door background: the room keeps the old one: " + e.Message); }
            try { BuildVault(room); }   // AtriumVault.cs, до ClearDoors
            catch (Exception e) { Logger.LogWarning("Vault: not built: " + e.Message); }
            try { ClearDoors(room); }
            catch (Exception e) { Logger.LogWarning("Doors: the silk in front stays: " + e.Message); }
            try { FillGround(room); }
            catch (Exception e) { Logger.LogWarning("Ground: not filled: " + e.Message); }
        }

        // Материал берём у самой двери: тот же шейдер, без своего света
        bool HangBack(MeshRenderer door, DoorBack b, Dictionary<string, Material> mats)
        {
            Material mat;
            if (!mats.TryGetValue(b.Pic, out mat))
            {
                var tex = RoomPicture(b.Pic);
                mat = tex == null || door.sharedMaterial == null ? null : new Material(door.sharedMaterial) { mainTexture = tex };
                mats[b.Pic] = mat;
            }
            if (mat == null) return false;
            var mesh = new Mesh { name = "DoorBack" };
            mesh.vertices = new[] { new Vector3(b.Left, b.Bottom), new Vector3(b.Left, b.Top), new Vector3(b.Right, b.Top), new Vector3(b.Right, b.Bottom) };
            mesh.uv = new[] { new Vector2(b.U0, 0f), new Vector2(b.U0, 1f), new Vector2(b.U1, 1f), new Vector2(b.U1, 0f) };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            // середина границ там же, где у двери, поэтому фон всегда рисуется раньше неё; размер с запасом на весь кусок
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(2f * Mathf.Max(-b.Left, b.Right), 2f * Mathf.Max(-b.Bottom, b.Top), 0f));
            var go = new GameObject("DoorBack");
            go.layer = door.gameObject.layer;
            go.transform.SetParent(door.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, DoorBackDepth);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingLayerID = door.sortingLayerID;
            mr.sortingOrder = door.sortingOrder;
            return true;
        }

        // Чёрный шпиль переднего плана закрывал третью дверь. Шпили на заднем плане остаются.
        int HideSpires(Scene room, Vector3 door)
        {
            int n = 0;
            foreach (var root in room.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(false))
                {
                    if (r.sprite == null || !r.sprite.name.StartsWith(DoorSpire)) continue;
                    var p = r.transform.position;
                    if (p.z > door.z - 1f || Mathf.Abs(p.x - door.x) > 4f || Mathf.Abs(p.y - door.y) > 6f) continue;
                    r.enabled = false; n++;
                }
            return n;
        }

        // Шёлк, который закрывал первую и пятую двери: клубки сдвинуты к потолку, чёрные нити прямо перед дверью спрятаны.
        // Имена как в сцене, без номера; номера ниже. Сдвиг в клетках.
        struct SilkEdit
        {
            internal string Name; internal string Numbers; internal float X, Y; internal bool Hide;
            internal SilkEdit(string name, string numbers, float x, float y) { Name = name; Numbers = numbers; X = x; Y = y; Hide = false; }
            internal SilkEdit(string name, string numbers) { Name = name; Numbers = numbers; X = Y = 0f; Hide = true; }
        }

        static readonly SilkEdit[] SilkEdits =
        {
            // первая дверь
            new SilkEdit("Стена (перед) · двери 1-3 · ", "13 16", -3.5f, 3f),
            new SilkEdit("Стена (перед) · двери 1-3 · ", "12", -6f, 4.2f),
            new SilkEdit("Стена (перед) · двери 1-3 · ", "04"),
            new SilkEdit("Паутина под полом (перед) · двери 1-3 · ", "01 11"),
            // верхний этаж слева кончается на 6 клеток дальше (RoomGround.cs): столб у края переезжает вместе с краем
            new SilkEdit("Стена · верх, скамейка · ", "02", -6f, 0f),
            new SilkEdit("Стена (перед) · верх, скамейка · ", "21 24", -6f, 0f),
            new SilkEdit("Стена (перед) · верх, скамейка · ", "22 23"),
            // пятая дверь: весь козырёк выше на 5,2. «Стена (фон) 01» стоит на той же глубине, что и дверь, и рисовалась поверх неё
            new SilkEdit("Стена (перед) · дверь 5 · ", "01 02 03 04 05 06 07 08", 0f, 5.2f),
            new SilkEdit("Стена (фон) · дверь 5 · ", "01", 0f, 5.2f),
            new SilkEdit("Пол, тень (перед) · дверь 5 · ", "02 03 04 05 06 07", 0f, 5.2f),
            new SilkEdit("Пол, нити (перед) · дверь 5 · ", "01 03 05", 0f, 5.2f),
            new SilkEdit("Паутина под полом (перед) · дверь 5 · ", "01 03 05 06 13"),
            new SilkEdit("Белая паутина (перед) · дверь 5 · ", "01 02 03 04 05 07"),
        };

        void ClearDoors(Scene room)
        {
            var edits = new Dictionary<string, SilkEdit>();
            foreach (var e in SilkEdits)
                foreach (var num in e.Numbers.Split(' ')) edits[e.Name + num] = e;
            int moved = 0, hidden = 0;
            foreach (var root in room.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(false))
                {
                    SilkEdit e;
                    if (!edits.TryGetValue(r.name, out e)) continue;
                    if (e.Hide) { r.enabled = false; hidden++; }
                    else { r.transform.position += new Vector3(e.X, e.Y, 0f); moved++; }
                }
            Logger.LogInfo("Doors: silk moved " + moved + ", hidden " + hidden + " of " + edits.Count);
        }

        // Пол, стены и платформы Атриума были пустыми внутри, сквозь них просвечивал фон. Каждый коллайдер заливается чёрным
        // на той же глубине 0,02, что пол и стены в Зале и в комнате отдыха: фон позади, рисунок пола спереди.
        const float GroundDepth = 0.02f;
        const float GroundTop = 63f;            // выше этого потолки комнаты со скамейкой: там ступеньки заливки закрыли бы луч света

        // Свод левее первой двери: низ заливки спрятан за шёлком
        static readonly Vector2[] GroundLeft =
        {
            new Vector2(79f, 60f), new Vector2(79f, 52f), new Vector2(68.5f, 52f), new Vector2(68.5f, 50.4f), new Vector2(71f, 49.6f),
            new Vector2(74f, 48.8f), new Vector2(77f, 48.6f), new Vector2(79f, 47.8f), new Vector2(81f, 47.5f), new Vector2(83f, 46.4f),
            new Vector2(85f, 44.8f), new Vector2(87f, 43.6f), new Vector2(88f, 43f), new Vector2(93f, 43f), new Vector2(93f, 44f),
            new Vector2(94f, 44f), new Vector2(94f, 45f), new Vector2(93.2f, 47f), new Vector2(93.6f, 50.5f), new Vector2(93.2f, 56f),
            new Vector2(91.5f, 60f),
        };

        // Над дверями 1–3: низ заливки спрятан за шёлковым сводом (AtriumVault.cs), красный свет остаётся под ним
        static readonly Vector2[] GroundVault =
        {
            new Vector2(91.5f, 60f), new Vector2(93.2f, 56f), new Vector2(93.6f, 50.5f), new Vector2(96f, 50.2f), new Vector2(98f, 51.5f),
            new Vector2(99.5f, 50.4f), new Vector2(102f, 48.8f), new Vector2(105f, 48.8f), new Vector2(107f, 50f), new Vector2(108.3f, 52f),
            new Vector2(110f, 51.4f), new Vector2(113f, 49.4f), new Vector2(118f, 47.6f), new Vector2(122f, 49f), new Vector2(126f, 51.6f),
            new Vector2(130f, 53.4f), new Vector2(134f, 55f), new Vector2(134f, 60f),
        };

        // Свод над нижней дверью: коллайдер идёт ступеньками ниже шёлка, поэтому низ заливки повторяет шёлк
        static readonly Vector2[] GroundArch =
        {
            new Vector2(96f, 32f), new Vector2(96f, 20.5f), new Vector2(103f, 20.5f), new Vector2(107f, 23f), new Vector2(111f, 26f),
            new Vector2(115f, 28.5f), new Vector2(118.6f, 29.3f), new Vector2(122.5f, 28.5f), new Vector2(126f, 26f), new Vector2(129.5f, 23f),
            new Vector2(132f, 21.5f), new Vector2(134f, 21.5f), new Vector2(134f, 32f),
        };

        // Глыба под четвёртой дверью: справа заливка идёт под нарисованным шёлком, ступенек пола (RoomGround.cs) не видно
        static readonly Vector2[] GroundRight =
        {
            new Vector2(139f, 32f), new Vector2(139f, 22f), new Vector2(141f, 22f), new Vector2(142f, 21.5f), new Vector2(144f, 19.7f),
            new Vector2(146f, 18.4f), new Vector2(148f, 17.6f), new Vector2(150f, 15.8f), new Vector2(151.5f, 14.6f), new Vector2(154f, 14f),
            new Vector2(156f, 13.4f), new Vector2(158f, 12.7f), new Vector2(160f, 12.7f), new Vector2(163f, 13f), new Vector2(164f, 17f),
            new Vector2(165.3f, 22f), new Vector2(167f, 27f), new Vector2(168.5f, 29.4f), new Vector2(166f, 30.8f), new Vector2(163f, 32f),
            new Vector2(160f, 33f), new Vector2(158f, 33.5f), new Vector2(158f, 32f),
        };

        // Низ слева с проходом к выходу (ExitPath.cs): заливка уходит за левый край камеры (62), чтобы свет не упирался в чёрную стену
        static readonly Vector2[] GroundPassage =
        {
            new Vector2(40f, 0f), new Vector2(96f, 0f), new Vector2(96f, 13f), new Vector2(44f, 13f), new Vector2(44f, 18.4f), new Vector2(70f, 18.4f),
            new Vector2(78f, 18.2f), new Vector2(85f, 18.9f), new Vector2(87.5f, 19.5f), new Vector2(92f, 18.3f), new Vector2(93.5f, 17.6f),
            new Vector2(96f, 17.9f), new Vector2(96f, 32f), new Vector2(40f, 32f),
        };

        // Что заливать у этого коллайдера; null: ничего
        internal static Vector2[] GroundShape(Vector2[] p)
        {
            if (p == null || p.Length < 3) return null;
            Vector2 lo = p[0], hi = p[0];
            foreach (var q in p) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
            if (lo.y >= GroundTop) return null;
            if (hi.x - lo.x < 3f && hi.y - lo.y < 1.5f) return null;                        // одинокий невидимый уступ
            if (Mathf.Abs(lo.y - 18f) < 0.5f && Mathf.Abs(lo.x - 128f) < 0.5f) return null; // правая часть свода входит в GroundArch
            if (Mathf.Abs(lo.y - 18f) < 0.5f && Mathf.Abs(lo.x - 96f) < 0.5f) return GroundArch;
            if (Mathf.Abs(lo.y - 43f) < 0.5f && Mathf.Abs(lo.x - 96f) < 0.5f) return GroundVault;
            if (Mathf.Abs(lo.y - 40.7f) < 0.5f && Mathf.Abs(lo.x - 68.3f) < 0.5f) return GroundLeft;   // контур уже новый (RoomGround.cs)
            if (Mathf.Abs(lo.y - 12.7f) < 0.5f && Mathf.Abs(lo.x - 139f) < 0.5f) return GroundRight;   // контур уже новый (RoomGround.cs)
            if (Mathf.Abs(lo.y) < 0.5f && Mathf.Abs(lo.x - 64f) < 0.5f && Mathf.Abs(hi.x - 96f) < 0.5f) return GroundPassage;
            if (lo.y < 1f && lo.x > 37f && hi.x < 64.5f) return null;                       // столбы левее стены: их место занимает GroundPassage
            return p;
        }

        void FillGround(Scene room)
        {
            Material mat = null;
            var walls = new List<EdgeCollider2D>();
            foreach (var root in room.GetRootGameObjects())
            {
                walls.AddRange(root.GetComponentsInChildren<EdgeCollider2D>(false));
                if (mat != null) continue;
                foreach (var door in root.GetComponentsInChildren<MeshRenderer>(false))
                    if (door.name.StartsWith("DoorArt") && door.sharedMaterial != null)
                    { mat = new Material(door.sharedMaterial) { mainTexture = Texture2D.whiteTexture, color = Color.black }; break; }
            }
            if (mat == null) { Logger.LogWarning("Ground: no door material, not filled"); return; }
            int filled = 0;
            foreach (var wall in walls)
            {
                if (!wall.name.StartsWith("Terrain")) continue;
                var shape = GroundShape(wall.points);
                if (shape == null) continue;
                var points = new List<Vector2>(shape);
                var tris = Triangulate(points);
                if (tris.Count == 0) continue;
                var verts = new Vector3[points.Count];
                var colors = new Color[points.Count];
                for (int i = 0; i < verts.Length; i++) { verts[i] = points[i] + wall.offset; colors[i] = Color.white; }
                var mesh = new Mesh { name = "GroundFill" };
                mesh.vertices = verts;
                mesh.uv = new Vector2[verts.Length];
                mesh.colors = colors;
                mesh.triangles = tris.ToArray();
                mesh.RecalculateBounds();
                var go = new GameObject("GroundFill");
                go.transform.SetParent(wall.transform, false);
                go.transform.localPosition = new Vector3(0f, 0f, GroundDepth);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                filled++;
            }
            Logger.LogInfo("Ground: filled " + filled + " of " + walls.Count + " colliders");
        }

        // Многоугольник без самопересечений в треугольники. Повторы и точки на прямой убираются из самого списка.
        internal static List<int> Triangulate(List<Vector2> p)
        {
            for (int i = p.Count - 1; i >= 0 && p.Count >= 3; i--)
            {
                Vector2 a = p[(i + p.Count - 1) % p.Count], b = p[i], c = p[(i + 1) % p.Count];
                if ((a - b).sqrMagnitude < 1e-6f || Mathf.Abs(Turn(a, b, c)) < 1e-5f) p.RemoveAt(i);
            }
            var tris = new List<int>();
            if (p.Count < 3) return tris;
            float area = 0f;
            for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; area += a.x * b.y - b.x * a.y; }
            float side = area > 0f ? 1f : -1f;
            var left = new List<int>();
            for (int i = 0; i < p.Count; i++) left.Add(i);
            while (left.Count >= 3)
            {
                bool cut = false;
                for (int i = 0; i < left.Count; i++)
                {
                    int ia = left[(i + left.Count - 1) % left.Count], ib = left[i], ic = left[(i + 1) % left.Count];
                    float turn = Turn(p[ia], p[ib], p[ic]) * side;
                    if (turn < -1e-5f) continue;
                    if (turn > 1e-5f)
                    {
                        bool inside = false;
                        foreach (int k in left)
                            if (k != ia && k != ib && k != ic && Turn(p[ia], p[ib], p[k]) * side >= 0f
                                && Turn(p[ib], p[ic], p[k]) * side >= 0f && Turn(p[ic], p[ia], p[k]) * side >= 0f) { inside = true; break; }
                        if (inside) continue;
                        tris.Add(ia); tris.Add(ib); tris.Add(ic);
                    }
                    left.RemoveAt(i);
                    cut = true;
                    break;
                }
                if (!cut) break;
            }
            return tris;
        }

        static float Turn(Vector2 a, Vector2 b, Vector2 c) { return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); }
    }
}
