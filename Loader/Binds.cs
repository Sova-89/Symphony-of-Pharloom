// Symphony of Pharloom: привязки («бинды») игла, шёлк, инструменты, маски.
//
// Код свой. Правила и числа те же, что в Gods of Pharloom, чтобы забеги можно было сравнивать:
//   игла          урон иглы 5 / 9 / 13 / 17 / 21 становится 4 / 7 / 10 / 13 / 13
//   шёлк          катушка не больше 9
//   инструменты   красные, синие и жёлтые инструменты не работают, навыки шёлка остаются
//   маски         не больше 5 масок
//
// Привязки действуют во всей игре, а не только в боях мода.
// Сейв при этом не меняется: число масок, размер катушки, урон иглы и надетые инструменты в сейве остаются
// настоящими. Игре подменяются ответы на четыре вопроса: «какой урон у иглы» (PlayerData.nailDamage),
// «сколько масок сейчас» (PlayerData.CurrentMaxHealth, по нему же рисуются маски на экране),
// «какая катушка сейчас» (PlayerData.CurrentSilkMaxBasic, по нему же рисуется катушка) и «надет ли инструмент».
// Меняются только текущие здоровье и шёлк: они не могут быть выше предела привязки.
// Какие привязки включены, мод помнит в своём файле настроек, раздел [Binds].
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        internal const int BindNeedle = 0, BindSilk = 1, BindTools = 2, BindMasks = 3;
        internal const int BindCount = 4;
        internal const int SilkCap = 9, MaskCap = 5;
        static readonly string[] BindKeys = { "Needle", "Silk", "Tools", "Masks" };
        static readonly string[] BindNames = { "Игла", "Шёлк", "Инструменты", "Маски" };
        static readonly string[] BindInfo =
        {
            "Игла бьёт слабее: урон 5 / 9 / 13 / 17 / 21 становится 4 / 7 / 10 / 13 / 13",
            "Катушка шёлка не больше 9",
            "Инструменты не работают. Навыки шёлка остаются",
            "Не больше 5 масок",
        };
        static readonly string[] BindIconFiles = { "bind_needle.png", "bind_silk.png", "bind_tools.png", "bind_masks.png" };

        static readonly ConfigEntry<bool>[] cfgBind = new ConfigEntry<bool>[BindCount];
        ConfigEntry<KeyCode> keyBinds;
        static readonly bool[] bindTest = new bool[BindCount];   // для стенда: настройки BepInEx там нет
        static bool trimLogged;       // про подрезанные здоровье и шёлк в лог пишем один раз за запуск

        // ---------- настройки и вставки в игру ----------
        void InitBindsConfig()
        {
            for (int i = 0; i < BindCount; i++)
                cfgBind[i] = Config.Bind("Binds", BindKeys[i], false, "Привязка «" + BindNames[i] + "»: " + BindInfo[i] + ". Меняется в окне привязок.");
        }

        void InitBinds()
        {
            var h = new Harmony("sova.symphony.binds");
            Guard(h, "needle", AccessTools.PropertyGetter(typeof(PlayerData), "nailDamage"), nameof(NeedlePostfix));
            Guard(h, "masks", AccessTools.PropertyGetter(typeof(PlayerData), "CurrentMaxHealth"), nameof(MaxHealthPostfix));
            Guard(h, "silk", AccessTools.PropertyGetter(typeof(PlayerData), "CurrentSilkMaxBasic"), nameof(SilkMaxPostfix));
            Guard(h, "tools", AccessTools.Method(typeof(ToolItemManager), "IsToolEquipped", new[] { typeof(ToolItem), typeof(ToolEquippedReadSource) }), nameof(ToolEquippedPostfix));
            Guard(h, "tools", AccessTools.Method(typeof(ToolItemManager), "GetBoundAttackTool",
                new[] { typeof(AttackToolBinding), typeof(ToolEquippedReadSource), typeof(AttackToolBinding).MakeByRefType() }), nameof(BoundToolPostfix));
        }

        void Guard(Harmony h, string what, MethodBase m, string postfix)
        {
            if (m == null) { Logger.LogError("Binds: the game method for the " + what + " binding was not found, this binding will not work"); return; }
            try { h.Patch(m, postfix: new HarmonyMethod(typeof(Plugin), postfix)); }
            catch (Exception e) { Logger.LogError("Binds: could not hook " + m.Name + " (" + what + " binding): " + e.Message); }
        }

        internal static bool BindOn(int i)
        {
            if (i < 0 || i >= BindCount) return false;
            return cfgBind[i] != null ? cfgBind[i].Value : bindTest[i];
        }

        static bool Live(int i) { return BindOn(i); }

        internal static bool AnyBind()
        {
            for (int i = 0; i < BindCount; i++) if (BindOn(i)) return true;
            return false;
        }

        internal static string BindList()
        {
            var on = new List<string>();
            for (int i = 0; i < BindCount; i++) if (BindOn(i)) on.Add(BindKeys[i]);
            return on.Count == 0 ? "none" : string.Join(", ", on);
        }

        // ---------- правила ----------
        // Урон иглы под привязкой. Таблица та же, что в GoP: выше 13 даёт 13; 10–13 даёт 10; 6–9 даёт 7; 4–5 даёт 4; 3 и ниже даёт 1.
        internal static int BoundNeedle(int damage)
        {
            if (damage > 13) return 13;
            if (damage >= 10) return 10;
            if (damage >= 6) return 7;
            if (damage >= 4) return 4;
            return 1;
        }

        internal static int BoundSilk(int silkMax) { return Math.Min(silkMax, SilkCap); }
        internal static int BoundMasks(int masks) { return Math.Min(masks, MaskCap); }

        // ---------- ответы игры под привязками ----------
        // «Сколько масок сейчас»: по этому числу игра лечит, считает полное здоровье и рисует маски на экране
        public static void MaxHealthPostfix(ref int __result)
        {
            if (__result > MaskCap && Live(BindMasks)) __result = MaskCap;
        }

        // «Какая катушка сейчас» (без инструмента, который её удлиняет): по этому числу игра копит шёлк и рисует катушку
        public static void SilkMaxPostfix(ref int __result)
        {
            if (__result > SilkCap && Live(BindSilk)) __result = SilkCap;
        }

        public static void NeedlePostfix(ref int __result)
        {
            if (Live(BindNeedle)) __result = BoundNeedle(__result);
        }

        // «Надет ли инструмент»: под привязкой инструментов «да» остаётся только у навыков шёлка
        public static void ToolEquippedPostfix(ToolItem __0, ref bool __result)
        {
            if (__result && Live(BindTools) && (object)__0 != null && __0.Type != ToolItemType.Skill) __result = false;
        }

        // «Какой инструмент стоит на кнопке броска»: под привязкой инструментов только навык шёлка
        public static void BoundToolPostfix(ref ToolItem __result)
        {
            if ((object)__result != null && Live(BindTools) && __result.Type != ToolItemType.Skill) __result = null;
        }

        // ---------- текущие здоровье и шёлк ----------
        // Текущее здоровье не выше числа масок под привязкой, текущий шёлк не выше катушки под привязкой.
        // Пределы в сейве не трогаются. Возвращает, что поправлено (пусто: ничего).
        internal static string ClampNow(PlayerData pd)
        {
            string said = "";
            if (BindOn(BindMasks))
            {
                int cap = BoundMasks(pd.CurrentMaxHealth);
                if (pd.health > cap) { said = "health " + pd.health + " -> " + cap; pd.health = cap; }
            }
            if (BindOn(BindSilk))
            {
                int cap;
                try { cap = pd.CurrentSilkMax; }      // с инструментом, который удлиняет катушку, если он надет и работает
                catch (Exception) { return said; }
                if (pd.silk > cap) { said += (said.Length > 0 ? ", " : "") + "silk " + pd.silk + " -> " + cap; pd.silk = cap; }
            }
            return said;
        }

        // Каждый кадр, пока включена привязка масок или шёлка. Игра сама ставит здоровье «с запасом», когда герой
        // вылечен полностью (старое правило из Hollow Knight), и на загрузке сейва здоровье бывает выше предела.
        void BindsTick()
        {
            if (!BindOn(BindMasks) && !BindOn(BindSilk)) return;
            var pd = PlayerData.instance;
            if (pd == null || HeroController.SilentInstance == null) return;
            string said;
            try { said = ClampNow(pd); }
            catch (Exception e) { if (!trimLogged) { trimLogged = true; Logger.LogWarning("Binds: current health and silk could not be checked: " + e.Message); } return; }
            if (said.Length == 0 || trimLogged) return;
            trimLogged = true;
            Logger.LogInfo("Binds: current values trimmed to the limits of the bindings: " + said + " (the save keeps its real mask and spool counts; later trims are not logged)");
        }

        // Бой мода начинается: привязки и так действуют, пишем в лог, с чем идёт игрок
        void BindsOnForFight(PlayerData pd)
        {
            if (!AnyBind() || pd == null) return;
            string facts = "";
            try
            {
                facts = "; needle damage " + pd.nailDamage + ", masks " + pd.CurrentMaxHealth + " (save " + pd.maxHealth + "), spool " + pd.CurrentSilkMax + " (save " + pd.silkMax + ")";
            }
            catch (Exception) { }
            Logger.LogInfo("Binds: on in this fight: " + BindList() + facts);
        }

        // ---------- экранные счётчики ----------
        // Приводит маски, катушку и значки инструментов на экране к тому, что сейчас в памяти игры.
        void SyncHud(string why)
        {
            var pd = PlayerData.instance;
            if (pd == null) return;
            try { ToolItemManager.ReportAllBoundAttackToolsUpdated(); ToolItemManager.SendEquippedChangedEvent(true); EventRegister.SendEvent("DELIVERY HUD REFRESH", null); }
            catch (Exception e) { Logger.LogWarning("Binds: tool icons were not refreshed: " + e.Message); }
            try
            {
                var spool = SilkSpool.Instance;
                if (spool != null) { spool.DrawSpool(); spool.RefreshSilk(); }
            }
            catch (Exception e) { Logger.LogWarning("Binds: the silk spool was not redrawn: " + e.Message); }
            try { EventRegister.SendEvent(EventRegisterEvents.HealthUpdate, null); }
            catch (Exception e) { Logger.LogWarning("Binds: health update event failed: " + e.Message); }
            // Маски: событие смены инструментов выше уже отправило каждую маску перепроверить число масок (так игра
            // делает сама). Нам остаётся подтолкнуть те, что ждут смены рамки HUD, и записать итог в лог.
            StartCoroutine(MasksSettle(why, ++hudSync));
        }

        // Автоматы масок на экране (у каждой маски свой «health_display»)
        List<PlayMakerFSM> MaskFsms()
        {
            var masks = new List<PlayMakerFSM>();
            var cams = GameCameras.instance;
            var hud = cams != null ? cams.hudCanvasSlideOut : null;
            var holder = hud != null ? hud.transform.Find("Health") : null;
            if (holder == null) return masks;
            foreach (Transform t in holder)
            {
                // среди объектов есть заготовка маски: она выключена, её автомат не запущен, на экране её нет
                if (!t.gameObject.activeInHierarchy) continue;
                foreach (var fsm in t.GetComponents<PlayMakerFSM>())
                    if (fsm.FsmName == "health_display" && !string.IsNullOrEmpty(fsm.Fsm.ActiveStateName)) { masks.Add(fsm); break; }
            }
            return masks;
        }

        static bool maskFsmLogged;

        // В 0.7.0 мод сам прятал маски по порядку объектов на экране, и порядок оказался не тем: вместо 5 масок было 4.
        // Теперь маски решают сами: каждая знает свой номер и сверяет его с числом масок в памяти игры.
        // Маска, которой пора уйти или вернуться, ждёт от игры событие «HUD FRAME CHANGED» (в игре оно приходит
        // со сменой герба). Шлём его только таким маскам, остальные не трогаем.
        int hudSync;      // номер последнего обновления экрана: проверку масок доводит до конца только последнее

        IEnumerator MasksSettle(string why, int sync)
        {
            yield return new WaitForSeconds(0.7f);
            if (sync != hudSync) yield break;      // после нас было ещё изменение (быстрые нажатия в окне): проверит оно
            var masks = MaskFsms();
            if (masks.Count == 0) { Logger.LogWarning("Binds: the mask row of the HUD was not found, masks on screen may show the old count"); yield break; }
            if (!maskFsmLogged) { maskFsmLogged = true; LogMaskCheck(masks[0]); }
            int nudged = 0;
            foreach (var fsm in masks)
            {
                if (fsm == null) continue;
                string s = fsm.Fsm.ActiveStateName;
                if (s == "Wait HUD Change" || s == "Wait HUD Change 2") { fsm.SendEvent("HUD FRAME CHANGED"); nudged++; }
            }
            yield return new WaitForSeconds(1.5f);
            if (sync != hudSync || PlayerData.instance == null) yield break;
            int expect = PlayerData.instance.CurrentMaxHealth;
            var states = new SortedDictionary<string, int>();
            int hidden = 0, total = 0;
            foreach (var fsm in MaskFsms())
            {
                if (fsm == null) continue;
                total++;
                string s = fsm.Fsm.ActiveStateName ?? "?";
                int n; states.TryGetValue(s, out n); states[s] = n + 1;
                if (s == "Inactive") hidden++;
            }
            var parts = new List<string>();
            foreach (var kv in states) parts.Add(kv.Key + " x" + kv.Value);
            string text = "Binds: masks on screen (" + why + "): " + (total - hidden) + " shown, " + expect + " expected, " + total + " mask objects, "
                + nudged + " nudged; states: " + string.Join(", ", parts);
            if (total - hidden == expect) Logger.LogInfo(text); else Logger.LogWarning(text);
        }

        // Один раз пишем в лог, что именно маска сверяет в состоянии «Check Max HP»: по этому видно, какое число масок
        // она читает из памяти игры (нужно для привязок на всю игру)
        void LogMaskCheck(PlayMakerFSM fsm)
        {
            try
            {
                foreach (var name in new[] { "Check Max HP", "Appear?" })
                {
                    var st = fsm.Fsm.GetState(name);
                    if (st == null) { Logger.LogInfo("Binds: mask FSM has no state '" + name + "'"); continue; }
                    var acts = new List<string>();
                    foreach (var a in st.Actions)
                    {
                        var fields = new List<string>();
                        foreach (var f in a.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
                        {
                            object v = f.GetValue(a);
                            if (v == null) continue;
                            var val = v.GetType().GetProperty("Value");
                            var nm = v.GetType().GetProperty("Name");
                            string shown = v is string || v.GetType().IsPrimitive || v.GetType().IsEnum ? v.ToString()
                                : val != null ? Convert.ToString(val.GetValue(v, null)) + (nm != null && !string.IsNullOrEmpty(nm.GetValue(v, null) as string) ? " ($" + nm.GetValue(v, null) + ")" : "")
                                : nm != null ? Convert.ToString(nm.GetValue(v, null)) : null;
                            if (shown != null) fields.Add(f.Name + "=" + shown);
                        }
                        acts.Add(a.GetType().Name + "(" + string.Join("; ", fields) + ")");
                    }
                    Logger.LogInfo("Binds: mask FSM state '" + name + "': " + string.Join(" | ", acts));
                }
            }
            catch (Exception e) { Logger.LogWarning("Binds: mask FSM could not be described: " + e.Message); }
        }

        // ---------- значки привязок ----------
        // Окно привязок с 0.0.9 общее со снаряжением (Gear.cs и файлы Loadout*). Здесь остались значки включённых
        // привязок в углу экрана и загрузка своих картинок для них.
        Texture2D[] bindIcons;
        bool bindIconsTried;
        GUIStyle bindName;

        // Значки лежат рядом с DLL в папке icons (bind_needle.png и т. д.). Нет файла: вместо значка будет название.
        void LoadBindIcons()
        {
            bindIconsTried = true;
            bindIcons = new Texture2D[BindCount];
            string dir = Path.Combine(Path.GetDirectoryName(Info.Location), "icons");
            MethodInfo load = null;
            var conv = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule");
            if (conv != null) load = conv.GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]) });
            int found = 0;
            for (int i = 0; i < BindCount; i++)
            {
                string path = Path.Combine(dir, BindIconFiles[i]);
                if (load == null || !File.Exists(path)) continue;
                try
                {
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if ((bool)load.Invoke(null, new object[] { tex, File.ReadAllBytes(path) })) { tex.filterMode = FilterMode.Bilinear; bindIcons[i] = tex; found++; }
                }
                catch (Exception e) { Logger.LogWarning("Binds: icon " + BindIconFiles[i] + " was not loaded: " + e.Message); }
            }
            // В архиве папки icons нет, и вместо значков были названия: недостающие берём из картинок внутри DLL (те же, что в окне двери)
            int inside = 0;
            for (int i = 0; i < BindCount; i++)
            {
                if (bindIcons[i] != null) continue;
                LoadWinArt();
                bindIcons[i] = Win(BindArt[i] + "_on");
                if (bindIcons[i] != null) inside++;
            }
            Logger.LogInfo("Binds: icons from the mod itself: " + inside);
            Logger.LogInfo("Binds: icons loaded: " + found + " of " + BindCount + " from " + dir + (load == null ? " (the game's image loader was not found)" : ""));
        }

        static readonly Color Brass = new Color(0.82f, 0.66f, 0.33f);

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Frame(Rect r, Color c, float w)
        {
            Fill(new Rect(r.x, r.y, r.width, w), c);
            Fill(new Rect(r.x, r.yMax - w, r.width, w), c);
            Fill(new Rect(r.x, r.y, w, r.height), c);
            Fill(new Rect(r.xMax - w, r.y, w, r.height), c);
        }

        // Рисуется из OnGUI: окно привязок, а вне его маленькие значки включённых привязок в углу экрана
        // Включённые привязки: ряд значков слева внизу, чтобы набор был виден всегда (привязки действуют во всей игре)
        void DrawBinds()
        {
            if (!AnyBind() || HeroController.SilentInstance == null) return;
            var gmNow = GameManager.SilentInstance;
            if (gmNow == null || (gmNow.GameState != GlobalEnums.GameState.PLAYING && gmNow.GameState != GlobalEnums.GameState.PAUSED
                && !inRoom && currentFight == null)) return;
            if (!bindIconsTried) LoadBindIcons();
            float k = Screen.height / 1080f;
            if (bindName == null) bindName = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            float s = 56f * k, x = 24f * k, y = Screen.height - s - 24f * k;
            var old = GUI.color;
            for (int i = 0; i < BindCount; i++)
            {
                if (!BindOn(i)) continue;
                var r = new Rect(x, y, s, s);
                GUI.color = new Color(1f, 1f, 1f, 0.9f);
                if (bindIcons[i] != null) GUI.DrawTexture(r, bindIcons[i], ScaleMode.ScaleToFit, true);
                else
                {
                    Fill(r, new Color(0f, 0f, 0f, 0.6f)); Frame(r, Brass, 2f * k);
                    bindName.fontSize = Mathf.RoundToInt(13 * k); bindName.normal.textColor = Brass;
                    GUI.Label(r, Loadout.L.T(BindNames[i], BindKeys[i]), bindName);
                }
                x += s + 8f * k;
            }
            GUI.color = old;
        }

        internal static KeyCode WindowKey { get { return self != null && self.keyBinds != null ? self.keyBinds.Value : KeyCode.None; } }

        static string KeyName(KeyCode key)
        {
            if (key == KeyCode.RightBracket) return "]";
            if (key == KeyCode.LeftBracket) return "[";
            return key.ToString();
        }
    }
}
