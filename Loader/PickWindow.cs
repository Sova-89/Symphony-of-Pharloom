// Symphony of Pharloom: вид окошек у двери пантеона и у статуи.
//
// Тёмно-красная панель, сверху и снизу узоры, у выбранной строки стрелки меню игры. У двери пантеона строками идут
// привязки с медальонами (выбор включает и выключает) и «начать», у статуи три сложности с кружками «пройдено». Код свой.
// Узоры, медальоны, кружки и свечение вшиты в DLL (файл symphony_windows, формат как у symphony_icons). Стрелка берётся
// из памяти игры на ходу. Чего не нашлось, то не рисуется.
// Свои медальоны: положить в папку icons рядом с DLL door_needle_on.png, door_needle_off.png и так же silk, tools, masks.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        int pickRow;                       // выбранная строка
        bool pickArtTried, winArtTried;
        Texture2D artPointer;
        GUIStyle gHead, gSub, gRow, gRowSmall, gName, gHint;
        int gStyleVer = -1;

        // у двери: четыре привязки и «начать»; у статуи: три сложности
        int PickRows() { return pickSeq > 0 ? BindCount + 1 : DiffCount; }

        // ---------- ввод ----------
        static bool PickPressed(Func<HeroActions, bool> game, KeyCode a, KeyCode b)
        {
            if (Input.GetKeyDown(a) || (b != KeyCode.None && Input.GetKeyDown(b))) return true;
            try { var ih = InputHandler.Instance; return ih != null && ih.inputActions != null && game(ih.inputActions); }
            catch (Exception) { return false; }
        }

        // Кнопки из настроек игры; null, если игра их ещё не создала
        static HeroActions PickKeys()
        {
            try { var ih = InputHandler.Instance; return ih != null ? ih.inputActions : null; }
            catch (Exception) { return null; }
        }

        // «Вверх» и «вниз» берём из настроек игры. Клавиши W, S и стрелки напрямую — только когда настроек нет: у игрока
        // на W или стрелке может стоять прыжок, и подтверждение сдвигало бы строку перед самым запуском.
        internal static bool PickSide(bool haveGame, bool game, bool key) { return haveGame ? game : key; }

        // Новая строка. В кадре, где выбор подтверждён или закрыт, строка не меняется.
        internal static int PickMove(int row, int rows, bool up, bool down, bool done)
        {
            if (done || up == down) return row;
            return up ? (row + rows - 1) % rows : (row + 1) % rows;
        }

        // Возвращает true, пока окошко открыто: остальной ввод мода в этот кадр не читается
        bool PickUpdate()
        {
            if (pickFight == null) return false;
            EscapeGuard.Touch();   // пока окошко открыто, Escape не открывает паузу игры (EscapeGuard.cs)
            var gm = GameManager.SilentInstance;
            if (!inRoom || gm == null || HeroController.SilentInstance == null || gm.GameState != GlobalEnums.GameState.PLAYING)
            {
                ClosePick("the game moved on");
                return true;
            }
            int rows = PickRows();
            bool cancel = PickPressed(x => x.Attack.WasPressed, KeyCode.Escape, KeyCode.Backspace);
            bool ok = PickPressed(x => x.Jump.WasPressed, KeyCode.Return, KeyCode.KeypadEnter);
            var keys = PickKeys();
            bool up = PickSide(keys != null, keys != null && keys.Up.WasPressed, Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W));
            bool down = PickSide(keys != null, keys != null && keys.Down.WasPressed, Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S));
            pickRow = PickMove(pickRow, rows, up, down, ok || cancel);
            if (cancel)
            {
                ClosePick("cancelled");
                return true;
            }
            if (!ok) return true;
            if (pickSeq > 0)
            {
                if (pickRow < BindCount)
                {
                    SetBind(pickRow, !BindOn(pickRow));
                    AfterBinds(BindKeys[pickRow] + (BindOn(pickRow) ? " on" : " off") + " at the door");
                    return true;
                }
                int number = pickSeq;
                ClosePick("start");
                StartSequence(number);
                return true;
            }
            int d = pickRow;
            Fight f = ForDifficulty(pickFight, d);   // у Матери Мхов на Radiant две матери (StatueVariants.cs)
            ClosePick("start");
            cfgDifficulty.Value = DiffKeys[d];
            fightDifficulty = d;
            hitLogs = 0;
            Logger.LogInfo("Difficulty: " + f.Name + " on " + DiffKeys[d] + (d == Ascended ? " (damage to the hero x2)" : d == Radiant ? " (any hit is lethal)" : ""));
            zeroSilkNext = true;   // бой из Зала начинается с пустой катушкой (Plugin.cs, StartFight)
            StartCoroutine(Run(StartFight(f)));
            return true;
        }

        // Ввод героя возвращаем кадром позже: иначе нажатие, закрывшее окошко, доходит до Хорнет прыжком или ударом
        IEnumerator ReleaseHero(HeroController hero)
        {
            yield return null;
            yield return null;
            if (hero != null && pickFight == null)
            {
                try { hero.RemoveInputBlocker(pickBlock); } catch (Exception) { }
            }
        }

        // ---------- картинки игры ----------
        const string WindowArt = "symphony_windows";
        static readonly string[] BindArt = { "needle", "silk", "tools", "masks" };   // в порядке BindKeys
        readonly Dictionary<string, Texture2D> winArt = new Dictionary<string, Texture2D>();

        // Все картинки файла symphony_windows изнутри DLL: ключ -> PNG
        internal static Dictionary<string, byte[]> ReadWindowArt()
        {
            var got = new Dictionary<string, byte[]>();
            using (Stream s = typeof(Plugin).Assembly.GetManifestResourceStream(WindowArt))
            {
                if (s == null) return got;
                var map = Loadout.Pack.ReadIndex(s);
                if (map == null) return got;
                foreach (string key in map.Keys)
                {
                    byte[] png = Loadout.Pack.ReadPng(s, map, key);
                    if (png != null) got[key] = png;
                }
            }
            return got;
        }

        Texture2D Win(string key)
        {
            Texture2D t;
            return winArt.TryGetValue(key, out t) ? t : null;
        }

        void PickArt()
        {
            LoadWinArt();
            if (pickArtTried) return;
            pickArtTried = true;
            try
            {
                foreach (var s in Resources.FindObjectsOfTypeAll<Sprite>())
                    if (s != null && s.name == "main_menu_pointer") { artPointer = BakeWhite(s); break; }
            }
            catch (Exception e) { Logger.LogWarning("Pick window: the pointer of the game was not taken: " + e.Message); }
            if (artPointer == null) Logger.LogInfo("Pick window: the pointer of the game was not found");
        }

        // Картинки изнутри DLL. Отдельно от указателя: кружки вериг нужны и до первого окна двери (Binds.cs)
        void LoadWinArt()
        {
            if (!winArtTried)
            {
                winArtTried = true;
                int own = 0;
                try
                {
                    var pngs = ReadWindowArt();
                    string dir = Path.Combine(Path.GetDirectoryName(Info.Location), "icons");
                    foreach (string bind in BindArt)
                        foreach (string state in new[] { "_on", "_off" })
                        {
                            string file = Path.Combine(dir, "door_" + bind + state + ".png");
                            if (File.Exists(file)) { pngs[bind + state] = File.ReadAllBytes(file); own++; }
                        }
                    foreach (var p in pngs)
                    {
                        var tex = Loadout.Pack.FromPng(p.Value);
                        if (tex == null) continue;
                        tex.hideFlags = HideFlags.HideAndDontSave;
                        winArt[p.Key] = tex;
                    }
                }
                catch (Exception e) { Logger.LogWarning("Pick window: the pictures of the window were not loaded: " + e.Message); }
                Logger.LogInfo("Pick window: pictures loaded " + winArt.Count + ", medallions from the icons folder " + own);
                try { var gs = GameManager.SilentInstance.gameSettings; Logger.LogInfo("Pick window: keys of the player: up " + gs.upKey + ", down " + gs.downKey + ", jump " + gs.jumpKey + ", attack " + gs.attackKey); }
                catch (Exception e) { Logger.LogInfo("Pick window: keys of the player are unknown: " + e.Message); }
            }
        }

        // Белый спрайт из атласа игры в отдельную картинку. По треугольникам самого спрайта: в атласе он может
        // лежать повёрнутым и вплотную к соседям, прямоугольником вырезать нельзя.
        static Texture2D BakeWhite(Sprite s)
        {
            Texture2D atlas = s.texture;
            Vector2[] v = s.vertices, uv = s.uv;
            ushort[] tri = s.triangles;
            int w = Mathf.CeilToInt(s.rect.width), h = Mathf.CeilToInt(s.rect.height);
            if (atlas == null || w <= 0 || h <= 0 || uv.Length != v.Length) return null;

            var src = new Vector2[uv.Length];
            float x0 = atlas.width, y0 = atlas.height, x1 = 0f, y1 = 0f;
            for (int i = 0; i < uv.Length; i++)
            {
                src[i] = new Vector2(uv[i].x * atlas.width, uv[i].y * atlas.height);
                x0 = Mathf.Min(x0, src[i].x); y0 = Mathf.Min(y0, src[i].y);
                x1 = Mathf.Max(x1, src[i].x); y1 = Mathf.Max(y1, src[i].y);
            }
            int ax = Mathf.Max(0, Mathf.FloorToInt(x0)), ay = Mathf.Max(0, Mathf.FloorToInt(y0));
            int aw = Mathf.Min(atlas.width, Mathf.CeilToInt(x1)) - ax, ah = Mathf.Min(atlas.height, Mathf.CeilToInt(y1)) - ay;
            if (aw <= 0 || ah <= 0) return null;

            // атлас игры не читается напрямую: переносим через временный холст и читаем только нужный кусок
            var rt = RenderTexture.GetTemporary(atlas.width, atlas.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            var part = new Texture2D(aw, ah, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(atlas, rt);
                RenderTexture.active = rt;
                part.ReadPixels(new Rect(ax, ay, aw, ah), 0, 0);
                part.Apply();
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
            }
            Color32[] from = part.GetPixels32();
            UnityEngine.Object.Destroy(part);

            var to = new Color32[w * h];
            for (int i = 0; i < to.Length; i++) to[i] = new Color32(255, 255, 255, 0);
            var dst = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++) dst[i] = v[i] * s.pixelsPerUnit + s.pivot;
            for (int t = 0; t + 2 < tri.Length; t += 3)
            {
                Vector2 a = dst[tri[t]], b = dst[tri[t + 1]], c = dst[tri[t + 2]];
                float den = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
                if (Mathf.Abs(den) < 1e-5f) continue;
                int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
                int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
                int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
                int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        float px = x + 0.5f - c.x, py = y + 0.5f - c.y;
                        float l0 = ((b.y - c.y) * px + (c.x - b.x) * py) / den;
                        float l1 = ((c.y - a.y) * px + (a.x - c.x) * py) / den;
                        float l2 = 1f - l0 - l1;
                        if (l0 < -0.001f || l1 < -0.001f || l2 < -0.001f) continue;
                        Vector2 p = src[tri[t]] * l0 + src[tri[t + 1]] * l1 + src[tri[t + 2]] * l2;
                        int sx = Mathf.Clamp((int)p.x - ax, 0, aw - 1), sy = Mathf.Clamp((int)p.y - ay, 0, ah - 1);
                        to[y * w + x].a = from[sy * aw + sx].a;
                    }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.SetPixels32(to);
            tex.Apply();
            return tex;
        }

        // ---------- рисование ----------
        void GodStyles()
        {
            Loadout.Theme.Ensure();
            if (gStyleVer == Loadout.Theme.Version && gHead != null) return;
            gStyleVer = Loadout.Theme.Version;
            gHead = new GUIStyle(Loadout.Theme.PaneTitle) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontSize = Loadout.Theme.Px(54f) };
            gSub = new GUIStyle(gHead) { fontSize = Loadout.Theme.Px(42f) };
            gRow = new GUIStyle(Loadout.Theme.PaneText) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontSize = Loadout.Theme.Px(42f) };
            gRowSmall = new GUIStyle(gRow) { fontSize = Loadout.Theme.Px(38f) };
            gName = new GUIStyle(gHead) { fontSize = Loadout.Theme.Px(44f), wordWrap = true };
            gHint = new GUIStyle(Loadout.Theme.PaneText) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontSize = Loadout.Theme.Px(22f) };
        }

        // Картинка с центром в точке, ширина в точках экрана
        static void Art(Texture2D tex, float cx, float cy, float width)
        {
            if (tex == null) return;
            float h = width * tex.height / tex.width;
            GUI.DrawTexture(new Rect(cx - width / 2f, cy - h / 2f, width, h), tex);
        }

        // Надпись строки с центром в точке. У выбранной стрелка справа, у двери ещё и слева.
        void PickLine(Rect win, float cx, float cy, string text, bool on, bool both)
        {
            GUI.color = Color.white;
            float h = Loadout.Theme.Px(64f);
            GUI.Label(new Rect(win.x, cy - h / 2f, (cx - win.x) * 2f, h), text, both ? gRow : gRowSmall);
            if (!on || artPointer == null) return;
            float s = Loadout.Theme.Px(both ? 42f : 38f), sh = s * artPointer.height / artPointer.width, edge = Loadout.Theme.Px(both ? 45f : 35f);
            GUI.DrawTexture(new Rect(win.xMax - edge - s / 2f, cy - sh / 2f, s, sh), artPointer);
            // стрелка в игре смотрит влево: слева рисуем отражённой
            if (both) GUI.DrawTextureWithTexCoords(new Rect(win.x + edge - s / 2f, cy - sh / 2f, s, sh), artPointer, new Rect(1f, 0f, -1f, 1f));
        }

        // Медальон привязки, тот же багровый, что на двери: включённый яркий со свечением, выключенный тёмный
        void PickMedal(float cx, float cy, int i)
        {
            bool on = BindOn(i);
            GUI.color = Color.white;
            if (on) Art(Win("glow_red"), cx, cy, Loadout.Theme.Px(150f));
            var tex = Win(BindArt[i] + (on ? "_on" : "_off"));
            float size = Loadout.Theme.Px(on ? 88f : 78f);
            if (tex != null) Art(tex, cx, cy, size);
            else GUI.DrawTexture(new Rect(cx - size / 4f, cy - size / 4f, size / 2f, size / 2f), Loadout.Theme.OrnamentDiamond, ScaleMode.ScaleToFit, true);
        }

        // Окошко статуи стоит справа от фигуры босса; не помещается у края экрана: слева от неё. x — левый край фигуры
        // на экране, x1 — правый.
        internal static float PanelX(float x0, float x1, float w, float screen, float gap)
        {
            if (x1 + gap + w <= screen - gap) return Mathf.Max(gap, x1 + gap);
            if (x0 - gap - w >= gap) return Mathf.Min(screen - gap, x0) - gap - w;
            return screen - gap - w;   // фигура почти во весь экран: прижимаем к правому краю
        }

        float StatuePanelX(float w)
        {
            float gap = Loadout.Theme.Px(24f), middle = (Screen.width - w) / 2f;
            var cam = Camera.main;
            SpriteRenderer sr;
            if (cam == null || pickFight.Statue == null || !portraits.TryGetValue(pickFight.Statue, out sr) || sr == null || sr.sprite == null) return middle;
            var b = sr.bounds;
            Vector3 a = cam.WorldToScreenPoint(new Vector3(b.min.x, b.center.y, b.center.z)), c = cam.WorldToScreenPoint(new Vector3(b.max.x, b.center.y, b.center.z));
            if (a.z <= 0f || c.z <= 0f) return middle;
            return PanelX(Mathf.Min(a.x, c.x), Mathf.Max(a.x, c.x), w, Screen.width, gap);
        }

        void Panel(Rect win)
        {
            GUI.color = new Color(0.031f, 0.004f, 0.02f, 0.86f);
            GUI.DrawTexture(win, Win("panel") ?? Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void DrawPick()
        {
            if (pickFight == null) return;
            GodStyles();
            PickArt();
            Color old = GUI.color;
            if (pickSeq > 0) DrawDoor(); else DrawStatue();
            GUI.color = old;
        }

        void DrawDoor()
        {
            float w = Loadout.Theme.Px(620f), h = Loadout.Theme.Px(770f);
            var win = new Rect(Mathf.Round((Screen.width - w) / 2f), Mathf.Round((Screen.height - h) / 2f), w, h);
            Panel(win);
            float cx = win.center.x;
            Art(Win("top"), cx, win.y - Loadout.Theme.Px(10f), Loadout.Theme.Px(620f));
            Art(Win("bottom"), cx, win.yMax + Loadout.Theme.Px(10f), Loadout.Theme.Px(560f));

            float th = Loadout.Theme.Px(70f);
            GUI.Label(new Rect(win.x, win.y + Loadout.Theme.Px(112f) - th / 2f, w, th), PantheonTitle(pickSeq), gHead);
            if ((BeatenMask(beaten, SlotNow(), "Pantheon " + pickSeq) & 1) != 0)
            {
                GUI.color = new Color(0.98f, 0.84f, 0.55f);
                GUI.Label(new Rect(win.x, win.y + Loadout.Theme.Px(138f), w, Loadout.Theme.Px(28f)), Loadout.L.T("пройдена", "completed"), gHint);
                GUI.color = Color.white;
            }
            GUI.Label(new Rect(win.x, win.y + Loadout.Theme.Px(192f) - th / 2f, w, th), Loadout.L.T("Привязки", "Bindings"), gSub);
            for (int i = 0; i < BindCount; i++)
            {
                float y = win.y + Loadout.Theme.Px(290f + 94f * i);
                PickMedal(win.x + Loadout.Theme.Px(145f), y, i);
                PickLine(win, win.x + Loadout.Theme.Px(355f), y, Loadout.L.T(BindNames[i], BindKeys[i]), pickRow == i, true);
            }
            PickLine(win, cx, win.y + Loadout.Theme.Px(680f), Loadout.L.T("НАЧАТЬ", "BEGIN"), pickRow == BindCount, true);
        }

        void DrawStatue()
        {
            float w = Loadout.Theme.Px(470f), pad = Loadout.Theme.Px(25f);
            // длинное имя переносится на вторую строку, окошко на неё выше
            string name = TitleOf(pickFight);
            // слово шире окошка: буквы мельче, чтобы оно не рвалось посередине
            float widest = 0f;
            gName.fontSize = Loadout.Theme.Px(44f);
            foreach (string word in name.Split(' ')) widest = Mathf.Max(widest, gName.CalcSize(new GUIContent(word)).x);
            if (widest > w - pad * 2f) gName.fontSize = Mathf.FloorToInt(gName.fontSize * (w - pad * 2f) / widest);
            float nameH = gName.CalcHeight(new GUIContent(name), w - pad * 2f), more = Mathf.Max(0f, nameH - Loadout.Theme.Px(66f));
            float h = Loadout.Theme.Px(440f) + more;
            var win = new Rect(Mathf.Round(StatuePanelX(w)), Mathf.Round((Screen.height - h) / 2f), w, h);
            Panel(win);
            Art(Win("top"), win.center.x, win.y - Loadout.Theme.Px(8f), Loadout.Theme.Px(440f));
            Art(Win("bottom"), win.center.x, win.yMax + Loadout.Theme.Px(6f), Loadout.Theme.Px(400f));
            GUI.Label(new Rect(win.x + pad, win.y + Loadout.Theme.Px(88f) + more / 2f - nameH / 2f, w - pad * 2f, nameH), name, gName);

            int mask = StatueMask(pickFight);
            string radiantNote = RadiantNote(pickFight);
            for (int i = 0; i < DiffCount; i++)
            {
                float y = win.y + more + Loadout.Theme.Px(185f + 88f * i), dx = win.x + Loadout.Theme.Px(50f);
                bool done = (mask & (1 << i)) != 0;   // отметка «пройдено»
                GUI.color = Color.white;
                if (done) Art(Win("glow"), dx, y, Loadout.Theme.Px(66f));
                Art(Win(done ? "dot_on" : "dot_off"), dx, y, Loadout.Theme.Px(32f));
                PickLine(win, win.center.x, y, DiffName(i) + (i == Radiant && radiantNote != "" ? "  " + radiantNote : ""), pickRow == i, false);
            }
        }
    }
}
