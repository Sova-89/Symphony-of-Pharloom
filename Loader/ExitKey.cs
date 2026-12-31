// ============================================================================
//  ExitKey.cs: клавиши входа в мод и выхода из него.
//  Вход: [Keys] EnterAtrium (F6), работает только вне мода.
//  Выход: [Keys] Exit (тоже F6): из Атриума, Зала, комнаты отдыха, боя и симфонии. [Keys] ExitSymphonyOn = false выключает её в боях
//  у статуй и в симфонии (случайное нажатие); из залов мода и из забега Encore она выводит всегда.
//  В игре: окно снаряжения, страница «Выход». Какие клавиши назначить нельзя: ExitKeyRefused, вид страницы: DrawExit.
//  Окно снаряжения: [Keys] Window (B).
//  Раньше вход и выход были на «[» (Atrium, ExitSymphony), потом выход на B (Leave), окно на «]» (Binds).
//  Прежние клавиши по умолчанию меняются на новые, выбранные игроком переносятся как есть.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const KeyCode EnterDefault = KeyCode.F6, LeaveDefault = KeyCode.F6, WindowDefault = KeyCode.B;
        const KeyCode OldKey = KeyCode.LeftBracket, OldLeave = KeyCode.B, OldWindow = KeyCode.RightBracket;
        const string GopGuid = "bepinex.plugin.test";   // Gods of Pharloom

        ConfigEntry<KeyCode> keyExit;
        ConfigEntry<bool> cfgExitOn;

        void InitKeysConfig()
        {
            // старые настройки читаем один раз: Remove убирает их из файла
            var oldEnter = Config.Bind("Keys", "Atrium", OldKey, "");
            var oldLeave = Config.Bind("Keys", "ExitSymphony", oldEnter.Value, "");
            var midLeave = Config.Bind("Keys", "Leave", MovedKey(oldLeave.Value, OldKey, OldLeave), "");
            var oldWindow = Config.Bind("Keys", "Binds", OldWindow, "");
            KeyCode enter = MovedKey(oldEnter.Value, OldKey, EnterDefault), leave = MovedKey(midLeave.Value, OldLeave, LeaveDefault);
            foreach (var old in new[] { oldEnter, oldLeave, midLeave, oldWindow }) Config.Remove(old.Definition);
            keyAtrium = Config.Bind("Keys", "EnterAtrium", EnterDefault,
                "Клавиша входа в Атриум из любого места. Key that takes you to the Atrium from anywhere");
            keyExit = Config.Bind("Keys", "Exit", LeaveDefault,
                "Клавиша выхода: из Атриума, из боя у статуи и из симфонии. Меняется и в игре: окно снаряжения, страница «Выход». "
                + "Key that leaves the Atrium, a statue fight or a symphony. Can be changed in the game: gear window, page Exit");
            if (enter != EnterDefault) keyAtrium.Value = enter;
            if (leave != LeaveDefault) keyExit.Value = leave;
            keyBinds = Config.Bind("Keys", "Window", WindowDefault,
                "Окно снаряжения и вериг: открыть и закрыть. Работает везде в игре, кроме боёв мода. "
                + "Opens and closes the gear and bindings window, anywhere except in fights of the mod");
            KeyCode window = MovedWindow(oldWindow.Value, keyAtrium.Value, keyExit.Value);
            if (window != WindowDefault) keyBinds.Value = window;
            cfgExitOn = Config.Bind("Keys", "ExitSymphonyOn", true,
                "Работает ли клавиша выхода в бою у статуи и в симфонии. false: случайно нажать её нельзя. "
                + "Whether the leave key works in a statue fight and in a symphony");
        }

        /// Прежняя клавиша по умолчанию меняется на новую, выбранная игроком остаётся
        internal static KeyCode MovedKey(KeyCode old, KeyCode was, KeyCode now) { return old == was ? now : old; }

        /// То же для окна. Новая клавиша окна уже занята входом или выходом игрока: окно остаётся на прежней
        internal static KeyCode MovedWindow(KeyCode old, KeyCode enter, KeyCode exit)
        {
            var now = MovedKey(old, OldWindow, WindowDefault);
            return now == enter || now == exit ? OldWindow : now;
        }

        /// Нажата ли в этом кадре клавиша мода: снаружи вход, внутри выход.
        bool LeaveKeyDown()
        {
            KeyCode key = LeaveKeyNow();
            return key != KeyCode.None && Input.GetKeyDown(key) && !EncoreWindowOpen();
        }

        KeyCode LeaveKeyNow()
        {
            bool fight = seq != null || currentFight != null;
            return LeaveKey(inRoom || fight, fight && !RunByOther, cfgExitOn.Value, keyExit.Value, keyAtrium.Value);
        }

        /// Чистая функция, её проверяет стенд. None: выхода клавишей сейчас нет.
        internal static KeyCode LeaveKey(bool inMod, bool ownFight, bool exitOn, KeyCode exit, KeyCode enter)
        {
            if (!inMod) return enter;
            return ownFight && !exitOn ? KeyCode.None : exit;
        }

        // В окне Encore вводят названия: буква из названия не должна выводить из Зала
        static MethodInfo encoreHolds;
        static bool encoreSought;
        static bool EncoreWindowOpen()
        {
            try
            {
                if (!encoreSought)
                {
                    encoreSought = true;
                    PluginInfoFind("sova.encore", out var encore);
                    var guard = encore == null ? null : encore.GetType().Assembly.GetType("Encore.EscapeGuard");
                    encoreHolds = guard == null ? null : guard.GetMethod("Holds", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                }
                return encoreHolds != null && (bool)encoreHolds.Invoke(null, null);
            }
            catch (Exception) { return false; }
        }

        static bool PluginInfoFind(string guid, out BepInEx.BaseUnityPlugin plugin)
        {
            BepInEx.PluginInfo info;
            plugin = Chainloader.PluginInfos.TryGetValue(guid, out info) ? info.Instance : null;
            return plugin != null;
        }

        /// У Gods of Pharloom вход в свой Атриум тоже на F6. Оба мода разом начали бы переход в разные комнаты: уступаем и говорим почему.
        bool GopTakesKey(KeyCode key)
        {
            try
            {
                BepInEx.BaseUnityPlugin gop;
                if (!PluginInfoFind(GopGuid, out gop) || !gop.enabled) return false;
                foreach (var def in gop.Config.Keys)
                {
                    if (def.Key != "AtriumTeleport" || gop.Config[def].BoxedValue.ToString() != key.ToString()) continue;
                    Logger.LogWarning("Keys: Gods of Pharloom uses " + key + " too, Symphony does nothing");
                    Flash(Loadout.L.T("Эта же клавиша у Gods of Pharloom. Выключи его или смени клавишу", "Gods of Pharloom uses this key too. Turn it off or change the key"));
                    return true;
                }
            }
            catch (Exception e) { Logger.LogWarning("Keys: could not read the keys of Gods of Pharloom: " + e.Message); }
            return false;
        }

        // ---------- для окна снаряжения ----------
        internal static bool ExitOn
        {
            get { return self == null || self.cfgExitOn == null || self.cfgExitOn.Value; }
            set
            {
                if (self == null || self.cfgExitOn == null) return;
                self.cfgExitOn.Value = value;
                self.Logger.LogInfo("Exit key: " + (value ? "on" : "off"));
            }
        }

        internal static KeyCode ExitKey
        {
            get { return self != null && self.keyExit != null ? self.keyExit.Value : LeaveDefault; }
            set
            {
                if (self == null || self.keyExit == null) return;
                self.keyExit.Value = value;
                self.Logger.LogInfo("Exit key: " + value);
            }
        }

        internal static string ExitKeyName { get { return KeyName(ExitKey); } }

        /// Клавиши, которые кнопкой выхода не назначить: ими нажимают плитки окна, Escape открывает паузу игры,
        /// клавиша окна снаряжения занята им самим. Кнопки «такого-то геймпада» повторяют общие JoystickButton.
        internal static bool ExitKeyRefused(KeyCode key, KeyCode window)
        {
            return key == KeyCode.None || key == KeyCode.Mouse0 || key == KeyCode.Mouse1 || key == KeyCode.Escape
                || key == window || key >= KeyCode.Joystick1Button0;
        }
    }
}

