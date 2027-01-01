// ExitPath.cs: выход из Атриума без двери (левый край нижнего этажа). Раньше там была стена и невидимая метка Door_Exit в темноте.
// Теперь шёлковый пол тянется дальше влево, на краю красный свет, и Хорнет уходит из мода, когда заходит в него («вверх» не нужен).
// Твёрдые края прохода: RoomGround.cs (контур 64..96), чёрная заливка вокруг него: GroundPassage в DoorBackdrop.cs.
// Новых картинок нет: пол и потолок — копии шёлка, который уже лежит справа, свет — пятна, которыми комната светит за дверями.
// Что менять: где срабатывает уход — ExitEdge; свет — таблица ExitLights. Числа в координатах комнаты.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const float ExitEdge = 74f;             // левее этого места Хорнет уходит
        const float ExitWall = 66f;             // дальше твёрдая стена (RoomGround.cs)
        const float ExitStep = 12.7f;           // длина куска пола, который повторяется

        bool exitWalk;                          // проход построен: уходить, просто зайдя в свет

        struct ExitLight
        {
            internal string Pic; internal float X, Y, Z, W, H; internal Color Tint;
            internal ExitLight(string pic, float x, float y, float z, float w, float h, float r, float g, float b, float a)
            { Pic = pic; X = x; Y = y; Z = z; W = w; H = h; Tint = new Color(r, g, b, a); }
        }

        // Z: глубина, сразу за чёрными нитями комнаты (0,55–0,58); W и H: растяжение; дальше цвет и яркость
        static readonly ExitLight[] ExitLights =
        {
            new ExitLight("light_effect_v02", 77f, 15.3f,  0.6f,   8.4f, 3.2f, 0.8f,  0.02f, 0.05f, 0.7f),   // тёмно-красное, видно ещё от входа
            new ExitLight("light_effect_v02", 70f, 15.3f,  0.598f, 5.2f, 3.2f, 0.95f, 0.03f, 0.05f, 0.9f),
            new ExitLight("white_fader",      67f, 15.2f,  0.596f, 3.6f, 2.4f, 1f,    0.16f, 0.14f, 0.8f),
            new ExitLight("white_fader",      63f, 15f,    0.594f, 3f,   2f,   1f,    0.5f,  0.44f, 0.85f),  // самый край, светлее всего
            new ExitLight("light_effect_v02", 72f, 12.95f, -0.5f,  3.6f, 0.3f, 1f,    0.25f, 0.22f, 0.8f),   // отсвет на полу
        };

        // Вызывать последним из правок Атриума: копии шёлка не должны попасть под ClearDoors
        void BuildExitPath(Scene room)
        {
            exitWalk = false;
            var like = new Dictionary<string, SpriteRenderer>();
            var floor = new List<SpriteRenderer>();
            var roof = new List<SpriteRenderer>();
            var wall = new List<SpriteRenderer>();
            foreach (var root in room.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(false))
                {
                    if (r.sprite == null || !r.enabled) continue;
                    if (!like.ContainsKey(r.sprite.name)) like[r.sprite.name] = r;
                    var p = r.transform.position - Offset;
                    // шёлк старой стены, клубок над ней и шёлк невидимой раньше стены у самого края (x 63)
                    if (root.name == "RedDecorWalls" ? p.x < 86.5f && p.y < 27f : Mathf.Abs(p.x - 85.3f) < 0.2f && Mathf.Abs(p.y - 20.5f) < 0.2f) wall.Add(r);
                    else if (root.name != "RedDecor") continue;
                    else if (p.x >= 84f && p.x < 84f + ExitStep && p.y > 11.5f && p.y < 13.6f) floor.Add(r);
                    else if (p.x >= 85.5f && p.x < 96f && p.y > 17.4f && p.y < 19.7f && p.z < 0.5f) roof.Add(r);
                }
            SpriteRenderer soft, wide;
            if (floor.Count == 0 || !like.TryGetValue("white_fader", out soft) || !like.TryGetValue("light_effect_v02", out wide))
            {
                Logger.LogWarning("Exit: no silk or no light in the room (floor " + floor.Count + "), the exit works with Up as before");
                return;
            }
            Door door = null;
            foreach (var d in doors) if (d.Name == "Door_Exit") door = d;
            if (door == null) { Logger.LogWarning("Exit: no Door_Exit in the room"); return; }

            var parent = new GameObject("ExitPath");
            SceneManager.MoveGameObjectToScene(parent, room);
            parent.transform.position = Offset;
            foreach (var r in wall) r.enabled = false;
            foreach (var r in floor) { SilkCopy(parent, r, ExitStep, false, 0f); SilkCopy(parent, r, 2f * ExitStep, false, 0f); }
            // потолок: через один отражён, чтобы повтор не бросался в глаза
            foreach (var r in roof) { SilkCopy(parent, r, 7.5f, true, 0.1f); SilkCopy(parent, r, 15f, false, -0.25f); SilkCopy(parent, r, 23.5f, true, 0.15f); }
            foreach (var s in ExitLights)
            {
                var r = SilkNew(parent, s.Pic == "white_fader" ? soft : wide, new Vector3(s.X, s.Y, s.Z), 0f, new Vector3(s.W, s.H, 1f));
                r.sharedMaterial = soft.sharedMaterial;   // у части пятен комнаты другой материал, складывающий свет
                r.flipX = r.flipY = false;
                r.color = s.Tint;
            }
            door.Center = new Vector2(Offset.x + (ExitWall + ExitEdge) * 0.5f, door.Center.y);
            door.Half = new Vector2((ExitEdge - ExitWall) * 0.5f, door.Half.y);
            exitWalk = true;
            Logger.LogInfo("Exit: the way out is open, floor " + floor.Count + ", ceiling " + roof.Count + ", wall silk hidden " + wall.Count);
        }

        // Копия куска шёлка левее на shift; mirror: отражённая слева направо
        void SilkCopy(GameObject parent, SpriteRenderer from, float shift, bool mirror, float up)
        {
            var t = from.transform;
            var p = t.position - Offset;
            var s = t.lossyScale;
            float turn = t.eulerAngles.z;
            p.x = (mirror ? 181f - p.x : p.x) - shift;   // 181 = 2 × 90,5: середина образца
            p.y += up;
            if (mirror) { s.x = -s.x; turn = -turn; }
            SilkNew(parent, from, p, turn, s);
        }

        static SpriteRenderer SilkNew(GameObject parent, SpriteRenderer from, Vector3 at, float turn, Vector3 size)
        {
            var go = new GameObject("Exit " + from.sprite.name);
            go.layer = from.gameObject.layer;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, turn);
            go.transform.localScale = size;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = from.sprite;
            r.sharedMaterial = from.sharedMaterial;
            r.color = from.color;
            r.flipX = from.flipX;
            r.flipY = from.flipY;
            r.sortingLayerID = from.sortingLayerID;
            r.sortingOrder = from.sortingOrder;
            return r;
        }
    }
}
