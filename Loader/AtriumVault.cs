// AtriumVault.cs: шёлковый свод над дверями 1–3 Атриума. Картинки берутся у спрайтов самой комнаты, новых в DLL нет.
// Таблицу пишет gen.py (symphony-atrium-top): положение в координатах комнаты, Z, поворот, масштаб (минус по Y: отражение), цвет.
// Куски с Z меньше нуля стоят ближе героини, поэтому все они лежат внутри потолка, где она не бывает.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        internal struct VaultPiece
        {
            internal int Pic; internal float X, Y, Z, Turn, SX, SY; internal Color Tint;
            internal VaultPiece(int pic, float x, float y, float z, float turn, float sx, float sy, float r, float g, float b, float a)
            { Pic = pic; X = x; Y = y; Z = z; Turn = turn; SX = sx; SY = sy; Tint = new Color(r, g, b, a); }
        }

        internal static readonly string[] VaultPics =
        {
            "red_memory__0003_1",
            "red_memory__0007_1",
            "red_memory__0006_1",
            "red_memory__0008_1",
            "red_memory__0002_1",
            "cradle_air_web_0000_1",
            "cradle_air_web_0001_1",
            "memory_ground_white_plat_webs_0000_1",
            "deep_nest_webs_0001_Layer-2",
        };

        internal static readonly VaultPiece[] VaultPieces =
        {
            new VaultPiece(0, 101.202f, 53.614f, 0.64f, 82f, 0.849f, 0.374f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 101.427f, 52.447f, 0.637f, -92.63f, 0.615f, 0.671f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(2, 98.845f, 53.57f, 0.63f, 70.12f, 0.573f, -0.372f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(1, 107.861f, 53.177f, 0.628f, -55.24f, 0.648f, 0.716f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(2, 90.826f, 50.837f, 0.627f, 107.01f, 0.466f, -0.349f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(1, 109.788f, 55.387f, 0.626f, -10.1f, 0.648f, 0.716f, 0.317f, 0.151f, 0.166f, 1f),
            new VaultPiece(1, 94.755f, 54.995f, 0.624f, -80.15f, 0.598f, 0.653f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(1, 99.713f, 54.32f, 0.619f, -103.3f, 0.621f, 0.559f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(2, 92.612f, 55.419f, 0.619f, 72.41f, 0.563f, -0.388f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(2, 97.424f, 54.536f, 0.618f, 82.94f, 0.486f, -0.365f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(2, 102.21f, 51.797f, 0.618f, 57.84f, 0.578f, -0.409f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(3, 99.072f, 53.675f, 0.617f, -103.3f, 0.671f, 0.527f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(2, 109.408f, 52.906f, 0.617f, 142.67f, 0.499f, -0.353f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(2, 90.2f, 50.951f, 0.617f, 105.75f, 0.466f, -0.349f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(1, 106.368f, 51.754f, 0.614f, -48.14f, 0.688f, 0.751f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(1, 104.624f, 51.302f, 0.612f, -80.23f, 0.615f, 0.671f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(2, 96.19f, 55.239f, 0.61f, 85.76f, 0.635f, -0.409f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(2, 100.655f, 53.499f, 0.607f, 67.15f, 0.627f, -0.415f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(1, 103.918f, 52.411f, 0.601f, -127.83f, 0.638f, -0.742f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(1, 106.489f, 52.68f, 0.599f, -69.36f, 0.648f, -0.731f, 0.42f, 0.2f, 0.22f, 1f),
            new VaultPiece(2, 98.442f, 54.744f, 0.597f, 67.67f, 0.546f, 0.431f, 0.222f, 0.106f, 0.116f, 1f),
            new VaultPiece(2, 123.021f, 52.43f, 0.59f, 111.02f, 1.535f, 1.079f, 0f, 0f, 0f, 1f),
            new VaultPiece(2, 114.657f, 50.404f, 0.59f, 78.85f, 1.617f, 1.016f, 0f, 0f, 0f, 1f),
            new VaultPiece(4, 107.478f, 55.642f, 0.58f, -84f, 0.436f, 0.347f, 1f, 1f, 1f, 1f),
            new VaultPiece(0, 110.318f, 55.39f, 0.57f, -83f, 0.622f, -0.312f, 1f, 1f, 1f, 1f),
            new VaultPiece(4, 118.627f, 55.641f, 0.57f, -96f, 0.436f, -0.363f, 1f, 1f, 1f, 1f),
            new VaultPiece(0, 126.61f, 55.792f, 0.57f, -94f, 0.622f, 0.416f, 1f, 1f, 1f, 1f),
            new VaultPiece(5, 103.314f, 50.556f, 0.56f, 20f, 0.857f, 0.857f, 1f, 0.72f, 0.74f, 0.6f),
            new VaultPiece(6, 107.987f, 52.625f, 0.56f, 155f, 0.771f, -0.771f, 1f, 0.72f, 0.74f, 0.7f),
            new VaultPiece(5, 114.424f, 54.799f, 0.56f, 60f, 0.791f, 0.791f, 1f, 0.72f, 0.74f, 0.55f),
            new VaultPiece(6, 123.088f, 55.63f, 0.56f, 40f, 0.712f, 0.712f, 1f, 0.72f, 0.74f, 0.5f),
            new VaultPiece(7, 115.6f, 44.6f, 0.52f, 0f, 0.53f, 0.507f, 0.8f, 0.5f, 0.53f, 0.6f),
            new VaultPiece(8, 120.042f, 46.339f, 0.52f, -180f, 0.489f, -0.585f, 0.8f, 0.5f, 0.53f, 0.5f),
            new VaultPiece(7, 124.2f, 47f, 0.52f, -180f, 0.571f, -0.585f, 0.8f, 0.5f, 0.53f, 0.55f),
            new VaultPiece(1, 122.682f, 49.356f, -0.03f, -87.37f, 0.991f, -1.083f, 1f, 1f, 1f, 1f),
            new VaultPiece(2, 126.846f, 51.167f, -0.05f, 109.88f, 0.924f, 0.6f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 112.305f, 50.534f, -0.07f, -124.76f, 1.046f, -1.155f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 109.196f, 54.098f, -0.11f, -169.9f, 1.046f, -1.155f, 0.755f, 0.755f, 0.755f, 1f),
            new VaultPiece(1, 125.447f, 52.378f, -0.15f, -76.7f, 1.002f, -0.902f, 1f, 1f, 1f, 1f),
            new VaultPiece(2, 129.139f, 52.725f, -0.19f, 97.06f, 0.784f, 0.588f, 1f, 1f, 1f, 1f),
            new VaultPiece(2, 121.42f, 48.308f, -0.21f, 122.16f, 0.933f, 0.659f, 1f, 1f, 1f, 1f),
            new VaultPiece(3, 126.481f, 51.337f, -0.23f, -76.7f, 1.082f, -0.849f, 1f, 1f, 1f, 1f),
            new VaultPiece(2, 109.809f, 50.096f, -0.25f, 37.33f, 0.804f, 0.569f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 114.713f, 48.239f, -0.29f, -131.86f, 1.109f, -1.211f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 117.526f, 47.509f, -0.31f, -99.77f, 0.991f, -1.083f, 1f, 1f, 1f, 1f),
            new VaultPiece(2, 123.928f, 51.054f, -0.35f, 112.85f, 1.011f, 0.669f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 118.664f, 49.298f, -0.37f, -52.17f, 1.029f, 1.197f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 114.518f, 49.732f, -0.39f, -110.64f, 1.046f, 1.179f, 1f, 1f, 1f, 1f),
            new VaultPiece(2, 127.496f, 53.062f, -0.41f, 112.33f, 0.88f, -0.694f, 0.528f, 0.528f, 0.528f, 1f),
            new VaultPiece(1, 88.309f, 49.932f, -0.45f, -92.63f, 0.714f, 0.779f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 95.78f, 50.78f, -0.49f, -55.24f, 0.753f, 0.831f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 98.019f, 53.347f, -0.53f, -10.1f, 0.753f, 0.831f, 0.755f, 0.755f, 0.755f, 1f),
            new VaultPiece(2, 89.218f, 49.178f, -0.63f, 57.84f, 0.671f, -0.475f, 1f, 1f, 1f, 1f),
            new VaultPiece(2, 97.578f, 50.465f, -0.67f, 142.67f, 0.579f, -0.409f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 94.047f, 49.128f, -0.71f, -48.14f, 0.798f, 0.872f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 92.021f, 48.602f, -0.73f, -80.23f, 0.714f, 0.779f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 91.202f, 49.891f, -0.79f, -127.83f, 0.741f, -0.862f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 94.187f, 50.203f, -0.81f, -69.36f, 0.753f, -0.849f, 1f, 1f, 1f, 1f),
            // просвет между дверями 1 и 2: зеркальная копия малого свода
            new VaultPiece(1, 107.353f, 48.866f, -0.85f, 92.63f, -0.571f, 0.623f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 101.376f, 49.544f, -0.89f, 55.24f, -0.602f, 0.665f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 99.585f, 51.598f, -0.93f, 10.1f, -0.602f, 0.665f, 0.755f, 0.755f, 0.755f, 1f),
            new VaultPiece(2, 106.626f, 48.262f, -1.03f, -57.84f, -0.537f, -0.38f, 1f, 1f, 1f, 1f),
            new VaultPiece(2, 99.938f, 49.292f, -1.07f, -142.67f, -0.463f, -0.327f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 102.762f, 48.222f, -1.11f, 48.14f, -0.638f, 0.698f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 104.383f, 47.802f, -1.13f, 80.23f, -0.571f, 0.623f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 105.038f, 48.833f, -1.19f, 127.83f, -0.593f, -0.69f, 1f, 1f, 1f, 1f),
            new VaultPiece(1, 102.65f, 49.082f, -1.21f, 69.36f, -0.602f, -0.679f, 1f, 1f, 1f, 1f),
        };

        // Вызывать до ClearDoors. Образец для каждой картинки: любой спрайт комнаты с этим именем, от него материал и слой.
        void BuildVault(Scene room)
        {
            var samples = new Dictionary<string, SpriteRenderer>();
            Transform door = null;
            foreach (var root in room.GetRootGameObjects())
            {
                foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(false))
                    if (r.sprite != null && !samples.ContainsKey(r.sprite.name)) samples[r.sprite.name] = r;
                if (door != null) continue;
                foreach (var m in root.GetComponentsInChildren<MeshRenderer>(false))
                    if (m.name == "DoorArt0") { door = m.transform; break; }
            }
            if (door == null) { Logger.LogWarning("Vault: no first door, not built"); return; }
            // комната стоит не в нуле: сдвиг считаем по первой двери
            float ox = door.position.x - 98.27f, oy = door.position.y - 38.2f;
            var parent = new GameObject("AtriumVault");
            SceneManager.MoveGameObjectToScene(parent, room);
            parent.transform.position = new Vector3(ox, oy, 0f);
            int built = 0;
            foreach (var p in VaultPieces)
            {
                SpriteRenderer from;
                if (!samples.TryGetValue(VaultPics[p.Pic], out from)) continue;
                var go = new GameObject("Vault " + built);
                go.layer = from.gameObject.layer;
                go.transform.SetParent(parent.transform, false);
                go.transform.localPosition = new Vector3(p.X, p.Y, p.Z);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, p.Turn);
                go.transform.localScale = new Vector3(p.SX, p.SY, 1f);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = from.sprite;
                r.sharedMaterial = from.sharedMaterial;
                r.color = p.Tint;
                r.sortingLayerID = from.sortingLayerID;
                r.sortingOrder = from.sortingOrder;
                built++;
            }
            Logger.LogInfo("Vault: built " + built + " of " + VaultPieces.Length);
        }
    }
}