namespace SymphonyLoader.Loadout
{
    // Страница «Выход» в окне снаряжения
    internal sealed partial class Window
    {
        const int ExitSwitch = 0, ExitChoose = 1;
        const float ExitW = 620f, ExitH = 120f;

        static KeyCode[] allKeys;
        bool catching;      // ждём, какую клавишу игрок назначит
        int caughtAt = -10; // кадр, когда назначил: игра может увидеть то же нажатие кадром позже (прыжок снова нажал бы плитку)

        bool CatchBusy { get { return catching || Time.frameCount - caughtAt <= 2; } }

        /// Каждый кадр, пока ждём клавишу. Остальной ввод окна в это время не читается.
        void CatchKey()
        {
            if (!catching) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { catching = false; caughtAt = Time.frameCount; return; }
            if (allKeys == null) allKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));
            foreach (KeyCode key in allKeys)
            {
                if (Plugin.ExitKeyRefused(key, Host.WindowKey) || !Input.GetKeyDown(key)) continue;
                Host.ExitKey = key;
                catching = false;
                caughtAt = Time.frameCount;
                return;
            }
        }

        void DrawExit()
        {
            float dy = RY(262f), dh = (940f - 262f) * RefK;
            Divider(DivX2, dy, dh);
            float x = (90f + DivX2 - ExitW) / 2f, y = dy + dh / 2f - ExitH - 20f;

            if (ExitRow(x, y, ExitSwitch, L.T("Выход из боя кнопкой", "Leave a fight with a key"),
                        Host.ExitOn ? L.T("Включён", "On") : L.T("Выключен", "Off"), true))
            {
                catching = false;
                Host.ExitOn = !Host.ExitOn;
            }
            if (ExitRow(x, y + ExitH + 40f, ExitChoose, L.T("Кнопка", "Key"),
                        catching ? L.T("Нажми новую кнопку…", "Press a new key…") : Host.ExitKeyName, Host.ExitOn))
                catching = true;
        }

        bool ExitRow(float x, float y, int index, string name, string value, bool bright)
        {
            bool hit = TextTile(R(x, y, ExitW, ExitH), "", Theme.PaneName, bright, KindExit, index);
            Tint(bright ? 1f : 0.5f);
            GUI.Label(R(x, y + 14f, ExitW, 44f), name, Theme.PaneTitle);
            Tint(bright ? 0.85f : 0.45f);
            GUI.Label(R(x, y + 66f, ExitW, 36f), value, Theme.SmallCenter);
            Tint(1f);
            return hit;
        }

        void DrawExitInfo()
        {
            string title = L.T("Выход", "Exit"), text;
            if (catching)
            {
                title = L.T("Новая кнопка", "New key");
                text = L.T("Нажми кнопку, которой будешь выходить. Лучше подальше от прыжка и удара.",
                           "Press the key you want to leave with. Better far from jump and attack.") + Save + L.T("Esc: оставить прежнюю.", "Esc: keep the old one.");
            }
            else if (selKind == KindExit && selIndex == ExitChoose)
            {
                title = L.T("Кнопка", "Key");
                text = L.T("Сейчас: ", "Now: ") + Host.ExitKeyName + "." + Save
                     + L.T("Нажми сюда, а потом на новую кнопку. Она выводит из Атриума, из боя у статуи и из симфонии.",
                           "Click here, then press a new key. It leaves the Atrium, a statue fight or a symphony.");
            }
            else
                text = Host.ExitOn
                    ? L.T("В бою кнопка ", "In a fight the key ") + Host.ExitKeyName
                      + L.T(" сразу уводит в Зал, а в симфонии заканчивает забег. Если боишься нажать случайно, выключи.", " takes you back to the Hall at once, and in a symphony it ends the run. Turn it off if you are afraid of a misclick.")
                    : L.T("Кнопка не работает ни в боях у статуй, ни в симфонии: случайно не выйдешь. Уйти раньше можно через паузу, выходом в главное меню.",
                          "The key does nothing in statue fights and symphonies, so no misclicks. To leave early, pause and quit to the main menu.");
            GUI.Label(R(InfoX, RY(285f) - 20f, InfoW, 44f), title, Theme.PaneTitle);
            GUI.Label(R(InfoX + 6f, RY(342f) - 17f, InfoW - 12f, 420f), text, Theme.PaneText);
        }
    }
}
