// ============================================================================
//  LoadoutIcons.cs: картинки для окна снаряжения. Перенесено из Encore 1.0.2 (Icons.cs), мод того же автора, лицензия MIT.
//  Все картинки берутся у самой игры во время работы: значки навыков, иглы, масок и катушки из её инвентаря, гербы и
//  инструменты из ToolCrest.CrestSprite и ToolItem.GetInventorySprite, рамка из её коллекции спрайтов. В файлах мода
//  картинок игры нет.
//  Спрайт нельзя рисовать в IMGUI напрямую (он лежит в атласе), поэтому он один раз копируется в свою маленькую текстуру.
//  Копирование делается в Update, а не в OnGUI (там нельзя менять активную RenderTexture). Значок не нашёлся: окно рисует
//  вместо него короткое название, ничего не ломается; повторная попытка раз в несколько секунд.
//  Чем отличается от Encore: там часть значков (сумка, набор, плащи, «без герба», «проклятая», четыре привязки) давал набор
//  ресурсов другого мода. Здесь его нет: эти значки ищутся среди спрайтов, которые игра уже загрузила, и в инвентаре;
//  привязкам идут файлы из папки icons рядом с DLL, если они есть. Что нашлось и что нет, пишется в лог один раз.
//  Что менять: имена — в Find, Gear и Inventory ниже.
// ============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace SymphonyLoader.Loadout
{
    internal static class Icons
    {
        static readonly Dictionary<string, Texture2D> baked = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, float> nextTry = new Dictionary<string, float>();
        static readonly Dictionary<string, int> misses = new Dictionary<string, int>();   // сколько раз значок не нашёлся
        static readonly List<string> wanted = new List<string>();
        static readonly HashSet<string> reported = new HashSet<string>();
        static readonly HashSet<string> gaveUp = new HashSet<string>();                   // значки, которые больше не ищем
        // Списки объектов игры для поиска. Собрать такой список дорого (игра отдаёт все свои объекты разом, их десятки тысяч),
        // а имя каждого объекта Unity каждый раз выдаёт новой строкой. Поэтому список и имена собираются один раз на заход
        // (пока есть что искать, но не дольше ScanKeepSec) и отпускаются, как только искать нечего или окно закрыто.
        // До 0.0.14 списки собирались заново каждый кадр захода, а имена читались заново для каждого значка.
        static Transform[] scan;
        static string[] scanNames;
        static Sprite[] spriteScan;
        static string[] spriteNames;
        static Object[] tkScan;
        static float scanAt = -1f;
        static int emptyDiag;

        const float RetrySec = 3f, ArtRetrySec = 8f;
        const int PerPump = 6;
        const int MaxTries = 3;          // сколько раз ищем значок, прежде чем оставить в окне его название насовсем (до перезапуска игры)
        const float ScanKeepSec = 2f;

        /// Сколько попыток даём значку. Значки привязок лежат файлами рядом с DLL: их либо положили, либо нет, искать повторно нечего.
        internal static int TriesFor(string key)
        {
            return key != null && key.StartsWith("bind") ? 1 : MaxTries;
        }

        /// Через сколько секунд искать снова после промаха номер missesBefore + 1.
        internal static float RetryWait(string key, int missesBefore)
        {
            float wait = key.StartsWith("art:") || key.StartsWith("tk2d:") ? ArtRetrySec : RetrySec;
            return System.Math.Min(wait * (1 << System.Math.Min(System.Math.Max(missesBefore, 0), 5)), 90f);
        }

        static void NeedScan()
        {
            if (scan != null) return;
            scan = Resources.FindObjectsOfTypeAll<Transform>();
            scanNames = new string[scan.Length];
            for (int i = 0; i < scan.Length; i++) scanNames[i] = scan[i] != null ? scan[i].name : null;
            if (scanAt < 0f) scanAt = Time.unscaledTime;
        }

        static void NeedSprites()
        {
            if (spriteScan != null) return;
            spriteScan = Resources.FindObjectsOfTypeAll<Sprite>();
            spriteNames = new string[spriteScan.Length];
            for (int i = 0; i < spriteScan.Length; i++) spriteNames[i] = spriteScan[i] != null ? spriteScan[i].name : null;
            if (scanAt < 0f) scanAt = Time.unscaledTime;
        }

        static void DropScans()
        {
            scan = null; scanNames = null; spriteScan = null; spriteNames = null; atlasScan = null; tkScan = null;
            scanAt = -1f;
        }

        /// Окно закрыто или искать нечего: списки объектов игры больше не держим.
        internal static void Rest()
        {
            if (scanAt >= 0f || scan != null || spriteScan != null || atlasScan != null || tkScan != null) DropScans();
        }

        /// Ключ значка привязки i (включена: обычный, выключена: «_off»).
        internal static string BindingKey(int i, bool on)
        {
            return "bind" + i + (on ? "" : "off");
        }

        /// Ключ значка иглы: level 0..4 (у игры предметы Nail1..Nail5).
        internal static string NeedleKey(int level)
        {
            return "needle:" + (Mathf.Clamp(level, 0, 4) + 1);
        }

        /// Ключ значка снаряжения: heart, silk, regen, pouch, kit, crestless, cursed.
        internal static string GearKey(string name)
        {
            return "gear:" + name;
        }

        /// Ключ значка плаща-состояния: 0 нет, 1 странник, 2 Фейдаун, 3 оба.
        internal static string CloakKey(int state)
        {
            return "gear:cloak" + Mathf.Clamp(state, 0, 3);
        }

        /// Ключ значка креста по его внутреннему имени.
        internal static string CrestKey(string name)
        {
            return "crest:" + name;
        }

        /// Ключ значка инструмента по его внутреннему имени.
        internal static string ToolKey(string name)
        {
            return "tool:" + name;
        }

        /// Ключ картинки интерфейса игры по имени спрайта (например overscan_corner_fleur009).
        internal static string ArtKey(string spriteName)
        {
            return "art:" + spriteName;
        }

        /// Ключ куска рамки из коллекции спрайтов tk2d игры (например Border_Fleur_top_corner0007).
        internal static string TkKey(string spriteName)
        {
            return "tk2d:" + spriteName;
        }

        /// Ключ значка навыка по его коду.
        internal static string SkillKey(string code)
        {
            return "skill:" + code;
        }

        /// Готовая текстура или null (тогда её запрашивают, а меню рисует название). Вызывать можно каждый кадр.
        internal static Texture2D Get(string key)
        {
            Texture2D t;
            if (baked.TryGetValue(key, out t)) return t;
            if (gaveUp.Contains(key)) return null;
            if (!wanted.Contains(key)) wanted.Add(key);
            return null;
        }

        /// Из Update, пока открыта вкладка: делает значки из запрошенных (не больше нескольких за кадр).
        internal static void Pump()
        {
            if (wanted.Count == 0) { Rest(); return; }
            float now = Time.unscaledTime;
            if (scanAt >= 0f && now - scanAt > ScanKeepSec) DropScans();   // списки устарели: объекты игры могли смениться
            int done = 0;
            bool missed = false;
            for (int i = wanted.Count - 1; i >= 0 && done < PerPump; i--)
            {
                string key = wanted[i];
                float at;
                if (nextTry.TryGetValue(key, out at) && now < at) continue;
                done++;
                Texture2D tex = null;
                try { tex = Make(key); }
                catch (System.Exception ex) { Host.Caught("Icons/" + key, ex); }
                if (tex != null) { baked[key] = tex; wanted.RemoveAt(i); }
                else
                {
                    // Поиск перебирает все объекты игры, а часть значков не найдётся вовсе (у игрока может не быть файлов привязок,
                    // картинки «без герба» в игре нет). До 0.0.14 такие значки искались снова и снова, пока открыто окно.
                    int n;
                    misses.TryGetValue(key, out n);
                    n++;
                    misses[key] = n;
                    bool file = key.StartsWith("bind");
                    if (n >= TriesFor(key))
                    {
                        wanted.RemoveAt(i);
                        gaveUp.Add(key);
                        nextTry.Remove(key);
                        if (!file && reported.Add("gone " + key))
                            Host.Log.LogInfo("Gear: icon '" + key + "' was not found in " + n + " tries, the window keeps showing its name");
                    }
                    else
                    {
                        nextTry[key] = now + RetryWait(key, n - 1);
                        if (reported.Add("miss " + key)) Host.Log.LogInfo("Gear: icon '" + key + "' is not found yet (the window shows its name, will retry)");
                    }
                    if (key.StartsWith("skill:") && key != SkillKey("strike")) missed = true;
                }
            }
            ReleaseBake();
            if (missed && scan != null && !reported.Contains("diag")) Diagnose();
            if (done == 0) DropScans();   // в этот кадр искать было нечего: заход окончен
        }

        /// Один раз в журнал: что лежит там, где ищем значки навыков (чтобы поправить имена, если что-то не нашлось).
        static void Diagnose()
        {
            int n = 0;
            for (int i = 0; i < scan.Length && n < 60; i++)
            {
                Transform t = scan[i];
                if (t == null || t.parent == null) continue;
                string parent = t.parent.name;
                if (parent != "Radial Layout" && parent != "Cloak States") continue;
                SpriteRenderer[] rs = t.GetComponentsInChildren<SpriteRenderer>(true);
                int withSprite = 0;
                for (int k = 0; k < rs.Length; k++) if (rs[k].sprite != null) withSprite++;
                Host.Log.LogInfo("Gear: skill icons: " + Path(t) + ": SpriteRenderer " + rs.Length + ", with a sprite " + withSprite);
                n++;
            }
            if (n > 0) reported.Add("diag");
            else if (reported.Add("diag-empty" + (++emptyDiag)) && emptyDiag <= 2)
                Host.Log.LogInfo("Gear: skill icons: the scene has no inventory items (Radial Layout / Cloak States); open the inventory in the game once");
        }

        /// Спрайт по ключу -> своя текстура.
        static readonly HashSet<string> fromDll = new HashSet<string>();   // значки, взятые изнутри DLL (LoadoutPack.cs)

        /// Картинка по ключу: свой файл привязки из папки icons, потом картинка изнутри DLL, потом поиск в игре.
        static Texture2D Make(string key)
        {
            if (key.StartsWith("bind") && !key.EndsWith("off"))
            {
                // свой файл важнее картинки изнутри DLL: так значок привязки можно заменить, не пересобирая мод
                Texture2D own = Host.BindIcon(key[4] - '0');
                if (own != null)
                {
                    if (reported.Add("found " + key)) Host.Log.LogInfo("Gear: icon '" + key + "' <- icon of the binding");
                    return own;
                }
            }
            Texture2D inside = Pack.Load(key);
            if (inside != null) { fromDll.Add(key); return inside; }
            return MakeFromGame(key);
        }

        /// Картинка по ключу, вырезанная из самой игры (так было до 0.0.15; так же делается выгрузка для DLL).
        static Texture2D MakeFromGame(string key)
        {
            string note;
            if (key.StartsWith("tk2d:"))
            {
                Texture2D piece = MakeTk(key.Substring(5), out note);
                if (piece != null && reported.Add("found " + key)) Host.Log.LogInfo("Gear: icon '" + key + "' <- " + note);
                return piece;
            }
            if (key.StartsWith("bind"))
            {
                // значки привязок: свои файлы из папки icons (их может не быть). Отдельной «выключенной» картинки нет:
                // окно рисует обычную бледно
                if (key.EndsWith("off")) return null;
                Texture2D own = Host.BindIcon(key[4] - '0');
                if (own != null && reported.Add("found " + key)) Host.Log.LogInfo("Gear: icon '" + key + "' <- icon of the binding");
                return own;
            }
            Texture2D tex = null;
            try
            {
                Sprite sprite = Find(key, out note);
                if (sprite == null) return null;
                tex = Bake(sprite, !(key.StartsWith("art:") || NoStrip(key)));
                // в игре Хорнет на этой картинке смотрит в другую сторону, чем на экране привязок: разворачиваем
                if (tex != null && key == "skill:strike") Mirror(tex, true);
            }
            finally { DropAtlasLeftovers(null); }
            if (tex != null && reported.Add("found " + key)) Host.Log.LogInfo("Gear: icon '" + key + "' <- " + note);
            return tex;
        }

        // Что окно умеет показывать, кроме инструментов и гербов (их список даёт сама игра)
        static readonly string[] FixedGear = { "heart", "silk", "kit", "pouch", "chevrons", "ring", "wide", "slim", "pearl", "cursed", "crestless", "crest" };
        static readonly string[] FixedArt = { "overscan_corner_fleur009", "UI_tool_slot_attack0000", "UI_tool_slot_defend0000", "UI_tool_slot_explore0000", "UI_tool_slot_weave0000" };
        static readonly string[] FixedTk = { "Border_Fleur_top_corner0007", "Border_Fleur_corner0008", "Border_Fleur_corner0007" };

        /// Ключи всех картинок окна, которые не зависят от списка инструментов и гербов игры.
        internal static List<string> FixedKeys()
        {
            var keys = new List<string>();
            foreach (string g in FixedGear) keys.Add(GearKey(g));
            for (int i = 0; i < 4; i++) keys.Add(CloakKey(i));
            foreach (Build.Skill sk in Build.Skills)
                if (sk.Code != "drift" && sk.Code != "fay") keys.Add(SkillKey(sk.Code));   // плащи окно показывает одной плиткой (cloak0…3)
            for (int i = 0; i < 5; i++) keys.Add(NeedleKey(i));
            foreach (string a in FixedArt) keys.Add(ArtKey(a));
            foreach (string t in FixedTk) keys.Add(TkKey(t));
            for (int i = 0; i < 4; i++) keys.Add(BindingKey(i, true));
            return keys;
        }

        /// Выгрузка всех картинок окна из игры в папку (PNG и index.txt), чтобы вшить их в DLL. Только из Update.
        /// Берутся все инструменты и гербы игры, а не только открытые в этом сейве. Возвращает строку для окна.
        internal static string Export(string dir)
        {
            List<string> keys = FixedKeys();
            try { foreach (ToolCrest c in ToolItemManager.GetAllCrests()) if (c != null) keys.Add(CrestKey(c.name)); }
            catch (System.Exception ex) { Host.Caught("Icons/Export crests", ex); }
            try { foreach (ToolItem t in ToolItemManager.GetAllTools()) if (t != null) keys.Add(ToolKey(t.name)); }
            catch (System.Exception ex) { Host.Caught("Icons/Export tools", ex); }
            var unique = new List<string>();
            foreach (string k in keys) if (!unique.Contains(k)) unique.Add(k);
            var missing = new List<string>();
            var temp = new List<Texture2D>();
            int n;
            try
            {
                n = Pack.Export(dir, unique, key =>
                {
                    Texture2D t;
                    // уже вырезана из игры в этом запуске: берём её; взятую изнутри DLL не берём, выгрузка всегда из игры
                    if (!fromDll.Contains(key) && baked.TryGetValue(key, out t) && t != null) return t;
                    t = MakeFromGame(key);
                    if (t != null && !key.StartsWith("bind")) temp.Add(t);   // значок привязки общий с экраном, его не трогаем
                    return t;
                }, missing);
            }
            catch (System.Exception ex)
            {
                Host.Caught("Icons/Export", ex);
                ReleaseBake(); DropScans();
                return L.T("Картинки не выгрузились: ", "The pictures were not exported: ") + ex.Message;
            }
            finally
            {
                for (int i = 0; i < temp.Count; i++) if (temp[i] != null) Object.Destroy(temp[i]);
            }
            ReleaseBake();
            DropScans();
            Host.Log.LogInfo("Gear: pictures exported for the DLL: " + n + " of " + unique.Count + " to " + dir
                + (missing.Count > 0 ? "; not found in the game: " + string.Join(", ", missing.ToArray()) : ""));
            return L.T("Картинки выгружены: ", "Pictures exported: ") + n + L.T(" из ", " of ") + unique.Count + L.T(". Папка: ", ". Folder: ") + dir;
        }

        /// Значки, у которых «обрывки» стирать нельзя: тонкое кольцо, центр катушки, жемчужины, орб.
        static bool NoStrip(string key)
        {
            return key == "gear:orb" || key == "gear:ring" || key == "gear:wide" || key == "gear:slim" || key == "gear:pearl";
        }

        static Sprite Find(string key, out string note)
        {
            note = "";
            if (key.StartsWith("art:")) return Art(key.Substring(4), out note);
            if (key.StartsWith("needle:"))
                return Inventory("Nail" + key.Substring(7), "Needle", out note);
            if (key.StartsWith("gear:")) return Gear(key.Substring(5), out note);
            if (key.StartsWith("crest:"))
            {
                ToolCrest crest = ToolItemManager.GetCrestByName(key.Substring(6));
                if (crest == null) return null;
                note = "крест " + crest.name;
                return crest.CrestSprite;
            }
            if (key.StartsWith("tool:"))
            {
                ToolItem tool = ToolItemManager.GetToolByName(key.Substring(5));
                if (tool == null) return null;
                note = "инструмент " + tool.name;
                return tool.GetInventorySprite(ToolItem.IconVariants.Default);
            }
            string code = key.StartsWith("skill:") ? key.Substring(6) : key;
            switch (code)
            {
                case "dash": return Inventory("Sprint", out note);
                case "claw": return Inventory("Harpoon Dash", out note);
                case "eva": return Inventory("Eva Heal", out note);
                case "soar": return Inventory("Super Jump", out note);
                case "grip": return Inventory("Wall Jump", out note);
                case "needolin": return Inventory("Needolin", out note);
                case "drift": return Inventory("CloakState_1", out note);   // 1 — только плащ странника
                case "fay": return Inventory("CloakState_2", out note);     // 2 — только плащ Фейдаун
                // белый силуэт Хорнет со вспышкой: картинка подсказки игры о технике иглы (атлас подсказок)
                case "strike": return FromAtlas("prompt_nail_art", "prompts.spriteatlas.bundle", out note);
            }
            return null;
        }

        /// Значки снаряжения: из инвентаря игры (маски, шёлк, катушка) и из её загруженных спрайтов.
        static Sprite Gear(string name, out string note)
        {
            note = "";
            switch (name)
            {
                case "heart": return Inventory("Pieces 4", "Heart Pieces", out note);   // «Pieces 4» — целая маска
                case "silk": return Inventory("Full", "Spool Pieces", out note);        // «Full» — целая катушка
                case "regen": return Inventory("Spool", "Spool Group", out note);
                case "orb": return Direct("New Item Orb", "Needle", out note);         // красный «орб» над иглой
                case "ring": return Direct("Icon Ring", "Spool Group", out note);      // кольцо вокруг катушки
                case "wide": return Direct("Wide", "Spool", out note);                 // центр катушки: широкий
                case "slim": return Direct("Slim", "Spool", out note);                 // и узкий
                case "pearl": return Direct("Left", "Heart", out note);                // жемчужина сердца шёлка
                // Дальше то, что в Encore давал набор ресурсов другого мода. Здесь это те же картинки, но взятые у самой игры,
                // из её атласа инвентаря (имена сверены по файлам игры 1.1.33404).
                // Не нашлось — окно пишет название.
                case "pouch": return FromAtlas("Inv_tool_pouch_upgrade", InvAtlas, out note);
                case "kit": return FromAtlas("icon_tool_kit_upgrade", InvAtlas, out note);           // красный свёрток с инструментами
                case "chevrons": return FromAtlas("_0000_T_upgrade_mini_icon", InvAtlas, out note);  // две белые стрелки «улучшение»
                case "crestless": return CrestArt(false, out note);
                case "crest": return FromAtlas("Hornet_Inv_pane_icons_0001_crest", InvAtlas, out note);   // общий знак герба (вкладка инвентаря)
                case "cursed": return CrestArt(true, out note);
                // плащи: предметы самой игры. 0 — плащ охотницы (нет ни одного), 1 — плащ странника, 2 — Фейдаун без странника, 3 — оба
                case "cloak0": return FromAtlas("I_crimson_cloak", InvAtlas, out note);
                case "cloak1": return FromAtlas("I_spine_cloak", InvAtlas, out note);
                case "cloak2": return FromAtlas("I_crimson_cloak_down", InvAtlas, out note);
                case "cloak3": return FromAtlas("I_spine_cloak_down", InvAtlas, out note);
            }
            return null;
        }

        /// Спрайт интерфейса по имени среди всех загруженных (у спрайтов из атласа к имени может быть приписано «(Clone)»).
        static Sprite Art(string name, out string note)
        {
            note = "";
            NeedSprites();
            string clone = name + "(Clone)";
            Sprite found = null;
            for (int i = 0; i < spriteScan.Length; i++)
            {
                string n = spriteNames[i];
                if (n != name && n != clone) continue;
                Sprite s = spriteScan[i];
                if (s == null) continue;
                if (found == null || s.rect.width * s.rect.height > found.rect.width * found.rect.height) found = s;
            }
            if (found != null) note = "спрайт " + found.name + " " + (int)found.rect.width + "x" + (int)found.rect.height;
            return found;
        }

        /// Спрайт самого предмета с таким именем и родителем (без поиска «значка» среди детей).
        static Sprite Direct(string objectName, string parentName, out string note)
        {
            note = "";
            NeedScan();
            for (int i = 0; i < scan.Length; i++)
            {
                if (scanNames[i] != objectName) continue;
                Transform t = scan[i];
                if (t == null) continue;
                if (t.parent == null || t.parent.name != parentName) continue;
                SpriteRenderer r = t.GetComponent<SpriteRenderer>();
                if (r == null || r.sprite == null) continue;
                note = "инвентарь: " + Path(t) + " (спрайт " + r.sprite.name + ")";
                return r.sprite;
            }
            return null;
        }

        static System.Type tkDataType;

        /// Кусок из коллекции спрайтов tk2d: ищется среди загруженных коллекций по имени (через отражение: сам tk2d не подключён),
        /// вырезается из атласа; если лежит в атласе повёрнутым (flipped = 1) — поворачивается обратно.
        static System.Reflection.FieldInfo tkNameField;

        static Texture2D MakeTk(string name, out string note)
        {
            note = "";
            if (tkDataType == null)
            {
                System.Reflection.Assembly[] all = System.AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < all.Length && tkDataType == null; i++)
                {
                    try { tkDataType = all[i].GetType("tk2dSpriteCollectionData"); } catch (System.Exception) { }
                }
                if (tkDataType == null) return null;
            }
            if (tkScan == null)
            {
                tkScan = Resources.FindObjectsOfTypeAll(tkDataType);
                if (scanAt < 0f) scanAt = Time.unscaledTime;
            }
            Object[] cols = tkScan;
            System.Reflection.FieldInfo defsField = tkDataType.GetField("spriteDefinitions");
            if (defsField == null) return null;
            for (int c = 0; c < cols.Length; c++)
            {
                if (cols[c] == null) continue;
                System.Array defs = defsField.GetValue(cols[c]) as System.Array;
                if (defs == null) continue;
                for (int i = 0; i < defs.Length; i++)
                {
                    object def = defs.GetValue(i);
                    if (def == null) continue;
                    System.Type dt = def.GetType();
                    if (tkNameField == null || tkNameField.DeclaringType != dt) tkNameField = dt.GetField("name");   // поле ищем один раз, а не на каждый спрайт
                    string n = tkNameField != null ? tkNameField.GetValue(def) as string : null;
                    if (n != name) continue;
                    Vector2[] uvs = dt.GetField("uvs").GetValue(def) as Vector2[];
                    Material mat = dt.GetField("material").GetValue(def) as Material;
                    if (uvs == null || uvs.Length < 3 || mat == null || mat.mainTexture == null) continue;
                    Texture src = mat.mainTexture;
                    float x0 = 1f, x1 = 0f, y0 = 1f, y1 = 0f;
                    for (int k = 0; k < uvs.Length; k++)
                    {
                        x0 = Mathf.Min(x0, uvs[k].x); x1 = Mathf.Max(x1, uvs[k].x);
                        y0 = Mathf.Min(y0, uvs[k].y); y1 = Mathf.Max(y1, uvs[k].y);
                    }
                    Rect r = new Rect(Mathf.Round(x0 * src.width), Mathf.Round(y0 * src.height),
                        Mathf.Round((x1 - x0) * src.width), Mathf.Round((y1 - y0) * src.height));
                    Texture2D tex = BakeRegion(src, r);
                    if (tex == null) return null;
                    int flipped = System.Convert.ToInt32(dt.GetField("flipped").GetValue(def));
                    if (flipped == 1) tex = TurnLeft(tex);
                    note = "tk2d " + n + " " + tex.width + "x" + tex.height + (flipped == 1 ? " (повёрнут)" : "");
                    return tex;
                }
            }
            return null;
        }

        /// Поворот картинки на 90 градусов против часовой стрелки.
        static Texture2D TurnLeft(Texture2D tex)
        {
            int w = tex.width, h = tex.height;
            Color32[] src = tex.GetPixels32();
            Color32[] dst = new Color32[src.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    dst[x * h + (h - 1 - y)] = src[y * w + x];
            Texture2D turned = new Texture2D(h, w, TextureFormat.RGBA32, false);
            turned.SetPixels32(dst);
            turned.Apply(false);
            turned.filterMode = FilterMode.Bilinear;
            turned.wrapMode = TextureWrapMode.Clamp;
            Object.Destroy(tex);
            return turned;
        }

        /// Картинка самого герба «без герба» (cursed = false) или «проклятая» (cursed = true), как её рисует игра:
        /// сам герб, а если его нет (у «без герба» рисовать нечего) — его силуэт или свечение.
        static Sprite CrestArt(bool cursed, out string note)
        {
            note = "";
            try
            {
                ToolCrest c = cursed ? GlobalSettings.Gameplay.CursedCrest : GlobalSettings.Gameplay.CloaklessCrest;
                if (c == null) return null;
                Sprite s = c.CrestSprite;
                string what = "герб ";
                if (s == null) { s = c.CrestSilhouette; what = "силуэт герба "; }
                if (s == null) { s = c.CrestGlow; what = "свечение герба "; }
                if (s == null) return null;
                note = what + c.name;
                return s;
            }
            catch (System.Exception) { return null; }
        }

        const string InvAtlas = "inventory.spriteatlas.bundle";

        static UnityEngine.U2D.SpriteAtlas[] atlasScan;
        static Sprite atlasClone;       // копия картинки, которую только что выдал атлас (её убирает Make)
        static AssetBundle tempBundle;  // файл атласа игры, открытый ради одной картинки (его закрывает Make)
        static bool atlasesReported;
        static string atlasDir;
        static readonly HashSet<string> fileTried = new HashSet<string>();

        /// Картинка игры по имени. Сначала среди уже загруженных спрайтов, потом в атласах, которые игра держит в памяти
        /// (атлас инвентаря загружен всегда, но отдельные его картинки появляются в памяти, только когда нужны игре).
        /// Если атласа в памяти нет (атлас подсказок игра грузит, только когда показывает подсказку), его файл на минуту
        /// открывается с диска: картинка вырезается, и файл тут же закрывается. Файл игры при этом не меняется.
        static Sprite FromAtlas(string name, string file, out string note)
        {
            Sprite s = Art(name, out note);
            if (s != null) return s;
            if (atlasScan == null)
            {
                atlasScan = Resources.FindObjectsOfTypeAll<UnityEngine.U2D.SpriteAtlas>();
                if (scanAt < 0f) scanAt = Time.unscaledTime;
                if (!atlasesReported)
                {
                    atlasesReported = true;
                    var names = new List<string>();
                    for (int i = 0; i < atlasScan.Length; i++) if (atlasScan[i] != null) names.Add(atlasScan[i].name);
                    Host.Log.LogInfo("Gear: sprite atlases in memory: " + (names.Count > 0 ? string.Join(", ", names.ToArray()) : "none"));
                }
            }
            for (int i = 0; i < atlasScan.Length; i++)
            {
                UnityEngine.U2D.SpriteAtlas atlas = atlasScan[i];
                if (atlas == null) continue;
                Sprite got = atlas.GetSprite(name);
                if (got == null) continue;
                note = "атлас " + atlas.name + ": " + name + " " + (int)got.rect.width + "x" + (int)got.rect.height;
                atlasClone = got;
                return got;
            }
            return string.IsNullOrEmpty(file) ? null : FromAtlasFile(name, file, out note);
        }

        /// Папка атласов игры на диске (StreamingAssets/aa/<платформа>/atlases_assets_assets/sprites/_atlases) или пусто.
        static string AtlasDir()
        {
            if (atlasDir != null) return atlasDir;
            atlasDir = "";
            try
            {
                string aa = System.IO.Path.Combine(Application.streamingAssetsPath, "aa");
                if (System.IO.Directory.Exists(aa))
                    foreach (string platform in System.IO.Directory.GetDirectories(aa))
                    {
                        string dir = System.IO.Path.Combine(System.IO.Path.Combine(System.IO.Path.Combine(platform, "atlases_assets_assets"), "sprites"), "_atlases");
                        if (System.IO.Directory.Exists(dir)) { atlasDir = dir; break; }
                    }
            }
            catch (System.Exception ex) { Host.Caught("Icons/AtlasDir", ex); }
            if (atlasDir.Length == 0) Host.Log.LogInfo("Gear: the folder of the game's sprite atlases was not found on disk");
            return atlasDir;
        }

        /// Картинка из файла атласа игры, которого сейчас нет в памяти. Файл остаётся открытым до конца Make (tempBundle).
        static Sprite FromAtlasFile(string name, string file, out string note)
        {
            note = "";
            string dir = AtlasDir();
            if (dir.Length == 0 || tempBundle != null) return null;
            string path = System.IO.Path.Combine(dir, file);
            if (!System.IO.File.Exists(path))
            {
                if (fileTried.Add(file)) Host.Log.LogInfo("Gear: the game's atlas file " + file + " was not found");
                return null;
            }
            AssetBundle bundle = AssetBundle.LoadFromFile(path);
            if (bundle == null)
            {
                // игра уже держит этот файл открытым: тогда его атлас найдётся в памяти при следующей попытке
                if (fileTried.Add(file)) Host.Log.LogInfo("Gear: the game's atlas file " + file + " is already open, will look in memory");
                return null;
            }
            tempBundle = bundle;
            UnityEngine.U2D.SpriteAtlas[] atlases = bundle.LoadAllAssets<UnityEngine.U2D.SpriteAtlas>();
            for (int i = 0; atlases != null && i < atlases.Length; i++)
            {
                if (atlases[i] == null) continue;
                Sprite got = atlases[i].GetSprite(name);
                if (got == null) continue;
                note = "файл атласа " + file + ": " + name + " " + (int)got.rect.width + "x" + (int)got.rect.height;
                atlasClone = got;
                return got;
            }
            if (fileTried.Add(file + "|" + name)) Host.Log.LogInfo("Gear: the game's atlas file " + file + " has no sprite " + name);
            return null;
        }

        /// После вырезания: копия спрайта и открытый ради неё файл атласа больше не нужны.
        static void DropAtlasLeftovers(Sprite used)
        {
            if (atlasClone != null)
            {
                Object.Destroy(atlasClone);
                atlasClone = null;
            }
            if (tempBundle != null)
            {
                try { tempBundle.Unload(true); }
                catch (System.Exception ex) { Host.Caught("Icons/Unload", ex); }
                tempBundle = null;
            }
        }

        /// Значок предмета инвентаря с таким именем. Сначала в самом инвентаре (Radial Layout / Cloak States), потом где угодно.
        static Sprite Inventory(string objectName, out string note)
        {
            return Inventory(objectName, null, out note);
        }

        /// То же, но с жёстким родителем: предмет с таким именем прямо под объектом parentName (null — как выше).
        static Sprite Inventory(string objectName, string parentName, out string note)
        {
            note = "";
            NeedScan();
            int passes = parentName == null ? 2 : 1;
            for (int pass = 0; pass < passes; pass++)
            {
                for (int i = 0; i < scan.Length; i++)
                {
                    if (scanNames[i] != objectName) continue;
                    Transform t = scan[i];
                    if (t == null) continue;
                    if (parentName != null)
                    {
                        if (t.parent == null || t.parent.name != parentName) continue;
                    }
                    else if (pass == 0)
                    {
                        string parent = t.parent != null ? t.parent.name : "";
                        if (parent != "Radial Layout" && parent != "Cloak States") continue;
                    }
                    Sprite s = IconOf(t);
                    if (s == null) continue;
                    note = "инвентарь: " + Path(t) + " (спрайт " + s.name + ")";
                    return s;
                }
            }
            return null;
        }

        /// Самый «значковый» спрайт среди самого объекта и его детей: «Icon», иначе самый большой, без подсветок и рамок.
        static Sprite IconOf(Transform t)
        {
            SpriteRenderer[] all = t.GetComponentsInChildren<SpriteRenderer>(true);
            Sprite best = null;
            float bestScore = -1f;
            for (int i = 0; i < all.Length; i++)
            {
                SpriteRenderer r = all[i];
                Sprite s = r.sprite;
                if (s == null) continue;
                string n = r.name.ToLowerInvariant();
                if (n.Contains("orb") || n.Contains("flash") || n.Contains("glow") || n.Contains("frame") || n.Contains("back")
                    || n.Contains("shadow") || n.Contains("select") || n.Contains("arrow") || n.Contains("amount")) continue;
                float score = s.rect.width * s.rect.height + (n == "icon" ? 1e9f : 0f);
                if (score > bestScore) { bestScore = score; best = s; }
            }
            return best;
        }

        static string Path(Transform t)
        {
            string p = t.name;
            int depth = 0;
            while (t.parent != null && depth < 6) { t = t.parent; p = t.name + "/" + p; depth++; }
            return p;
        }

        /// Стирает с картинки обрывки, которые не относятся к самому значку: у навыков в инвентаре к каждому спрайту прилипает кусочек
        /// кольца вокруг катушки, у масок — клочок тени. Стирается всякая отдельная часть картинки, которая касается края и меньше
        /// 15 % самой большой части. Цельный значок (игла, маска, шапка) не страдает; у «Ударной иглы» могут пропасть крайние искры.
        static void DropStrays(Texture2D tex)
        {
            int w = tex.width, h = tex.height;
            if (w < 8 || h < 8 || w * h > 1048576) return;
            Color32[] px = tex.GetPixels32();
            int total = px.Length;
            int[] label = new int[total];
            int[] stack = new int[total];
            List<int> areas = new List<int>();
            List<bool> edge = new List<bool>();
            for (int start = 0; start < total; start++)
            {
                if (px[start].a < 24 || label[start] != 0) continue;
                int id = areas.Count + 1;
                int sp = 0, area = 0;
                bool touches = false;
                stack[sp++] = start;
                label[start] = id;
                while (sp > 0)
                {
                    int p = stack[--sp];
                    area++;
                    int x = p % w, y = p / w;
                    if (x == 0 || y == 0 || x == w - 1 || y == h - 1) touches = true;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int ny = y + dy;
                        if (ny < 0 || ny >= h) continue;
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx;
                            if (nx < 0 || nx >= w || (dx == 0 && dy == 0)) continue;
                            int q = ny * w + nx;
                            if (label[q] != 0 || px[q].a < 24) continue;
                            label[q] = id;
                            stack[sp++] = q;
                        }
                    }
                }
                areas.Add(area);
                edge.Add(touches);
            }
            if (areas.Count < 2) return;
            int biggest = 0;
            for (int i = 0; i < areas.Count; i++) if (areas[i] > biggest) biggest = areas[i];
            bool changed = false;
            for (int i = 0; i < total; i++)
            {
                int l = label[i];
                if (l == 0) continue;
                if (edge[l - 1] && areas[l - 1] < biggest * 0.15f)
                {
                    px[i].a = 0;
                    changed = true;
                }
            }
            if (!changed) return;
            tex.SetPixels32(px);
            tex.Apply(false);
        }

        static Texture bakeSrc;
        static RenderTexture bakeRt;

        /// Отпускает временную копию атласа (она одна на все значки из одного атласа за один проход Pump).
        static void ReleaseBake()
        {
            if (bakeRt != null) RenderTexture.ReleaseTemporary(bakeRt);
            bakeRt = null;
            bakeSrc = null;
        }

        /// Вырезает спрайт из его текстуры (атласа) в отдельную читаемую текстуру.
        /// Атлас копируется в RenderTexture один раз на проход: инструментов много, и почти все лежат в одном атласе.
        static Texture2D Bake(Sprite sprite, bool strip)
        {
            Texture2D src = sprite.texture;
            if (src == null) return null;
            Texture2D tex = BakeRegion(src, sprite.textureRect);
            if (tex == null) return null;
            // в атласе картинка может лежать отражённой (так у плаща в атласе инвентаря): возвращаем как нарисована
            try
            {
                if (sprite.packed)
                {
                    SpritePackingRotation rot = sprite.packingRotation;
                    if (rot == SpritePackingRotation.FlipHorizontal || rot == SpritePackingRotation.Rotate180) Mirror(tex, true);
                    if (rot == SpritePackingRotation.FlipVertical || rot == SpritePackingRotation.Rotate180) Mirror(tex, false);
                }
            }
            catch (System.Exception ex) { Host.Caught("Icons/rotation", ex); }
            if (strip) DropStrays(tex);
            return tex;
        }

        /// Вырезает прямоугольник (в пикселях, начало внизу слева) из текстуры.
        /// Отражает картинку: horizontal — слева направо, иначе сверху вниз.
        static void Mirror(Texture2D tex, bool horizontal)
        {
            int w = tex.width, h = tex.height;
            Color32[] px = tex.GetPixels32();
            Color32[] flipped = new Color32[px.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    flipped[y * w + x] = horizontal ? px[y * w + (w - 1 - x)] : px[(h - 1 - y) * w + x];
            tex.SetPixels32(flipped);
            tex.Apply(false);
        }

        static Texture2D BakeRegion(Texture src, Rect r)
        {
            int w = Mathf.Max(1, (int)r.width), h = Mathf.Max(1, (int)r.height);
            RenderTexture previous = RenderTexture.active;
            try
            {
                if (bakeRt == null || bakeSrc != src)
                {
                    ReleaseBake();
                    bakeRt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
                    Graphics.Blit(src, bakeRt);
                    bakeSrc = src;
                }
                RenderTexture.active = bakeRt;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(r.x, r.y, w, h), 0, 0);
                tex.Apply(false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                return tex;
            }
            finally
            {
                RenderTexture.active = previous;
            }
        }
    }
}
