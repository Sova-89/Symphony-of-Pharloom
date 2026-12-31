// HallDoor.cs: дверь внизу Зала (выход в Атриум) в стиле дверей Атриума: красный фон и когти, без кружков под вериги.
// Картинки hall_door и hall_door_back лежат в symphony_room_art (дописывает Tools/pack_hall_door.py).
// Нет картинок: дверь остаётся прежней. Вызов до разбора маркеров комнаты: подсказка и точка входа едут вместе с дверью.
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const float HallDoorShift = -1.1f;      // чтобы когти не упирались в стену (её край на 12,5)

        // Фон в клетках: по ширине от середины двери, по высоте от пола Зала
        const float HallBackLeft = -5.49f, HallBackRight = 4.09f, HallBackBottom = -0.368f, HallBackTop = 8.991f;

        void DressHallDoor(Scene room)
        {
            try
            {
                Texture2D face = RoomPicture("hall_door"), back = RoomPicture("hall_door_back");
                if (face == null || back == null) { Logger.LogWarning("Hall door: no pictures, the old one stays"); return; }
                MeshRenderer art = null;
                foreach (var root in room.GetRootGameObjects())
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>(false))
                        if (r.name == "Door" && r.sharedMaterial != null) art = r;
                if (art == null) { Logger.LogWarning("Hall door: not found, nothing changed"); return; }

                int moved = 0;
                foreach (var root in room.GetRootGameObjects())
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        if (t == art.transform || t.name == "Door_Atrium" || t.name == "DoorArt Door_Atrium")
                        { t.position += new Vector3(HallDoorShift, 0f, 0f); moved++; }

                art.sharedMaterial = new Material(art.sharedMaterial) { mainTexture = face };
                float x = art.transform.position.x, z = art.transform.position.z;
                HallQuads(room, art, "HallBack", new Material(art.sharedMaterial) { mainTexture = back }, z + 0.03f,
                    new[] { x + HallBackLeft, x + HallBackRight }, new[] { HallBackBottom, HallBackTop }, (u, v) => Color.white);

                // тень у обеих стен вместо ровного края фона; кверху сходит на нет
                var dark = new Material(art.sharedMaterial) { mainTexture = Texture2D.whiteTexture };
                var ys = new[] { 0f, 14f, 22f };
                foreach (float side in new[] { 1f, -1f })
                {
                    var xs = new float[7];
                    for (int i = 0; i < xs.Length; i++) xs[i] = side * (9.6f + 3.3f * i / (xs.Length - 1));
                    HallQuads(room, art, "HallShade", dark, z + 0.06f, xs, ys,
                        (u, v) => new Color(0f, 0f, 0f, Mathf.Pow(u, 1.3f) * (v > 0.99f ? 0f : 1f)));
                }
                Logger.LogInfo("Hall door: dressed, moved " + moved);
            }
            catch (Exception e) { Logger.LogWarning("Hall door: " + e.Message); }
        }

        // Сетка из прямоугольников в координатах комнаты (до общего сдвига Offset). Цвет берётся по доле ширины и высоты.
        static void HallQuads(Scene room, MeshRenderer like, string name, Material mat, float z, float[] xs, float[] ys, Func<float, float, Color> tint)
        {
            int w = xs.Length, h = ys.Length;
            var verts = new Vector3[w * h];
            var uv = new Vector2[w * h];
            var colors = new Color[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float u = i / (w - 1f), v = j / (h - 1f);
                    verts[j * w + i] = new Vector3(xs[i], ys[j], 0f);
                    uv[j * w + i] = new Vector2(u, v);
                    colors[j * w + i] = tint(u, v);
                }
            var tris = new int[(w - 1) * (h - 1) * 6];
            int n = 0;
            for (int j = 0; j < h - 1; j++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = j * w + i;
                    tris[n++] = a; tris[n++] = a + w; tris[n++] = a + w + 1;
                    tris[n++] = a; tris[n++] = a + w + 1; tris[n++] = a + 1;
                }
            var mesh = new Mesh { name = name, vertices = verts, uv = uv, colors = colors, triangles = tris };
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, room);
            go.layer = like.gameObject.layer;
            go.transform.position = new Vector3(0f, 0f, z);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingLayerID = like.sortingLayerID;
            mr.sortingOrder = like.sortingOrder;
        }
    }
}
