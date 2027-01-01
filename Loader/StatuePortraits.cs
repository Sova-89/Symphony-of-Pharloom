// StatuePortraits.cs: фигуры боссов на статуях Зала. Картинка берётся из журнала охотника самой игры
// (EnemyJournalRecord.EnemySprite) во время игры; в файлы мода ничего не кладётся.
// Какой записи журнала отвечает бой, задано таблицей ниже (имена записей из dataassets/enemyjournal игры).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        // Фигуры стоят в своём размере из журнала охотника (масштаб 1), без подгонки под общий прямоугольник:
        // иначе мелкий босс выходил огромным, а крупный мелким. PortraitW/H — только предел, чтобы фигура не лезла
        // в стену и в пьедестал ряда выше.
        const float PortraitScale = 1f;
        const float PortraitW = 11f, PortraitH = 10.5f, PortraitZ = 0.3f, StatueHalf = 2.95f;   // 2.95: верх малой плиты пьедестала от середины статуи

        // Великанов чуть уменьшаем: всё, что по большей стороне рисунка выше GiantFrom, растёт дальше вдвое медленнее.
        // Порядок размеров при этом остаётся: кто крупнее в игре, тот крупнее и в Зале. Проверяется стендом.
        const float GiantFrom = 6.5f;
        internal static float GiantScale(float side) => side <= GiantFrom ? 1f : (GiantFrom + side) * 0.5f / side;

        static readonly Dictionary<string, string> JournalOf = new Dictionary<string, string>
        {
            { "Moss Mother", "Mossbone Mother" }, { "Moss Mother x2", "Mossbone Mother" }, { "Bell Beast", "Bone Beast" },
            { "Fourth Chorus", "Song Golem" }, { "Great Conchflies", "Coral Conch Driller Giant" }, { "Raging Conchfly", "Coral Conch Driller Giant" },
            { "Lace (Deep Docks)", "Lace" }, { "Lace (Cradle)", "Lace" }, { "The Last Judge", "Last Judge" }, { "Moorwing", "Vampire Gnat" },
            { "Phantom", "Phantom" }, { "Savage Beastfly (Chapel)", "Bone Flyer Giant" }, { "Savage Beastfly (Far Fields)", "Bone Flyer Giant" },
            { "Sister Splinter", "Splinter Queen" }, { "Skull Tyrant", "Skull King" }, { "Widow", "Spinner Boss" }, { "Broodmother", "Slab Fly Broodmother" },
            { "Cogwork Dancers", "Clockwork Dancer" }, { "Disgraced Chef Lugoli", "Roachkeeper Chef" }, { "Father of the Flame", "Wisp Pyre Effigy" },
            { "First Sinner", "First Weaver" }, { "Forebrothers Signis & Gron", "Dock Guard Thrower" }, { "Garmond & Zaza", "Garmond_Zaza" },
            { "Lost Garmond", "Garmond" }, { "Grand Mother Silk", "Silk Boss" }, { "Groal the Great", "Swamp Shaman" }, { "Second Sentinel", "Song Knight" },
            { "Shakra", "Shakra" }, { "The Unravelled", "Conductor Boss" }, { "Trobbio", "Trobbio" }, { "Tormented Trobbio", "Tormented Trobbio" },
            { "Voltvyrm", "Zap Core Enemy" }, { "Bell Eater", "Giant Centipede" }, { "Clover Dancers", "Clover Dancer" }, { "Crawfather", "Crawfather" },
            { "Crust King Khann", "Coral King" }, { "Gurr the Outcast", "Bone Hunter Trapper" }, { "Lost Lace", "Lost Lace" }, { "Nyleth", "Flower Queen" },
            { "Palestag", "Cloverstag White" }, { "Pinstress", "Pinstress Boss" }, { "Plasmified Zango", "Blue Assistant" }, { "Shrine Guardian Seth", "Seth" },
            { "Skarrsinger Karmelita", "Hunter Queen" }, { "Watcher at the Edge", "Coral Warrior Grey" }, { "Plasmalax", "Blueblood Whale" },
            { "Captain Blueblood", "Pirate Boss" }, { "Captain Blueblood (Bay)", "Pirate Boss" }, { "Plasmidia", "Blueblood Angel" },
            { "Dreadclaw", "Pirate Boss Kelp" }, { "Abersham the Insatiable", "Gull Boss" }, { "Summoned Saviour", "Abyss Mass" },
            { "Forum Battle", "Song Heavy Sentry" }, { "Coral Tower Battle", "Coral Brawler" },   // битвы без босса: самый заметный враг, остальные в GroupOf
        };

        // У картинок журнала пустые поля снизу, у каждой свои: статуи то тонули в плите, то висели. Низ фигуры берём по самой
        // картинке (Sprite.vertices); контур шире рисунка на FootGap, у этих записей больше (внизу дымка или тень).
        const float FootGap = 0.05f;
        const string FlowerBed = "*flowers";   // не из журнала: клумба из symphony_lever_art
        static readonly Dictionary<string, float> FootOf = new Dictionary<string, float>
        {
            { "Clover Dancer", 1.1f }, { "Conductor Boss", 0.17f }, { "Giant Centipede", 0.16f }, { "Mossbone Mother", 0.17f },
            { "Last Judge", 0.11f }, { "Song Golem", 0.12f }, { "Tormented Trobbio", 0.12f },
            { FlowerBed, 0f },
        };

        // Кто ещё стоит на статуе. X: середина рисунка от середины статуи, Y: низ от малой плиты (−1.33: на большой плите), K: масштаб, Front: перед боссом
        class Extra { public string Rec; public float X, Y, K; public bool Flip, Front; }
        class Group { public bool Mid, Flip; public float X, Y, K = 1f; public Extra[] Extras; }   // X, Y, K самого босса; X = 0: стоит как один, Mid: ставить по середине рисунка, а не листа, Flip: зеркально
        static readonly Dictionary<string, Group> GroupOf = new Dictionary<string, Group>
        {
            // больших ракушечных мух две, разъярённая одна
            { "Great Conchflies", new Group { X = 1.75f, Y = 1.5f, K = 0.7f, Extras = new[] {
                new Extra { Rec = "Coral Conch Driller Giant", X = -1.45f, K = 0.7f, Flip = true } } } },
            // составы и расстановка (Зверомуха, Форум, башня); порядок: от дальних к ближним
            // кого зовёт Зверомуха: дети «Summon Enemies» в комнатах Ant_19 и Bone_East_08_boss_beastfly
            { "Savage Beastfly (Chapel)", new Group { Mid = true, Flip = true, K = 0.85f, Extras = new[] {
                new Extra { Rec = "Bone Circler Vicious", X = -0.78f, Y = 4.25f, K = 0.9f },
                new Extra { Rec = "Bone Flyer", X = 1.97f, Y = 3.8f, K = 0.95f, Flip = true } } } },
            { "Savage Beastfly (Far Fields)", new Group { Mid = true, K = 0.85f, Extras = new[] {
                new Extra { Rec = "Bone Spitter", X = -2.2f, Y = 3.7f, K = 0.95f },
                new Extra { Rec = "Bone Spitter", X = 2.05f, Y = 4.15f, K = 1f } } } },
            // битвы волнами: враги из волн (Hang_04_boss «Battle Scene», Memory_Coral_Tower «Battle Scene Chamber 1–3»)
            { "Forum Battle", new Group { Mid = true, K = 0.75f, Extras = new[] {
                new Extra { Rec = "Song Pilgrim Maestro", X = 0.83f, Y = 3.05f, K = 0.72f },
                new Extra { Rec = "Song Reed", X = -1.2f, Y = 3.8f, K = 0.72f },
                new Extra { Rec = "Song Administrator", X = -2.95f, Y = 3.27f, K = 0.72f } } } },
            { "Coral Tower Battle", new Group { Mid = true, Flip = true, K = 0.72f, Extras = new[] {
                new Extra { Rec = "Coral Bubble Brute", X = -2.95f, Y = 2.82f, K = 0.72f },
                new Extra { Rec = "Coral Flyer", X = -1.12f, Y = 5.26f, K = 0.72f, Flip = true },
                new Extra { Rec = "Coral Warrior", X = -0.18f, Y = 2.79f, K = 0.72f, Flip = true },
                new Extra { Rec = "Coral Flyer Throw", X = 1.83f, Y = 3.88f, K = 0.72f, Flip = true } } } },
            // капитан в последнем бою зовёт команду, в бухте дерётся один (волны мод пропускает); Лейс на цветочном поле Song_Tower_01
            { "Captain Blueblood", new Group { K = 0.9f, Extras = new[] {
                new Extra { Rec = "Pirate Hookfly", X = -3f, Y = 3.7f, K = 0.75f },
                new Extra { Rec = "Pirate Fly", X = 3.1f, Y = 3f, K = 0.75f },
                new Extra { Rec = "Pirate Hookshot", X = -2.3f, Y = -1.33f, K = 0.62f, Flip = true } } } },
            { "Lace (Cradle)", new Group { Extras = new[] {
                new Extra { Rec = FlowerBed, X = 0f, Y = -1.33f, K = 1f, Front = true } } } },
        };

        // Края рисунка без пустых полей, в мерках картинки: левый, нижний, правый, верхний. Без движка, проверяется стендом
        internal static Vector4 EdgesOf(Vector2[] v)
        {
            var e = new Vector4(v[0].x, v[0].y, v[0].x, v[0].y);
            foreach (var p in v)
            {
                if (p.x < e.x) e.x = p.x; if (p.y < e.y) e.y = p.y;
                if (p.x > e.z) e.z = p.x; if (p.y > e.w) e.w = p.y;
            }
            return e;
        }

        static float FootLine(string rec, Vector4 edges)
        {
            float gap;
            return edges.y + (rec != null && FootOf.TryGetValue(rec, out gap) ? gap : FootGap);
        }

        readonly Dictionary<string, SpriteRenderer> portraits = new Dictionary<string, SpriteRenderer>();
        readonly Dictionary<string, Vector2> portraitAt = new Dictionary<string, Vector2>();
        Dictionary<string, EnemyJournalRecord> journalRecords;
        // цветные плашки-заглушки статуй из сцены: прячутся, когда на статуе есть фигура
        readonly Dictionary<string, SpriteRenderer> statuePlates = new Dictionary<string, SpriteRenderer>();

        // После загрузки Зала: фигура на каждой статуе, у которой есть бой
        void BuildPortraits(Scene room)
        {
            portraits.Clear(); portraitAt.Clear(); poses.Clear();
            statuePlates.Clear();
            foreach (var root in room.GetRootGameObjects())
            {
                if (root == null || !root.name.StartsWith("Statue_")) continue;
                var plate = root.GetComponent<SpriteRenderer>();
                if (plate != null) statuePlates[root.name] = plate;
                if (plate != null && FindFight(root.name) == null) plate.enabled = false;   // статуя без боя: плашку-заглушку не показываем
            }
            try
            {
                journalRecords = new Dictionary<string, EnemyJournalRecord>();
                foreach (var r in Resources.FindObjectsOfTypeAll<EnemyJournalRecord>())
                    if (r != null && !journalRecords.ContainsKey(r.name)) journalRecords[r.name] = r;
                int made = 0; var none = new List<string>();
                foreach (var d in doors)
                {
                    if (!d.Name.StartsWith("Statue_")) continue;
                    var fight = FindFight(d.Name);
                    if (fight == null) continue;
                    var go = new GameObject("Portrait_" + d.Name);
                    SceneManager.MoveGameObjectToScene(go, room);
                    portraits[d.Name] = go.AddComponent<SpriteRenderer>();
                    portraitAt[d.Name] = new Vector2(d.Center.x, d.Center.y - StatueHalf);
                    if (SetPortrait(d.Name)) made++; else none.Add(fight.Name);
                }
                Logger.LogInfo("Statues: journal records in the game " + journalRecords.Count + ", figures put on statues " + made
                    + (none.Count > 0 ? "; no figure for: " + string.Join(", ", none.ToArray()) : ""));
            }
            catch (Exception e) { Logger.LogWarning("Statues: figures were not made: " + e); }
        }

        // Ставит на статую фигуру её нынешнего боя (вызывается и при смене варианта рычажком)
        bool SetPortrait(string statue)
        {
            SpriteRenderer sr; Vector2 at;
            if (!portraits.TryGetValue(statue, out sr) || sr == null || !portraitAt.TryGetValue(statue, out at)) return false;
            var fight = FindFight(statue);
            string rec = null; EnemyJournalRecord record = null; Sprite sp = null;
            if (fight != null && JournalOf.TryGetValue(fight.Name, out rec) && journalRecords != null) journalRecords.TryGetValue(rec, out record);
            if (record != null) { sp = record.EnemySprite; if (sp == null) sp = record.IconSprite; }
            sr.sprite = sp;
            SpriteRenderer plate;
            if (statuePlates.TryGetValue(statue, out plate) && plate != null) plate.enabled = sp == null;
            DropExtras(statue);
            poses.Remove(statue);
            if (sp == null) return false;
            sr.sortingOrder = 0;
            Vector2 full = sp.bounds.size;
            if (full.x < 0.01f || full.y < 0.01f || sp.vertices.Length == 0) return false;
            Group group;
            if (!GroupOf.TryGetValue(fight.Name, out group)) group = null;
            var edges = EdgesOf(sp.vertices);
            float fit = Mathf.Min(PortraitScale, Mathf.Min(PortraitW / full.x, PortraitH / full.y));
            fit *= GiantScale(Mathf.Max(edges.z - edges.x, edges.w - edges.y) * fit);
            Logger.LogInfo("Statues: figure of " + fight.Name + " " + full.x.ToString("0.0") + " x " + full.y.ToString("0.0") + (fit < PortraitScale ? ", shrunk to " + fit.ToString("0.00") : ""));
            // низ рисунка на малую плиту, середина по статуе; дальше фигуру двигает StatueMotion.cs
            var pose = new Pose { At = at, K = fit, MinY = FootLine(rec, edges), CenterX = sp.bounds.center.x, Phase = at.x + at.y };
            if (group != null)
            {
                pose.K *= group.K; pose.X = group.X; pose.Y = group.Y; pose.Side = group.Flip ? -1f : 1f;
                if (group.X != 0f || group.Mid) pose.CenterX = (edges.x + edges.z) * 0.5f;
                if (group.X != 0f) sr.sortingOrder = 1;   // спереди того, кто рядом
            }
            pose.Parts.Add(sr); pose.Floors.Add(at.y);
            poses[statue] = pose;
            Stand(sr.transform, pose, 0f);
            if (group != null) foreach (var e in group.Extras) AddExtra(sr, pose, e);
            return true;
        }

        // Ещё одна фигура на той же статуе: дочерний объект босса, поэтому «дышит» вместе с ним
        void AddExtra(SpriteRenderer boss, Pose pose, Extra e)
        {
            EnemyJournalRecord record;
            Sprite sp = e.Rec == FlowerBed ? LeverSprite("flowers") : journalRecords != null && journalRecords.TryGetValue(e.Rec, out record) && record != null ? record.EnemySprite : null;
            if (sp == null || sp.vertices.Length == 0) { Logger.LogWarning("Statues: no picture of " + e.Rec); return; }
            var edges = EdgesOf(sp.vertices);
            float side = e.Flip ? -e.K : e.K;
            var go = new GameObject("Extra_" + e.Rec);
            go.layer = boss.gameObject.layer;
            go.transform.SetParent(boss.transform, false);
            var world = new Vector3(pose.At.x + e.X - (edges.x + edges.z) * 0.5f * side, pose.At.y + e.Y - FootLine(e.Rec, edges) * e.K, PortraitZ + (e.Front ? -0.01f : 0.02f - 0.001f * pose.Parts.Count));
            go.transform.localScale = new Vector3(side * pose.Side / pose.K, e.K / pose.K, 1f);
            var local = (world - boss.transform.position) / pose.K;
            go.transform.localPosition = new Vector3(local.x * pose.Side, local.y, local.z);   // босс бывает зеркальный
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            pose.Parts.Add(sr); pose.Floors.Add(pose.At.y + Mathf.Min(0f, e.Y));
        }

        void DropExtras(string statue)
        {
            Pose old;
            if (!poses.TryGetValue(statue, out old)) return;
            for (int i = 1; i < old.Parts.Count; i++)
                if (old.Parts[i] != null) { old.Parts[i].enabled = false; Destroy(old.Parts[i].gameObject); }
        }
    }
}
