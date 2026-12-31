// DoorBinds.cs: вериги на дверях Атриума. Медальон висит в своём гнезде на двери, если симфония пройдена с этой веригой;
// пройденное копится между прохождениями и хранится по слотам сейва в том же файле, что и сложности (Difficulty.cs).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        internal const string BindMark = " binds";   // запись «Pantheon 1 binds» рядом с «Pantheon 1»
        const int DoorCount = 5;
        const float DoorPicW = 644f, DoorPicH = 840f;   // картинка двери (atrium_red_door), точки
        const float DoorCell = 108f;                    // медальон 84 точки вместе с тенью
        // центры гнёзд на картинке двери, от левого верхнего угла, в порядке BindKeys
        static readonly Vector2[] DoorNest = { new Vector2(163f, 222f), new Vector2(263f, 161f), new Vector2(380f, 161f), new Vector2(480f, 222f) };

        int seqBinds;   // вериги, которые были надеты весь забег

        internal static int BindMask()
        {
            int mask = 0;
            for (int i = 0; i < BindCount; i++) if (BindOn(i)) mask |= 1 << i;
            return mask;
        }

        // Имена битов в файле пройденного: у записи о веригах свои, у остальных сложности
        internal static string[] MarkKeys(string fight) { return fight.EndsWith(BindMark, StringComparison.Ordinal) ? BindKeys : DiffKeys; }

        // Добавляет вериги к уже пройденным. true, если появились новые
        internal static bool MarkBinds(Dictionary<string, int> d, int slot, int pantheon, int binds)
        {
            string name = "Pantheon " + pantheon + BindMark;
            int was = BeatenMask(d, slot, name), now = was | (binds & ((1 << BindCount) - 1));
            if (now == was) return false;
            d[ProgressKey(slot, name)] = now;
            return true;
        }

        // Место медальона на двери: x и y от её середины, в точках картинки, y вверх
        internal static Vector2 DoorNestAt(int i) { return new Vector2(DoorNest[i].x - DoorPicW * 0.5f, DoorPicH * 0.5f - DoorNest[i].y); }

        void BuildDoorBinds(Scene room)
        {
            try
            {
                int slot = SlotNow();
                var log = new List<string>();
                foreach (var root in room.GetRootGameObjects())
                    foreach (var door in root.GetComponentsInChildren<MeshRenderer>(false))
                    {
                        int n;
                        if (!door.name.StartsWith("DoorArt") || !int.TryParse(door.name.Substring(7), out n) || n < 0 || n >= DoorCount) continue;
                        int mask = BeatenMask(beaten, slot, "Pantheon " + (n + 1) + BindMark);
                        if (mask == 0) continue;
                        if (HangBinds(door, mask)) log.Add((n + 1) + ": " + BindNamesOf(mask));
                    }
                Logger.LogInfo("Door binds: save slot " + slot + ", " + (log.Count == 0 ? "no medals" : string.Join("; ", log.ToArray())));
            }
            catch (Exception e) { Logger.LogWarning("Door binds: medals were not put on the doors: " + e.Message); }
        }

        static string BindNamesOf(int mask)
        {
            var on = new List<string>();
            for (int i = 0; i < BindCount; i++) if ((mask & (1 << i)) != 0) on.Add(BindKeys[i]);
            return on.Count == 0 ? "none" : string.Join(", ", on.ToArray());
        }

        // Все медальоны двери — одна сетка. Материал берём у самой двери: тот же шейдер, без своего света.
        bool HangBinds(MeshRenderer door, int mask)
        {
            var tex = RoomPicture("door_binds");
            var filter = door.GetComponent<MeshFilter>();
            if (tex == null || door.sharedMaterial == null || filter == null || filter.sharedMesh == null) return false;
            var box = filter.sharedMesh.bounds;
            float k = box.size.x / DoorPicW, half = DoorCell * 0.5f * k;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var tri = new List<int>();
            for (int i = 0; i < BindCount; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                Vector2 at = DoorNestAt(i) * k;
                float x = box.center.x + at.x, y = box.center.y + at.y, u0 = i / (float)BindCount, u1 = (i + 1) / (float)BindCount;
                int b = v.Count;
                v.Add(new Vector3(x - half, y - half, 0f)); uv.Add(new Vector2(u0, 0f));
                v.Add(new Vector3(x - half, y + half, 0f)); uv.Add(new Vector2(u0, 1f));
                v.Add(new Vector3(x + half, y + half, 0f)); uv.Add(new Vector2(u1, 1f));
                v.Add(new Vector3(x + half, y - half, 0f)); uv.Add(new Vector2(u1, 0f));
                for (int j = 0; j < 4; j++) c.Add(Color.white);
                tri.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            var mesh = new Mesh { name = "DoorBinds" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(c); mesh.SetTriangles(tri, 0);
            // границы как у двери: порядок рисования считается от их середины, и медальоны, стоящие чуть ближе, всегда поверх двери
            mesh.bounds = box;
            var go = new GameObject("DoorBinds");
            go.layer = door.gameObject.layer;
            go.transform.SetParent(door.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = new Material(door.sharedMaterial) { mainTexture = tex };
            mr.sortingLayerID = door.sortingLayerID;
            mr.sortingOrder = door.sortingOrder;
            return true;
        }
    }
}
