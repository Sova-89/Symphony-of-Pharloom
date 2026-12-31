// StatueMotion.cs: движение статуй Зала.
// 1. Статуи слегка «дышат»: растут и оседают на пару сотых, низ стоит на постаменте.
// 2. Удар по рычажку: статуя трясётся, уходит в постамент, и из него поднимается статуя другого боя.
// Пока статуя едет, вместо неё рисуется сетка с той же картинкой, обрезанная по верху постамента:
// так фигура именно уходит вниз, а не видна под плитой, и маски движка не нужны.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const float BreathSize = 0.012f, BreathTime = 3f;                         // насколько и как часто статуя «дышит»
        const float SinkShake = 0.3f, SinkDown = 0.35f, SinkUp = 0.5f;            // тряска, спуск и подъём, секунды
        const float SwapTime = SinkShake + SinkDown + SinkUp;
        const int DustCount = 14;

        // Как стоит фигура: точка на малой плите, сдвиг от неё, масштаб, Side −1: зеркально, низ и середина картинки при масштабе 1.
        // Parts: босс и все, кто с ним на статуе; Floors: по какой высоте каждого обрезать, когда он уходит вниз
        class Pose
        {
            public Vector2 At; public float Side = 1f, X, Y, K, MinY, CenterX, Phase;
            public readonly List<SpriteRenderer> Parts = new List<SpriteRenderer>();
            public readonly List<float> Floors = new List<float>();
            public void Show(bool on) { foreach (var p in Parts) if (p != null) p.enabled = on; }
        }
        readonly Dictionary<string, Pose> poses = new Dictionary<string, Pose>();

        static void Stand(Transform t, Pose p, float breath)
        {
            float kx = p.K * p.Side * (1f - breath), ky = p.K * (1f + breath);
            t.localScale = new Vector3(kx, ky, 1f);
            t.position = new Vector3(p.At.x + p.X - p.CenterX * kx, p.At.y + p.Y - p.MinY * ky, PortraitZ);
        }

        // Каждый кадр в Зале
        void StatuesBreathe()
        {
            foreach (var e in poses)
            {
                SpriteRenderer sr;
                if (!portraits.TryGetValue(e.Key, out sr) || sr == null || !sr.enabled) continue;
                Stand(sr.transform, e.Value, BreathSize * Mathf.Sin(Time.time * 2f * Mathf.PI / BreathTime + e.Value.Phase));
            }
        }

        // Меняет фигуру на статуе с движением. Не вышло собрать сетку: картинка меняется сразу, как раньше
        IEnumerator SwapStatue(string statue)
        {
            SpriteRenderer sr; Pose pose = null;
            List<Sinker> s = null;
            if (portraits.TryGetValue(statue, out sr) && sr != null && sr.sprite != null && poses.TryGetValue(statue, out pose)) s = MakeSinkers(pose);
            if (s == null) { SetPortrait(statue); yield break; }

            StartCoroutine(StatueDust(sr.gameObject.scene, pose.At));
            float height = TallOf(s);
            for (float t = 0f; t < SinkShake + SinkDown && s[0].Alive; t += Time.deltaTime)
            {
                float q = Mathf.Clamp01((t - SinkShake) / SinkDown);
                foreach (var one in s) one.Show(0.08f * Mathf.Sin(t * 90f), height * q * q, 0.85f - 0.5f * q);
                yield return null;
            }
            foreach (var one in s) one.Remove();
            if (sr == null) yield break;   // ушли из Зала

            sr.enabled = true;
            s = SetPortrait(statue) && poses.TryGetValue(statue, out pose) ? MakeSinkers(pose) : null;
            if (s == null) yield break;
            StartCoroutine(StatueDust(sr.gameObject.scene, pose.At));
            height = TallOf(s);
            for (float t = 0f; t < SinkUp && s[0].Alive; t += Time.deltaTime)
            {
                float q = 1f - t / SinkUp; q = q * q * q;   // быстро выходит, мягко встаёт
                foreach (var one in s) one.Show(0.05f * Mathf.Sin(t * 90f) * q, height * q, 1f - 0.6f * q);
                yield return null;
            }
            foreach (var one in s) one.Remove();
            pose.Show(true);
        }

        // Сетки вместо всех фигур статуи; сами фигуры прячутся
        List<Sinker> MakeSinkers(Pose pose)
        {
            var list = new List<Sinker>();
            try
            {
                Stand(pose.Parts[0].transform, pose, 0f);
                for (int i = 0; i < pose.Parts.Count; i++) list.Add(new Sinker(pose.Parts[i], pose.Floors[i]));
                pose.Show(false);
                return list;
            }
            catch (Exception e)
            {
                Logger.LogWarning("Statues: the figure changes without motion: " + e.Message);
                foreach (var one in list) one.Remove();
                return null;
            }
        }

        // На сколько опустить, чтобы скрылся самый высокий
        static float TallOf(List<Sinker> s)
        {
            float h = 0f;
            foreach (var one in s) h = Mathf.Max(h, one.Height);
            return h;
        }

        // Картинка статуи сеткой, которую можно опустить под верх постамента
        class Sinker
        {
            public readonly float Height;
            readonly GameObject go; readonly Mesh mesh; readonly Material mat;
            readonly Vector2[] points, uvs; readonly ushort[] tris;
            readonly Vector3 home; readonly float floor;
            readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> tri = new List<int>();

            // floorY: верх плиты в мире, ниже него фигуры не видно
            public Sinker(SpriteRenderer sr, float floorY)
            {
                var sp = sr.sprite;
                points = sp.vertices; uvs = sp.uv; tris = sp.triangles;
                home = sr.transform.position;
                var scale = sr.transform.lossyScale;
                floor = (floorY - home.y) / scale.y;     // верх плиты в мерках картинки
                Height = home.y + EdgesOf(points).w * scale.y - floorY;
                go = new GameObject("StatueSink");
                SceneManager.MoveGameObjectToScene(go, sr.gameObject.scene);
                go.layer = sr.gameObject.layer;
                go.transform.position = home;
                go.transform.localScale = scale;
                mesh = new Mesh { name = "StatueSink" };
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                mat = new Material(sr.sharedMaterial) { mainTexture = sp.texture };
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.sortingLayerID = sr.sortingLayerID; mr.sortingOrder = sr.sortingOrder;
                Show(0f, 0f, 1f);
            }

            public bool Alive { get { return go != null; } }

            // side и down в клетках мира, light: яркость
            public void Show(float side, float down, float light)
            {
                v.Clear(); uv.Clear(); tri.Clear();
                Cut(points, uvs, tris, down / go.transform.localScale.y, floor, v, uv, tri);
                var col = new List<Color>(v.Count);
                for (int i = 0; i < v.Count; i++) col.Add(new Color(light, light, light, 1f));
                mesh.Clear();
                mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(col); mesh.SetTriangles(tri, 0);
                mesh.RecalculateBounds();
                go.transform.position = home + new Vector3(side, 0f, 0f);
            }

            public void Remove()
            {
                if (go != null) UnityEngine.Object.Destroy(go);
                UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(mat);
            }
        }

        // Опускает треугольники на down и оставляет только то, что выше floor. Без движка, проверяется стендом
        internal static void Cut(Vector2[] p, Vector2[] uv, ushort[] tris, float down, float floor, List<Vector3> outV, List<Vector2> outUv, List<int> outT)
        {
            var cv = new Vector2[4]; var cu = new Vector2[4];
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                int n = 0;
                for (int j = 0; j < 3; j++)
                {
                    int ia = tris[i + j], ib = tris[i + (j + 1) % 3];
                    Vector2 a = p[ia], b = p[ib];
                    a.y -= down; b.y -= down;
                    bool ina = a.y >= floor, inb = b.y >= floor;
                    if (ina) { cv[n] = a; cu[n++] = uv[ia]; }
                    if (ina != inb)
                    {
                        float k = (floor - a.y) / (b.y - a.y);
                        cv[n] = new Vector2(a.x + (b.x - a.x) * k, floor);
                        cu[n++] = uv[ia] + (uv[ib] - uv[ia]) * k;
                    }
                }
                if (n < 3) continue;
                int s = outV.Count;
                for (int j = 0; j < n; j++) { outV.Add(new Vector3(cv[j].x, cv[j].y, 0f)); outUv.Add(cu[j]); }
                for (int j = 2; j < n; j++) { outT.Add(s); outT.Add(s + j - 1); outT.Add(s + j); }
            }
        }

        // Пыль у постамента: мягкие пятна расходятся в стороны и гаснут
        IEnumerator StatueDust(Scene room, Vector2 at)
        {
            var sp = LeverSprite("dust");
            if (sp == null) yield break;
            var root = new GameObject("StatueDust");
            SceneManager.MoveGameObjectToScene(root, room);
            var puffs = new SpriteRenderer[DustCount];
            var from = new Vector2[DustCount]; var size = new float[DustCount];
            for (int i = 0; i < DustCount; i++)
            {
                from[i] = new Vector2(UnityEngine.Random.Range(-2f, 2f), UnityEngine.Random.Range(0.1f, 0.7f));
                size[i] = UnityEngine.Random.Range(0.5f, 1.3f);
                var go = new GameObject("Puff");
                go.transform.SetParent(root.transform, false);
                puffs[i] = go.AddComponent<SpriteRenderer>();
                puffs[i].sprite = sp; puffs[i].sortingOrder = LeverOrder;
            }
            const float dur = 0.8f;
            for (float t = 0f; t < dur && root != null; t += Time.deltaTime)
            {
                float q = t / dur;
                for (int i = 0; i < DustCount; i++)
                {
                    puffs[i].transform.position = new Vector3(at.x + from[i].x * (1f + 0.5f * q), at.y + from[i].y * Mathf.Sqrt(q), PortraitZ);
                    puffs[i].transform.localScale = Vector3.one * size[i] * (0.6f + q);
                    puffs[i].color = new Color(0.75f, 0.63f, 0.65f, 0.45f * (1f - q));
                }
                yield return null;
            }
            if (root != null) Destroy(root);
        }
    }
}
