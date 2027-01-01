// RoomGround.cs: твёрдые края комнат мода по рисунку. Раньше потолки Атриума шли ступеньками мимо шёлка (невидимые зубцы в воздухе,
// а нарисованный шёлк ничего не держал), у пьедесталов Зала торчали невидимые углы, в комнате отдыха над стенами была щель.
// Здесь контуры заменяются при загрузке комнаты, сама сцена Unity не меняется. Числа в координатах комнаты, пишет их gencs.py.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        // Старый контур узнаём по его краям (слева, снизу, справа, сверху). Без новых точек: контур убирается
        internal struct GroundEdit
        {
            internal float Left, Bottom, Right, Top; internal float[] Shape;
            internal GroundEdit(float left, float bottom, float right, float top, params float[] shape)
            { Left = left; Bottom = bottom; Right = right; Top = top; Shape = shape; }
        }

        internal static readonly GroundEdit[] AtriumGround =
        {
            new GroundEdit(73.68f, 38.06f, 76.07f, 39.06f),
            new GroundEdit(96f, 18f, 128f, 32f,
                96f, 32f, 96f, 17.9f, 103f, 17.8f, 104.5f, 18.5f, 107f, 19.3f, 109f, 19.7f, 110.5f, 21f, 113f, 23f, 115f, 23.7f,
                116.5f, 24.5f, 118f, 23.5f, 121f, 22.6f, 123f, 21.6f, 124.5f, 20.5f, 128f, 20f, 128f, 32f),
            new GroundEdit(64f, 0f, 96f, 32f,
                // слева проход к выходу (ExitPath.cs), его стена на x 66
                64f, 0f, 96f, 0f, 96f, 13f, 66f, 13f, 66f, 18.4f, 70f, 18.4f, 78f, 18.2f, 85f, 18.9f, 87.5f, 19.5f, 92f, 18.3f, 93.5f, 17.6f, 96f, 17.9f, 96f, 32f,
                64f, 32f),
            new GroundEdit(85f, 41f, 96f, 60f,
                79f, 60f, 79f, 52f, 68.3f, 52f, 68.3f, 49.8f, 71f, 48.5f, 74f, 47.5f, 77f, 47.3f, 79f, 46.5f, 81f, 46.3f, 83f, 45.2f,
                85f, 43.5f, 86f, 42.9f, 88f, 41.5f, 90f, 40.7f, 92f, 40.7f, 94f, 42.1f, 95f, 45f, 96f, 47.6f, 96f, 60f),
            new GroundEdit(96f, 43f, 128f, 60f,
                96f, 60f, 96f, 47.6f, 97.5f, 49f, 99f, 48.6f, 101f, 47.1f, 103f, 46.4f, 105f, 46.5f, 107.5f, 47.5f, 109.5f, 47.8f,
                111f, 46.9f, 113f, 45.8f, 114.5f, 45.2f, 119f, 45.2f, 121f, 46.6f, 124f, 47f, 126f, 46f, 126f, 43f, 128f, 43f,
                128f, 60f),
            new GroundEdit(139f, 22f, 158f, 32f,
                139f, 32f, 139f, 22f, 141f, 22f, 142f, 21.5f, 144f, 19.7f, 146f, 18.4f, 148f, 17.6f, 150f, 15.8f, 151.5f, 14.6f,
                154f, 14f, 156f, 13.4f, 158f, 12.7f, 160f, 12.7f, 163f, 13f,
                // правее четвёртой двери шёлк нарисован до x 170, а пол кончался на 159,5: Хорнет проваливалась сквозь рисунок на
                // уступ и видела ровный край заливки. Верх ступеньками, а не склоном: по склону она сползает
                164f, 17f, 165.3f, 22f, 167f, 27f, 169.6f, 29.6f, 169.6f, 30.2f, 167.7f, 30.2f, 167.7f, 31f, 165.7f, 31f, 165.7f, 32f,
                163.5f, 32f, 163.5f, 33f, 161.5f, 33f, 161.5f, 34f, 158f, 34f, 158f, 32f),
            new GroundEdit(139f, 32f, 158f, 34f,
                139f, 32f, 158f, 32f, 158f, 34f, 139f, 34f),
            new GroundEdit(141f, 43f, 156f, 60f,
                141f, 43f, 143f, 43f, 143f, 45f, 145f, 45f, 145f, 46f, 152f, 46f, 152f, 45f, 154f, 45f, 154f, 43f, 156f, 43f,
                156f, 59.2f, 157.5f, 59.4f, 157.5f, 60f, 141f, 60f),
            new GroundEdit(82.49f, 72.89f, 106.62f, 92.2f),
            new GroundEdit(86f, 64f, 96f, 90f),
            new GroundEdit(96f, 66f, 128f, 90f),
            new GroundEdit(128f, 64f, 130f, 90f),
            new GroundEdit(122.06f, 72.56f, 170.6f, 97.57f),
        };

        // Потолок верхнего этажа: столбы по бокам от луча света и шёлк над скамейкой и пятой дверью
        internal static readonly float[][] AtriumCeiling =
        {
            new[] { 89.3f, 64f, 91.2f, 64f, 91.2f, 76.5f, 101.8f, 76.5f, 101.8f, 68.6f, 103.1f, 68.6f, 103.1f, 72.5f, 106f, 71.9f,
                107.5f, 70.2f, 109f, 68.5f, 111f, 67.5f, 113f, 66.5f, 117f, 66.5f, 119f, 68f, 121f, 69.4f, 123f, 70.7f, 126f, 72.4f,
                128f, 72.4f, 131f, 73.8f, 134f, 74.3f, 137f, 72.9f, 140f, 72f, 148f, 72.2f, 151f, 72.8f, 154f, 74.7f, 157f, 75.6f,
                158.5f, 76.8f, 159f, 90f, 82f, 90f, 82.5f, 86f, 86f, 79.5f, 89.3f, 75f },
        };

        // Комната отдыха: шёлк справа и щели между стенами и потолком
        internal static readonly float[][] RestCeiling =
        {
            new[] { -4f, 22f, -4f, 19.9f, -2f, 17.5f, 0f, 16.3f, 2f, 14.3f, 4f, 13.3f, 5f, 12.6f, 6f, 11f, 8f, 10f, 10f, 9.5f, 12f, 8.2f,
                13.5f, 7.5f, 16f, 7.05f, 18.8f, 7.05f, 18.8f, 22f },
            new[] { -22f, 17.5f, -20f, 17.5f, -20f, 22f, -22f, 22f },
            new[] { 18.8f, 17.5f, 20.8f, 17.5f, 20.8f, 22f, 18.8f, 22f },
        };

        // Чаша пьедестала Зала, от середины её верхнего края
        internal static readonly float[] PedestalBowl =
        {
            -3f, 0f, 3f, 0f, 2.9f, -0.4f, 2.55f, -0.84f, 1.9f, -1.1f, 1.2f, -1.3f, 0f, -1.45f, -1.2f, -1.3f, -1.9f, -1.1f,
            -2.55f, -0.84f, -2.9f, -0.4f
        };

        internal static Vector2[] GroundPoints(float[] v, bool closed)
        {
            var p = new Vector2[v.Length / 2 + (closed ? 1 : 0)];
            for (int i = 0; i < v.Length / 2; i++) p[i] = new Vector2(v[2 * i], v[2 * i + 1]);
            if (closed) p[p.Length - 1] = p[0];
            return p;
        }

        // Номер правки для контура, -1: контур остаётся как был
        internal static int GroundEditOf(Vector2[] p)
        {
            if (p == null || p.Length < 3) return -1;
            Vector2 lo = p[0], hi = p[0];
            foreach (var q in p) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
            for (int i = 0; i < AtriumGround.Length; i++)
            {
                var e = AtriumGround[i];
                if (Mathf.Abs(lo.x - e.Left) < 0.3f && Mathf.Abs(lo.y - e.Bottom) < 0.3f
                    && Mathf.Abs(hi.x - e.Right) < 0.3f && Mathf.Abs(hi.y - e.Top) < 0.3f) return i;
            }
            return -1;
        }

        // Вызывать после сдвига комнаты на Offset и до BuildDoorBacks: заливка берёт уже новые контуры
        void FixGround(Scene room)
        {
            try
            {
                if (room.name == SceneAtrium) FixAtriumGround(room);
                else if (room.name == SceneHall) FixHallGround(room);
                else if (room.name == SceneRest)
                {
                    foreach (var shape in RestCeiling) AddGround(room, shape);
                    Logger.LogInfo("Ground: rest room, " + RestCeiling.Length + " edges added");
                }
            }
            catch (Exception e) { Logger.LogWarning("Ground: the old edges stay in " + room.name + ": " + e.Message); }
        }

        void FixAtriumGround(Scene room)
        {
            int changed = 0, removed = 0;
            foreach (var root in room.GetRootGameObjects())
                foreach (var wall in root.GetComponentsInChildren<EdgeCollider2D>(false))
                {
                    if (!wall.name.StartsWith("Terrain")) continue;
                    int n = GroundEditOf(wall.points);
                    if (n < 0) continue;
                    var shape = AtriumGround[n].Shape;
                    // объект гасим целиком: GetComponentsInChildren(false) в FillGround его уже не увидит
                    if (shape == null || shape.Length == 0) { wall.gameObject.SetActive(false); removed++; }
                    else { wall.points = GroundPoints(shape, true); changed++; }
                }
            foreach (var shape in AtriumCeiling) AddGround(room, shape);
            Logger.LogInfo("Ground: Atrium edges follow the silk: changed " + changed + ", removed " + removed + " of " + AtriumGround.Length
                + ", added " + AtriumCeiling.Length);
        }

        void FixHallGround(Scene room)
        {
            int bowls = 0, hidden = 0;
            foreach (var root in room.GetRootGameObjects())
            {
                foreach (var box in root.GetComponentsInChildren<BoxCollider2D>(false))
                {
                    if (!box.name.StartsWith("PedBase") || !box.enabled) continue;
                    var s = box.transform.lossyScale;
                    if (Mathf.Abs(s.x) < 0.01f || Mathf.Abs(s.y) < 0.01f) continue;
                    var top = box.offset + new Vector2(0f, box.size.y * 0.5f);
                    var p = GroundPoints(PedestalBowl, false);
                    for (int i = 0; i < p.Length; i++) p[i] = top + new Vector2(p[i].x / s.x, p[i].y / s.y);
                    var bowl = box.gameObject.AddComponent<PolygonCollider2D>();
                    bowl.sharedMaterial = box.sharedMaterial;
                    bowl.points = p;
                    box.enabled = false;
                    bowls++;
                }
                // верхний ряд без статуй и без твёрдого: под самым потолком на нём не встать
                foreach (var r in root.GetComponentsInChildren<Renderer>(false))
                    if (r.name == "Plat PedBaseL25" || r.name == "Plat PedBaseR25" || r.name == "Plat PedTopL25" || r.name == "Plat PedTopR25")
                    { r.enabled = false; hidden++; }
            }
            Logger.LogInfo("Ground: Hall pedestals shaped " + bowls + ", empty plates hidden " + hidden);
        }

        void AddGround(Scene room, float[] shape)
        {
            var go = new GameObject("Terrain (Symphony)");
            SceneManager.MoveGameObjectToScene(go, room);
            go.layer = 8;   // твёрдая земля
            go.transform.position = Offset;
            go.AddComponent<EdgeCollider2D>().points = GroundPoints(shape, true);
        }
    }
}
