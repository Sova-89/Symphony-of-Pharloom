// StatueVariants.cs: несколько боёв на одной статуе Зала (как рычажок у статуй Годхома в Hollow Knight).
// Бои с одинаковым номером статуи в Bosses.cs — варианты одной статуи; первый в таблице идёт по умолчанию.
// Рядом со статуей стоит рычажок: рукоять ткачей на оси (картинки из symphony_lever_art, собирает Tools/pack_lever_art.py;
// нет картинок: копия светящейся сферы постамента, как раньше). Удар иглой по нему переключает вариант,
// рукоять перекидывается на другую сторону: по ней видно, какой бой выбран.
// Как при этом движется статуя: StatueMotion.cs.
// Выбор хранится в настройках ([Statues] Variant_Statue_N = название боя) и не сбрасывается между запусками.
using System.Collections;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        class Lever
        {
            public string Statue;
            public Transform T;
            public Vector3 BaseScale;
            public Vector2 Pos;   // мировые координаты
            public SpriteRenderer Handle, Glow;   // рукоять и её свечение при ударе; null, если рычажок сделан из сферы
        }

        readonly List<Lever> levers = new List<Lever>();
        static readonly Dictionary<string, ConfigEntry<string>> variantCfg = new Dictionary<string, ConfigEntry<string>>();
        float leverCooldown;

        const float LeverSide = 2.1f;     // на сколько рычажок сдвинут от середины статуи к центру Зала
        const float LeverLift = 2.35f;    // на сколько он ниже середины статуи (статуя 6 в высоту, стоим на её низе)
        const float LeverScale = 0.55f;   // размер рычажка-сферы
        const float LeverPpu = 120f;      // точек картинки рычажка на клетку
        const float LeverArtSide = 2.15f, LeverFoot = 4.28f;   // середина и низ картинки рычажка от середины статуи: стоит на большой плите
        const float LeverHinge = 40f;     // ось рукояти: точек над низом картинки
        const float LeverTilt = 24f;      // наклон рукояти, градусы: первый бой влево, второй вправо
        const int LeverOrder = 2;         // порядок рисования: поверх плиты постамента, как был у сферы

        // Бой, который зависит от сложности, а не от рычажка: на Radiant у статуи идёт другой бой.
        // Матерь Мхов: на Attuned и Ascended одна мать, на Radiant две.
        static readonly Dictionary<string, string> RadiantFight = new Dictionary<string, string>
        {
            { "Moss Mother", "Moss Mother x2" },
        };

        // Какой бой начнётся у статуи на выбранной сложности
        static Fight ForDifficulty(Fight f, int difficulty)
        {
            string other;
            if (f != null && difficulty == Radiant && RadiantFight.TryGetValue(f.Name, out other))
            {
                var g = FightByName(other);
                if (g != null) return g;
            }
            return f;
        }

        // Отметки «пройдено» для окошка статуи: у такой статуи отметка Radiant берётся у боя, который идёт на Radiant
        static int StatueMask(Fight f)
        {
            if (f == null) return 0;
            int mask = BeatenMask(beaten, SlotNow(), f.Name);
            string other;
            if (RadiantFight.TryGetValue(f.Name, out other))
                mask = (mask & ~(1 << Radiant)) | (BeatenMask(beaten, SlotNow(), other) & (1 << Radiant));
            return mask;
        }

        // Короткая приписка к строке Radiant в окошке («x2»), если на Radiant идёт другой бой
        static string RadiantNote(Fight f)
        {
            string other;
            if (f == null || !RadiantFight.TryGetValue(f.Name, out other)) return "";
            return other.StartsWith(f.Name) ? other.Substring(f.Name.Length).Trim() : other;
        }

        // Все бои на статуе, в порядке таблицы
        static List<Fight> VariantsOf(string statue)
        {
            var list = new List<Fight>();
            foreach (var f in Fights)
                if (f.Statue == statue && !RadiantFight.ContainsValue(f.Name)) list.Add(f);   // бой «только на Radiant» — не вариант рычажка
            return list;
        }

        ConfigEntry<string> VariantCfg(string statue)
        {
            ConfigEntry<string> e;
            if (!variantCfg.TryGetValue(statue, out e))
            {
                e = Config.Bind("Statues", "Variant_" + statue, "",
                    "Какой бой стоит на статуе с несколькими вариантами (название боя). Пусто = первый. Меняется ударом по рычажку у статуи.");
                variantCfg[statue] = e;
            }
            return e;
        }

        // Бой, который сейчас стоит на статуе
        static Fight FindFight(string statue)
        {
            var list = VariantsOf(statue);
            if (list.Count == 0) return null;
            if (list.Count == 1 || self == null) return list[0];
            string want = self.VariantCfg(statue).Value;
            foreach (var f in list)
                if (f.Name == want) return f;
            return list[0];
        }

        // После загрузки Зала: рычажок у каждой статуи с вариантами
        void BuildLevers(Scene room)
        {
            levers.Clear();
            var orbs = new Dictionary<string, Transform>();
            foreach (var r in room.GetRootGameObjects())
                foreach (var t in r.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Orb")) orbs[t.name] = t;
            foreach (var d in doors)
            {
                if (!d.Name.StartsWith("Statue_") || VariantsOf(d.Name).Count < 2) continue;
                int n;
                if (!int.TryParse(d.Name.Substring(7), out n)) continue;
                bool left = n <= 26;
                int row = left ? n : n - 26;
                var made = MakeLever(room, d.Name, d.Center, left);
                if (made != null) { levers.Add(made); continue; }
                Transform orb;
                if (!orbs.TryGetValue((left ? "OrbL" : "OrbR") + row, out orb))
                {
                    Logger.LogWarning("Statues: no orb for " + d.Name + ", the lever is not made");
                    continue;
                }
                var go = Instantiate(orb.gameObject, orb.parent);
                go.name = "Lever_" + d.Name;
                foreach (var c in go.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
                var pos = new Vector2(d.Center.x + (left ? LeverSide : -LeverSide), d.Center.y - LeverLift);
                go.transform.position = new Vector3(pos.x, pos.y, orb.position.z);
                // Шар без родителя копируется в текущую сцену, а текущей в этот момент ещё считается прежняя комната:
                // рычажок пропадал вместе с ней. Кладём его в сцену Зала.
                if (go.transform.parent == null) SceneManager.MoveGameObjectToScene(go, room);
                go.transform.localScale = orb.localScale * LeverScale;
                levers.Add(new Lever { Statue = d.Name, T = go.transform, BaseScale = go.transform.localScale, Pos = pos });
                Logger.LogInfo("Statues: lever at " + d.Name + " (" + VariantsOf(d.Name).Count + " variants, now " + FindFight(d.Name).Name + ")");
            }
        }

        readonly Dictionary<string, Sprite> leverSprites = new Dictionary<string, Sprite>();

        Sprite LeverSprite(string part)
        {
            Sprite sp;
            if (leverSprites.TryGetValue(part, out sp)) return sp;
            var tex = RoomPicture("lever_" + part);
            if (tex != null)
                sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, part == "dust" ? 0.5f : part == "base" || part == "flowers" ? 0f : LeverHinge / tex.height),
                    part == "dust" ? tex.width : part == "flowers" ? 64f : LeverPpu, 0, SpriteMeshType.FullRect);
            leverSprites[part] = sp;
            return sp;
        }

        // Рычажок из картинок: рукоять, её свечение (видно только при ударе) и основание поверх оси. null: картинок нет
        Lever MakeLever(Scene room, string statue, Vector2 center, bool left)
        {
            if (LeverSprite("handle") == null || LeverSprite("glow") == null || LeverSprite("base") == null) return null;
            var root = new GameObject("Lever_" + statue);
            SceneManager.MoveGameObjectToScene(root, room);
            root.transform.position = new Vector3(center.x + (left ? LeverArtSide : -LeverArtSide), center.y - LeverFoot, PortraitZ);
            var l = new Lever { Statue = statue, T = root.transform, BaseScale = Vector3.one,
                Pos = new Vector2(center.x + (left ? LeverSide : -LeverSide), center.y - LeverLift) };
            l.Handle = LeverPart(root.transform, "handle", LeverOrder);
            l.Glow = LeverPart(l.Handle.transform, "glow", LeverOrder + 1);
            l.Glow.color = new Color(1f, 1f, 1f, 0f);
            LeverPart(root.transform, "base", LeverOrder + 2);
            l.Handle.transform.localPosition = new Vector3(0f, LeverHinge / LeverPpu, 0f);
            l.Handle.transform.localRotation = Quaternion.Euler(0f, 0f, TiltOf(statue));
            Logger.LogInfo("Statues: lever at " + statue + " (" + VariantsOf(statue).Count + " variants, now " + FindFight(statue).Name + ")");
            return l;
        }

        SpriteRenderer LeverPart(Transform parent, string part, int order)
        {
            var go = new GameObject(part);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LeverSprite(part);
            sr.sortingOrder = order;
            return sr;
        }

        // Куда наклонена рукоять при нынешнем бое (плюс: влево)
        static float TiltOf(string statue)
        {
            return VariantsOf(statue).IndexOf(FindFight(statue)) % 2 == 0 ? LeverTilt : -LeverTilt;
        }

        // Каждый кадр в Зале: удар иглой рядом с рычажком переключает вариант
        void LeverUpdate(HeroController hero)
        {
            if (curScene != SceneHall) return;
            StatuesBreathe();
            if (levers.Count == 0) return;
            if (leverCooldown > 0f) { leverCooldown -= Time.deltaTime; return; }
            var cs = hero.cState;
            if (cs == null || !cs.attacking) return;
            var hp = (Vector2)hero.transform.position;
            foreach (var l in levers)
            {
                if (l.T == null) continue;
                float dx = l.Pos.x - hp.x, dy = l.Pos.y - hp.y;
                bool reach;
                if (cs.upAttacking) reach = Mathf.Abs(dx) < 1.3f && dy > -0.5f && dy < 3.2f;
                else if (cs.downAttacking) reach = Mathf.Abs(dx) < 1.3f && dy < 0.5f && dy > -3.2f;
                else reach = Mathf.Abs(dy) < 1.6f && (cs.facingRight ? dx > -0.4f && dx < 2.6f : dx < 0.4f && dx > -2.6f);
                if (!reach) continue;
                SwitchVariant(l);
                leverCooldown = SwapTime + 0.05f;   // пока статуя меняется, новый удар не считается
                return;
            }
        }

        void SwitchVariant(Lever l)
        {
            var list = VariantsOf(l.Statue);
            var cur = FindFight(l.Statue);
            int i = list.IndexOf(cur);
            var next = list[(i + 1) % list.Count];
            VariantCfg(l.Statue).Value = next.Name;
            Logger.LogInfo("Statues: " + l.Statue + " -> " + next.Name);
            StartCoroutine(SwapStatue(l.Statue));
            StartCoroutine(l.Handle != null ? LeverHit(l) : LeverPulse(l));
        }

        // Удар: рукоять перекидывается на другую сторону, пружинит у края и вспыхивает
        IEnumerator LeverHit(Lever l)
        {
            const float dur = 0.9f;
            float to = TiltOf(l.Statue), from = -to;   // бой уже сменён
            for (float t = 0f; t < dur && l.T != null; t += Time.deltaTime)
            {
                float a = to + (from - to) * Mathf.Exp(-9f * t) * Mathf.Cos(17f * t);
                l.Handle.transform.localRotation = Quaternion.Euler(0f, 0f, a);
                l.Glow.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / 0.06f) * (1f - Mathf.Clamp01((t - 0.12f) / 0.78f)));
                yield return null;
            }
            if (l.T == null) yield break;
            l.Handle.transform.localRotation = Quaternion.Euler(0f, 0f, to);
            l.Glow.color = new Color(1f, 1f, 1f, 0f);
        }

        IEnumerator LeverPulse(Lever l)
        {
            const float dur = 0.35f;
            for (float t = 0f; t < dur && l.T != null; t += Time.deltaTime)
            {
                float k = 1f + 0.6f * Mathf.Sin(Mathf.PI * t / dur);
                l.T.localScale = l.BaseScale * k;
                yield return null;
            }
            if (l.T != null) l.T.localScale = l.BaseScale;
        }
    }
}
