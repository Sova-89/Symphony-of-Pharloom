// Fights.cs: бой в настоящей комнате босса. Общее для всех боссов: свежая арена, здоровье, победа,
// поражение без настоящей смерти, выход клавишей и возврат в Зал.
// Запуск и ход боя как в Gods of Pharloom: правки FSM боссов из словаря Machines и из GopPort.cs, правила комнат в Rooms.cs.
// Работают, только пока идёт наш бой: currentFight != null и мы в сцене этого боя.
using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Reflection;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const string ReturnGate = "gh_return_entry";
        string returnScene;     // настоящая комната, где нажали клавишу входа: сюда вернёмся после боя
        bool returning;         // идёт возвращение в Зал
        Fight returnFight;      // из какого боя возвращаемся (чтобы встать у его статуи)

        static bool leaving;                // уже уходим из боя (победа или поражение)
        static int fightSceneHandle = -1;   // номер нашей копии сцены боя
        static readonly List<HealthManager> bossHms = new List<HealthManager>();   // здоровье босса (или двух): по нему видим победу
        static bool bossSeenAlive;       // босс был жив
        static bool bossWon;             // победа уже замечена
        static float deadSince = -1f;    // с какого момента у босса нет здоровья
        static bool safeAfterWin;        // мод уже уводит героя после победы: он неуязвим
        static int winTicket;            // меняется с концом боя: пауза перед уходом из прошлого боя больше не действует
        static float deathShownAt = -1f; // когда сценарий смерти босса дошёл до финала (взрыв, падение); -1: ещё нет
        static float deathShownWait;     // сколько после финала ещё ждать перед уходом
        static bool wonFlashed;          // смерть босса уже отмечена в логе, ждём конец сценария смерти
        const float DeathTimeout = 12f;  // запасной выход, если сценарий смерти до финала не дошёл
        static Fight namesFor;           // для какого боя разобраны имена
        static string[] bossNames = new string[0];

        static BepInEx.Configuration.ConfigEntry<string> cfgNoGopFor;
        static BepInEx.Configuration.ConfigEntry<float> cfgLeaveDelay;
        // Сколько секунд после победы ждём перед уходом в Зал
        static float LeaveDelay { get { return cfgLeaveDelay == null ? 0.5f : Mathf.Clamp(cfgLeaveDelay.Value, 0f, 5f); } }
        static BepInEx.Configuration.ConfigEntry<bool> cfgKeepArmor;
        static bool KeepArmor { get { return cfgKeepArmor != null && cfgKeepArmor.Value; } }
        // Отметки времени возврата (настоящие секунды): решили уходить, начали переход, комната загрузилась, герой на месте, Зал загружен
        static float tLeave, tGo, tRoom, tHall;

        // Бой из списка [Fights] NoGopFor идёт без правок FSM из GoP (только правила комнат и свои правки)
        static bool GopOff(string fight)
        {
            if (cfgNoGopFor == null || fight == null || cfgNoGopFor.Value.Length == 0) return false;
            foreach (var n in cfgNoGopFor.Value.Split('|'))
                if (string.Equals(n.Trim(), fight, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        void InitFights()
        {
            cfgNoGopFor = Config.Bind("Fights", "NoGopFor", "",
                "Названия боёв через |, у которых выключены правки запуска из Gods of Pharloom (бой идёт как в 0.3.1). "
                + "На случай, если после 0.4.1 сломался босс из тех, что раньше работали. Пример: Bell Beast|Voltvyrm");
            // Ключ называется LeaveWait, а не LeaveDelay: в 0.4.0 была настройка LeaveDelay со значением 3,
            // BepInEx хранит старые значения в файле и отдал бы эти 3 секунды новой настройке с тем же именем.
            cfgLeaveDelay = Config.Bind("Fights", "LeaveWait", 0.5f,
                "Сколько секунд ждать перед уходом в Зал (от 0 до 5). Отсчёт идёт от победы, а у боссов со своим сценарием смерти "
                + "(взрыв, падение) от его конца. Правки из GoP сами ждут 1.6 с падения босса до сигнала победы, это время сюда не входит.");
            // Ключ DeathFlash, а не DeathAnimation: у старого ключа (0.0.54) в файле настроек осталось 0,5, а BepInEx отдаёт старые значения.
            cfgDeathFlash = Config.Bind("Fights", "DeathFlash", DeathFlashWait,
                "Сколько секунд показывать вспышку смерти Хорнет при поражении в бою, потом сразу чёрный экран и возврат (от 0 до 2.5). "
                + "0.2 — как в Gods of Pharloom; 0 — чёрный экран сразу; 2.5 — вся анимация смерти из игры");
            cfgKeepArmor = Config.Bind("Fights", "KeepArmor", false,
                "Броня врагов: у каждого врага в игре свои множители урона под уровень иглы и набора инструментов. "
                + "false (по умолчанию): в боях мода они не действуют, урон проходит как есть, так же сделано в Gods of Pharloom. "
                + "true: множители действуют, как в обычной игре.");
            var h = new Harmony("sova.symphony.fights");
            h.Patch(AccessTools.Method(typeof(PlayMakerFSM), "Awake"),
                postfix: new HarmonyMethod(typeof(Plugin), nameof(FsmAwake)));
            var scaling = AccessTools.Method(typeof(HealthManager), "ApplyDamageScaling");
            if (scaling != null) h.Patch(scaling, prefix: new HarmonyMethod(typeof(Plugin), nameof(NoArmorPrefix)));
            else Logger.LogWarning("Fights: HealthManager.ApplyDamageScaling not found, enemies keep their armor");
            int guarded = 0;
            foreach (var m in typeof(AchievementHandler).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (Array.IndexOf(AchievementMethods, m.Name) < 0 || m.IsAbstract) continue;
                try { h.Patch(m, prefix: new HarmonyMethod(typeof(Plugin), nameof(NoAchievementPrefix))); guarded++; }
                catch (Exception e) { Logger.LogError("Session: could not guard AchievementHandler." + m.Name + ": " + e.Message); }
            }
            if (guarded < AchievementMethods.Length)
                Logger.LogWarning("Session: only " + guarded + " of " + AchievementMethods.Length + " achievement entry points are guarded, a boss's death may give an achievement");
            InitAfterDeath();   // урон после смерти босса, предметы, название места (AfterDeath.cs)
            InitRooms();   // правила комнат: «свежая арена», догрузка арен и т. п. (Rooms.cs)
            h.Patch(AccessTools.Method(typeof(HeroController), "Die"),
                prefix: new HarmonyMethod(typeof(Plugin), nameof(DiePrefix)));


            // запоминаем, какая именно копия сцены боя наша (входя в ту же комнату, игра на миг держит две копии с одним именем)
            SceneManager.sceneLoaded += (s, m) =>
            {
                if (currentFight != null && s.name == currentFight.Scene) fightSceneHandle = s.handle;
                if (s.name == "Menu_Title") { EndSession("main menu"); MenuReset(); resumeCheckPending = true; }
            };
            // наша копия комнаты боя выгрузилась: бой закончился, наши правки больше не нужны
            SceneManager.sceneUnloaded += s =>
            {
                if (currentFight == null || s.handle != fightSceneHandle) return;
                // Мы сами уходим через ReturnToHall (там бой уже сброшен). Сюда попадаем, только если игрок
                // вышел из комнаты босса своими ногами: тогда мод отпускает его и возвращает сейв.
                Logger.LogInfo("Fight: scene " + s.name + " unloaded without us, the player walked out");
                ClearFight();
                StartCoroutine(WalkedOut());
            };
        }

        // Для перенесённых правок (GopShim.cs): какой бой идёт, уходим ли уже из него, куда писать в лог
        internal static string CurrentFightName { get { return self != null && self.currentFight != null ? self.currentFight.Name : null; } }
        internal static bool IsLeaving { get { return leaving; } }
        static BepInEx.Logging.ManualLogSource logSource;      // лог плагина для перенесённых правок (ставится в Awake)
        internal static BepInEx.Logging.ManualLogSource LogSource { get { return logSource; } }

        // Бой закончен: правки боссов больше не трогают комнаты, флаги сброшены
        void ClearFight()
        {
            winTicket++;
            currentFight = null;
            SafeAfterWin(false);
            bossHms.Clear(); bossSeenAlive = false; bossWon = false; deadSince = -1f; roomRuleLogs = 0;
            deathShownAt = -1f; wonFlashed = false; partnerState = null;
            musicFree = false;   // 0.6.3: признак оставался до следующего боя, и мод снимал отсрочку музыки у комнаты под Залом
            leaving = false; fightSceneHandle = -1;
        }

        // Комната боя или её дополнительная сцена (у части боссов арена лежит в отдельной сцене «<комната>_boss…»)
        static bool IsFightSceneName(string n)
        {
            if (self == null || self.currentFight == null || n == null) return false;
            var s = self.currentFight.Scene;
            return n == s || n.StartsWith(s + "_");
        }

        static bool IsBossName(string n)
        {
            var f = self.currentFight;
            if (namesFor != f)
            {
                namesFor = f;
                bossNames = string.IsNullOrEmpty(f.Boss) ? new string[0] : f.Boss.Split('|');
            }
            return Array.IndexOf(bossNames, n) >= 0;
        }

        // Вызывается игрой после Awake у КАЖДОГО PlayMakerFSM; нас интересуют только боссы нашего боя
        // Броня врагов. HealthManager.ApplyDamageScaling умножает урон удара на множитель врага (damageScaling:
        // Level1Mult..Level5Mult, по уровню иглы или набора инструментов). В бою мода удар проходит без множителя.
        // Так же сделано в GoP (HealthManagerApplyDamageScaling_Prefix), иначе бои не сравнить с пантеонами GoP.
        // Вне боя мода игра не меняется.
        public static bool NoArmorPrefix(HitInstance hitInstance, ref HitInstance __result)
        {
            // Вызывается на каждый удар, поэтому проверка self обычная (ссылка), без обращения к движку
            var p = self;
            if ((object)p == null || p.currentFight == null || KeepArmor) return true;
            __result = hitInstance;
            return false;
        }

        // Множители брони босса для лога: что именно отключено в этом бою
        static string ArmorOf(HealthManager hm)
        {
            try
            {
                const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
                var field = typeof(HealthManager).GetField("damageScaling", any);
                var cfg = field == null ? null : field.GetValue(hm);
                if (cfg == null) return "unknown";
                var parts = new string[5];
                for (int i = 0; i < 5; i++)
                {
                    var mult = cfg.GetType().GetField("Level" + (i + 1) + "Mult", any);
                    parts[i] = mult == null ? "?" : ((float)mult.GetValue(cfg)).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
                }
                return string.Join(" / ", parts);
            }
            catch (Exception e) { return "unknown (" + e.Message + ")"; }
        }

        public static void FsmAwake(PlayMakerFSM __instance)
        {
            if (self == null || self.currentFight == null) return;
            var go = __instance.gameObject;
            if (!IsFightSceneName(go.scene.name)) return;
            if (IsBossName(go.name)) TrackBoss(go);
            string key = self.currentFight.Name + "|" + go.name + "|" + __instance.FsmName;
            if (!Machines.TryGetValue(key, out var patch))
            {
                // правки, перенесённые из GoP (GopPort.cs)
                if (GopOff(self.currentFight.Name)) return;
                if (!Gop.Table.TryGetValue(key, out var ported)) return;
                patch = f => ported(f.Fsm);
            }
            try
            {
                patch(__instance);
                RunHealth(self.currentFight.Name, __instance);   // здоровье, которое поставил другой мод (EncoreLink.cs)
                self.Logger.LogInfo("Fight: changed '" + __instance.FsmName + "' on '" + go.name + "'");
            }
            catch (Exception e)
            {
                self.Logger.LogError("Fight: change of '" + __instance.FsmName + "' on '" + go.name + "' failed: " + e);
            }
        }

        // Общее для всех боссов: запоминаем здоровье босса (по нему ловим победу) и ставим своё из таблицы боёв
        static void TrackBoss(GameObject go)
        {
            var hm = go.GetComponent<HealthManager>();
            if (hm == null || bossHms.Contains(hm)) return;
            bossHms.Add(hm);
            int was = hm.hp;
            if (self.currentFight.Hp > 0 && bossNames.Length == 1) hm.hp = self.currentFight.Hp;
            if (hm.hp > 0) bossSeenAlive = true;
            bossWon = false; deadSince = -1f; deathShownAt = -1f; wonFlashed = false;
            self.Logger.LogInfo("Fight: boss '" + go.name + "' found, hp " + hm.hp + (hm.hp != was ? " (was " + was + ")" : "")
                + "; armor by needle level " + ArmorOf(hm) + (KeepArmor ? " (on, as in the game)" : " (off in this fight)"));
        }

        // ---------- Моховая мать ----------
        static void PatchMossMother(PlayMakerFSM f)
        {
            var fsm = f.Fsm;
            var init = fsm.GetState("Init");
            var ready = fsm.GetState("Return Ready");
            if (init == null || ready == null) throw new InvalidOperationException("states Init / Return Ready not found");

            // 1. Босс не засыпает (Dormant), а сразу ждёт начала боя (Return Ready)
            bool redirected = false;
            foreach (var t in init.Transitions)
            {
                if (t.ToState != "Dormant") continue;
                t.ToState = ready.Name;
                t.ToFsmState = ready;
                redirected = true;
            }
            if (!redirected) self.Logger.LogWarning("Fight: Init has no way to Dormant, left as it is");

            // 2. Убираем паузы перед выходом босса
            SetWait(fsm.GetState("Roar"), 6, 0.01f);
            SetWait(fsm.GetState("Return Antic"), 0, 0f);
            SetWait(fsm.GetState("Return Pause"), 0, 0f);

            // 3. Когда босс дошёл до Return Ready, создаём «зону старта»: герой в ней = бой начался
            Append(ready, new FsmCall { Run = () => CreateStartTrigger(f) });
        }

        static void CreateStartTrigger(PlayMakerFSM f)
        {
            var bossGo = f.gameObject;
            var battle = bossGo.GetComponentInParent<BattleScene>(true);
            if (battle == null) { self.Logger.LogWarning("Fight: the boss has no battle scene above it"); return; }
            battle.battleStartPause = 0f;

            var go = new GameObject("SYM_FightStart");
            SceneManager.MoveGameObjectToScene(go, bossGo.scene);
            go.layer = 13; // HERO_DETECTOR: так игра замечает героя
            var bp = bossGo.transform.position;
            go.transform.position = new Vector3(bp.x, 13f, bp.z);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(25f, 18f);
            go.AddComponent<StartTrigger>().Run = () =>
            {
                self.Logger.LogInfo("Fight: the hero is near, the battle starts");
                battle.StartBattle();
            };
        }

        // Победа: все боссы из таблицы найдены, были живы, и уже секунду ни у одного нет здоровья.
        // Уход: у боёв со сценарием смерти (DeathScripted) после его финала, у остальных сразу.
        void CheckFightWon()
        {
            if (currentFight == null || bossWon || leaving || !bossSeenAlive) return;
            if (bossHms.Count < bossNames.Length) return;
            bool alive = false;
            bool real = DiesForReal.Contains(currentFight.Name);   // босс живёт и при hp <= 0, пока игра не объявит его мёртвым
            foreach (var hm in bossHms)
                if (hm != null && (real ? !hm.GetIsDead() : hm.hp > 0)) { alive = true; break; }
            // финал сценария смерти сильнее счётчика здоровья: раз он сыгран, босс мёртв
            if (alive && deathShownAt < 0f)
            {
                deadSince = -1f;
                if (!PartnerNeverCame()) return;
                Logger.LogWarning("Fight: one boss is dead and the other never joined, leaving anyway" + BossStatesNote());
                bossWon = true;
                StartCoroutine(WinAfterPause(currentFight));
                return;
            }
            if (deadSince < 0f) { deadSince = Time.time; return; }
            float dead = Time.time - deadSince;
            bool scripted = DeathScripted.Contains(currentFight.Name);
            if (scripted && dead >= 1f && !wonFlashed)
            {
                wonFlashed = true;
                Logger.LogInfo("Fight: the boss is dead (" + currentFight.Name + "), waiting for its death to play out");
            }
            int go = LeaveDecision(Gop.Signals.Contains(currentFight.Name) && !GopOff(currentFight.Name), scripted, dead,
                deathShownAt < 0f ? -1f : Time.time - deathShownAt, deathShownWait);
            if (go == 0 && DiesInWater(dead)) go = 1;
            if (go == 0) return;
            if (go == 2) Logger.LogWarning("Fight: the death of " + currentFight.Name + " did not reach its end in " + DeathTimeout + " s, leaving anyway" + BossStatesNote());
            bossWon = true;
            if (wonFlashed) Logger.LogInfo("Fight: the death has played out, leaving (" + currentFight.Name + ")");
            else Logger.LogInfo("Fight: the boss is dead (" + currentFight.Name + ")");
            StartCoroutine(WinAfterPause(currentFight));
        }

        // Пара боссов, один мёртв. Второй в бою меняет состояния каждые пару секунд; если он PartnerWait секунд подряд
        // стоит в одном и том же, он не вышел (первого убили раньше, чем он его позвал). Тогда уходим, иначе бой не кончится.
        const float PartnerWait = 20f;
        static string partnerState;
        static float partnerSince;

        bool PartnerNeverCame()
        {
            if (bossNames.Length < 2) return false;
            bool oneDead = false; string now = "";
            foreach (var hm in bossHms)
            {
                if (hm == null || hm.hp <= 0) { oneDead = true; continue; }
                foreach (var f in hm.GetComponents<PlayMakerFSM>()) now += f.FsmName + ":" + f.ActiveStateName + ";";
            }
            return StoodStill(oneDead ? now : null, Time.time);
        }

        // state: null, пока живы оба
        internal static bool StoodStill(string state, float now)
        {
            if (state == null || state != partnerState) { partnerState = state; partnerSince = now; return false; }
            return now - partnerSince >= PartnerWait;
        }

        // Мод уже уводит героя из боя: ударить его больше нельзя (AfterDeath.cs). До этого, пока босс доигрывает смерть,
        // всё ранит как обычно: лава, шипы, взрыв Судьи. До 0.0.93 урон выключался сразу, как у босса кончалось здоровье,
        // и через pd.isInvincible, а с ним игра не пускает героя в воду (SurfaceWaterRegion): он уходил на дно.
        void SafeAfterWin(bool on)
        {
            safeAfterWin = on;
        }

        // В каком состоянии застряли машины босса (для лога, когда смерть не доиграла)
        string BossStatesNote()
        {
            try
            {
                var parts = new List<string>();
                foreach (var hm in bossHms)
                {
                    if (hm == null) continue;
                    foreach (var f in hm.GetComponents<PlayMakerFSM>())
                        parts.Add(hm.name + "/" + f.FsmName + " in '" + f.ActiveStateName + "'");
                }
                return parts.Count == 0 ? "" : " (" + string.Join("; ", parts.ToArray()) + ")";
            }
            catch { return ""; }
        }

        // Пора ли уходить после смерти босса. dead: сколько секунд у босса нет здоровья.
        // shown: сколько секунд назад сценарий смерти дошёл до финала (-1: ещё не дошёл), shownWait: сколько после него ждать.
        // 0: ждать, 1: уходить, 2: уходить по запасному сроку (сценарий до финала не дошёл).
        internal static int LeaveDecision(bool signalFight, bool scripted, float dead, float shown, float shownWait)
        {
            // О победе сообщает сама правка босса (сигнал): ждём её, у босса может быть финальная сцена. Запасной выход: 15 секунд.
            if (signalFight) return dead < 15f ? 0 : 1;
            if (!scripted) return dead < 1f ? 0 : 1;
            if (dead < 1f) return 0;
            if (shown >= 0f) return shown < shownWait ? 0 : 1;
            return dead < DeathTimeout ? 0 : 2;
        }

        // Правка босса сообщает: сценарий смерти дошёл до финала (DeathEndsAt в BossPatches.cs)
        internal static void DeathShown(float wait)
        {
            var p = self;
            if ((object)p == null || p.currentFight == null || leaving || deathShownAt >= 0f) return;
            float now = GameTime();
            deathShownAt = now;
            deathShownWait = wait;
            if (logSource != null)
                logSource.LogInfo("Fight: the death of " + p.currentFight.Name + " reached its end"
                    + (deadSince >= 0f ? ", " + (now - deadSince).ToString("0.0") + " s after its health ran out" : ""));
        }

        // Время игры отдельным методом: стенд без движка Unity не может даже собрать метод, где оно читается напрямую
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static float GameTime() { return Time.time; }

        // ---------- Музыка боя ----------
        // После входа в комнату игра столько секунд, сколько длится переход музыки комнаты (часто 8), откладывает
        // обновление музыки по меткам (MusicSnapshotMarker), а потом заново включает снимок музыки самой комнаты.
        // В игре герой за это время только доходит до арены. У нас бой начинается сразу, босс включает свою музыку,
        // и отложенное обновление глушит её через несколько секунд. Так было в 0.6.2 у Plasmidia: у Bay_Cave_10
        // снимок комнаты Silent, а метку музыки вступление выключает уже после нашего старта.
        // Поэтому, как только герой вошёл в комнату, отсрочку снимаем: обновление проходит сразу, до музыки босса.
        static FieldInfo musicHoldField;
        static bool musicHoldLooked, musicHoldLogged;
        static bool musicFree;   // герой вошёл в комнату боя: отсрочку пора снимать (ставит Arrive, сбрасывает ResetFightState)

        // Снимает отсрочку у менеджера звука. Возвращает, сколько секунд её оставалось (0: отсрочки не было).
        internal static double EndHold(object audioManager, double now)
        {
            if (audioManager == null) return 0;
            if (!musicHoldLooked)
            {
                musicHoldLooked = true;
                musicHoldField = audioManager.GetType().GetField("markerBlendUpdateBlockedMusic",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (musicHoldField == null || musicHoldField.FieldType != typeof(double))
                {
                    musicHoldField = null;
                    if (logSource != null) logSource.LogWarning("Music: the game's hold on music updates was not found, boss music may cut out a few seconds into a fight");
                }
            }
            if (musicHoldField == null) return 0;
            double left = (double)musicHoldField.GetValue(audioManager) - now;
            if (left <= 0) return 0;
            musicHoldField.SetValue(audioManager, 0.0);
            return left;
        }

        void EndMusicHold()
        {
            if (currentFight == null || !musicFree) return;
            var gm = GameManager.SilentInstance;
            if (gm == null) return;
            double left = EndHold(gm.AudioManager, Time.timeAsDouble);
            if (left <= 0 || musicHoldLogged) return;
            musicHoldLogged = true;
            Logger.LogInfo("Music: " + currentFight.Scene + " held back music updates for " + left.ToString("0.0")
                + " s more, the hold is ended so the room's music settles before the boss starts its own");
        }

        // ---------- Достижения ----------
        // Сценарии смерти боссов сами ставят достижения в очередь и выдают их (QueueAchievement, AwardQueuedAchievements).
        // Внутри мода (от входа в Атриум до выхода) игра их не выдаёт, не ставит в очередь и не двигает их счётчики.
        static readonly HashSet<string> achievementsHeld = new HashSet<string>();
        static readonly string[] AchievementMethods = { "AwardAchievementToPlayer", "QueueAchievement", "QueueAchievementProgress", "UpdateAchievementProgress" };

        public static bool NoAchievementPrefix(MethodBase __originalMethod, object[] __args)
        {
            if (!session) return true;
            string key = __args != null && __args.Length > 0 ? __args[0] as string : null;
            if (achievementsHeld.Add(key ?? "?") && logSource != null)
                logSource.LogInfo("Session: achievement '" + (key ?? "?") + "' is not given inside the mod");
            return false;
        }

        // Победа по сигналу от правки босса (у боссов без одной полоски здоровья и у тех, чью смерть ведёт сама правка)
        internal static void BossDeadSignal()
        {
            var p = self;
            if (p == null || p.currentFight == null || bossWon || leaving) return;
            // Прошлый босс мог прислать свою «смерть» уже после ухода, пока грузится следующая комната (Phantom -> Trobbio,
            // лог 0.0.84): победа доставалась боссу, с которым ещё не дрались. До прихода героя сигналы не принимаем.
            if (!heroArrived)
            {
                p.Logger.LogWarning("Fight: a boss death signal came before the hero arrived, ignored (" + p.currentFight.Name + ")");
                return;
            }
            bossWon = true;
            p.Logger.LogInfo("Fight: the boss is dead, signal from the boss (" + p.currentFight.Name + ")");
            p.StartCoroutine(p.WinAfterPause(p.currentFight));
        }

        // Пауза между смертью босса и уходом (настройка [Fights] LeaveWait). Пока она идёт, бой ещё не кончен: всё ранит,
        // и погибнуть можно (тогда это поражение). Неуязвимость, отметка победы и уход — только после неё.
        // Раньше неуязвимость включалась в начале паузы: удар сразу после смерти босса проходил, а чуть позже уже нет.
        IEnumerator WinAfterPause(Fight f)
        {
            int ticket = winTicket;
            if (LeaveDelay > 0f) yield return new WaitForSeconds(LeaveDelay);
            if (currentFight != f || leaving || ticket != winTicket) yield break;   // погибла или вышла за это время
            DifficultyWon();   // отметка сложности для этого слота сейва (Difficulty.cs)
            leaving = true;
            SafeAfterWin(true);
            yield return StartCoroutine(Run(LeaveAfterWin()));
        }

        IEnumerator WalkedOut()
        {
            // Выход в главное меню выглядит так же (комната выгрузилась). Тогда сейв не трогаем:
            // на диск ничего не записано, а в памяти игра его сейчас выбросит.
            float waited = 0f;
            while (true)
            {
                var gm = GameManager.SilentInstance;
                string active = SceneManager.GetActiveScene().name;
                if (gm == null || HeroController.SilentInstance == null || active == "Quit_To_Menu" || active == "Menu_Title")
                {
                    EndSession("quit to menu");
                    yield break;
                }
                if (!gm.IsInSceneTransition && gm.GameState == GlobalEnums.GameState.PLAYING) break;
                if (waited > 20f) break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (currentFight != null || returning || inRoom) yield break;   // за это время начался новый бой или возврат
            RestoreSnapshot("walked out of the boss room");
            EndSession("walked out of the boss room");
            Flash(Loadout.L.T("Ты вышел из комнаты босса. Мод отключился, сейв как до входа", "You left the boss room. The mod is off, the save is as it was before"));
        }

        // Комната боя загрузилась: готовим её и ждём героя
        void FightSceneReady(Scene scene)
        {
            var f = currentFight;
            if (f == null) return;
            if (SceneSetup.TryGetValue(f.Name, out var setup))
            {
                try { setup(scene); }
                catch (Exception e) { Logger.LogError("Fight: scene setup failed: " + e); }
            }
            StartCoroutine(Arrive(f));
        }

        // Герой прибыл: рассылаем сигнал старта (его ждут правленые боссы)
        IEnumerator Arrive(Fight f)
        {
            float waited = 0f;
            while (waited < 20f)
            {
                var gm = GameManager.SilentInstance;
                if (currentFight != f) yield break;
                if (gm != null && !gm.IsInSceneTransition && gm.GameState == GlobalEnums.GameState.PLAYING
                    && HeroController.SilentInstance != null) break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            // Герой в комнате: с этого кадра отсрочку музыки комнаты снимаем (EndMusicHold). До сигнала старта ещё 0,3 с,
            // за них игра проводит отложенное обновление музыки, и босс включает свою уже после него.
            musicFree = true;
            yield return new WaitForSeconds(0.3f);
            if (currentFight != f) yield break;
            ClearHazard("in the fight room");   // HazardLeft.cs
            KeepFliesEnd();   // CogFlies.cs
            if (Arrived.TryGetValue(f.Name, out var act))
            {
                try { act(); }
                catch (Exception e) { Logger.LogError("Fight: arrival step failed: " + e); }
            }
            if (CloseGatesFights.Contains(f.Name)) StartCoroutine(CloseArenaGates(f));
            FocusGiveBack(true);   // концентрация Охотницы из прошлого боя (FightFixes.cs)
            heroArrived = true;   // правки, которые ждут героя сами (WhenHeroArrived в BossPatches.cs)
            PlayMakerFSM.BroadcastEvent(StartEvent);
            Logger.LogInfo("Fight: the hero has arrived, start signal sent (" + f.Name + "); health " + PlayerData.instance.health);
            StartCoroutine(BossStatesLater(f));   // если босс не вышел, в логе видно, где он застрял (FightFixes.cs)
            StartCoroutine(CameraCheck(f));   // где камера и какая зона её держит (FightFixes.cs)
        }

        // После боя: вернуть интерфейс (комнаты-воспоминания его прячут) и снять с героя эффекты комнаты (личинки и т. п.)
        void AfterFightCleanup()
        {
            try
            {
                var hero = HeroController.instance;
                if (hero != null) AccessTools.Method(typeof(HeroController), "ClearEffectsLite")?.Invoke(hero, null);
                var cams = GameCameras.instance;
                if (cams != null) cams.HUDIn();
            }
            catch (Exception e) { Logger.LogError("Return: cleanup after the fight failed: " + e); }
        }

        // Выход из боя клавишей выхода
        void QuitFight()
        {
            if (leaving) return;
            var gm = GameManager.SilentInstance;
            if (gm == null || gm.IsInSceneTransition) { Flash(Loadout.L.T("Подожди, идёт переход", "Wait, a transition is in progress")); return; }
            leaving = true;
            Logger.LogInfo("Fight: left by key (" + currentFight.Name + "); " + TimeNote());
            StartCoroutine(Run(QuitAfterHazard()));   // HazardLeft.cs
        }

        // ---------- возвращение в Зал ----------
        // Поражение: смерти не было (её отменил DiePrefix), лечим героя и уходим в Зал
        IEnumerator LoseFight()
        {
            Logger.LogInfo("Fight: the hero lost, going back to the Hall");
            Runs.TellHeroDied();
            var hero = HeroController.instance;
            if (hero != null) hero.RelinquishControl();   // герой больше не слушается кнопок
            PlayerData.instance.isInvincible = true;      // и его нельзя ударить
            yield return StartCoroutine(WaitHold());      // стоп-кадр другого мода (EncoreLink.cs)
            // Как в GoP: вспышка удара 0,2 с, сразу чёрный экран, Зал появляется сразу в полную яркость (без затемнения и проявления).
            // Вспышка — это начало той же заготовки смерти из игры; показываем её [Fights] DeathFlash секунд и обрываем.
            float show = Mathf.Clamp(cfgDeathFlash != null ? cfgDeathFlash.Value : DeathFlashWait, 0f, 2.5f);
            if (show > 0.01f)
            {
                float wait = PlayDeathAnimation(hero);    // заготовка смерти из игры (её начало и есть вспышка)
                yield return new WaitForSecondsRealtime(Mathf.Min(wait, show));   // по настоящим часам: игра в этот миг может стоять
            }
            else
            {
                var rb = hero != null ? hero.GetComponent<Rigidbody2D>() : null;
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }
            Logger.LogInfo("Fight: death flash shown " + show.ToString("0.00") + " s, cutting to black; " + TimeNote());
            fade = 1f;                                    // экран гаснет сразу, без затемнения
            StartCoroutine(KeepTimeNormal());             // вспышка замедлила игру в 20 раз: снимаем, иначе вход в Зал растянется (FastEntry.cs)
            cutReturn = true;                             // и Зал появится сразу, без проявления
            EndDeathAnimation(hero);                      // в темноте: убираем анимацию, показываем героя
            if (hero != null) hero.MaxHealth();           // и лечим
            if (AskAgain(false))                          // другой мод просит сразу начать заново (EncoreLink.cs)
            {
                cutReturn = false;
                againNow = true;
                if (seq != null) { seqHits = 0; seqIndex = 0; }   // сразу: тот, кто просил, уже считает новую попытку
                if (hero != null) hero.RegainControl();
                yield return StartCoroutine(RestartRun());
                if (PlayerData.instance != null) PlayerData.instance.isInvincible = false;
                yield break;
            }
            yield return StartCoroutine(ReturnToHall(0f));
            PlayerData.instance.isInvincible = false;
        }

        // Затемнение и проявление короткие, чтобы переход занимал около 0,4 с (было 0,15)
        const float ReturnFade = 0.1f;
        BepInEx.Configuration.ConfigEntry<float> cfgDeathFlash;
        const float DeathFlashWait = 0.2f;  // сколько секунд показывать вспышку смерти перед чёрным экраном (в GoP 0,2; вся анимация в игре 2,5)
        bool cutReturn;                     // возврат после смерти: Зал появляется сразу, без проявления
        static GameObject deathObj;   // объект с анимацией смерти (из заготовки самой игры)

        // Делает то же, что игра при «несмертельной» смерти: прячет героя и ставит на его место анимацию.
        // Возвращает, сколько секунд ждать.
        float PlayDeathAnimation(HeroController hero)
        {
            if (hero == null) return 0.3f;
            try
            {
                var t = Traverse.Create(hero);
                var prefab = t.Field("heroDeathNonLethalPrefab").GetValue<GameObject>();
                if (prefab == null) prefab = t.Field("heroDeathMemoryPrefab").GetValue<GameObject>();
                if (prefab == null) { Logger.LogWarning("Fight: no death animation prefab"); return 0.3f; }

                deathObj = prefab.Spawn();
                deathObj.transform.position = hero.transform.position;
                deathObj.transform.localScale = Vector3.Scale(hero.transform.localScale, deathObj.transform.localScale);
                deathObj.SetActive(true);
                // тот же набор картинок, что у героя (чтобы работали скины)
                var anim = deathObj.GetComponent<tk2dSpriteAnimator>();
                var heroAnim = hero.GetComponent<tk2dSpriteAnimator>();
                if (anim != null && heroAnim != null) anim.Library = heroAnim.Library;

                var rend = hero.GetComponent<MeshRenderer>();
                if (rend != null) rend.enabled = false;
                var rb = hero.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;

                var seq = deathObj.GetComponent<HeroDeathSequence>();
                float wait = seq != null ? seq.DeathWait : 2.5f;
                Logger.LogInfo("Fight: death animation '" + prefab.name + "', wait " + wait);
                return Mathf.Clamp(wait, 0.5f, 5f);
            }
            catch (Exception e)
            {
                Logger.LogError("Fight: death animation failed: " + e);
                return 0.3f;
            }
        }

        void EndDeathAnimation(HeroController hero)
        {
            try
            {
                if (deathObj != null) deathObj.SetActive(false);
                deathObj = null;
                if (hero == null) return;
                var rend = hero.GetComponent<MeshRenderer>();
                if (rend != null) rend.enabled = true;
            }
            catch (Exception e) { Logger.LogError("Fight: death animation cleanup failed: " + e); }
        }

        public static bool DiePrefix(ref IEnumerator __result)
{
            if (self == null) return true;
            if (self.currentFight == null)
            {
                if (!self.returning) return true;     // обычная игра: смерть настоящая
                __result = Nothing();                 // мы уже уходим в Зал: смерть не нужна
                return false;
            }

            __result = Nothing();
            if (!leaving) {
            leaving = true;
            self.StartCoroutine(self.Run(self.LoseFight()));
    }
            return false;
} 
        static IEnumerator Nothing() { yield break; }   // «пустая смерть»: ничего не делает

        IEnumerator ReturnToHall(float wait)
        {
            var f = currentFight;
            tLeave = Time.realtimeSinceStartup;
            keepFlies = false;
            if (wait > 0f) yield return new WaitForSeconds(wait);
            var gm = GameManager.SilentInstance;
            if (gm == null || f == null)
            {
                Logger.LogWarning("Return: nowhere to go back to");
                leaving = false; cutReturn = false;
                yield break;
            }
            if (fade < 0.99f) yield return FadeTo(1f, ReturnFade);   // после поражения экран уже тёмный
            tGo = Time.realtimeSinceStartup;
            returnFight = f;
            seqReturn = seq != null;   // из пантеона герой возвращается в Атриум (Pantheon.cs)
            ClearFight();
            RestoreSnapshot("before going back");   // мир и флаги как на входе, чтобы настоящая комната загрузилась правильно
            returning = true;
            bool toAtrium = seqReturn && !(RunByOther && runFromHall);   // чужой забег из Зала возвращается в Зал (EncoreLink.cs)
            string room = restPending ? SceneRest : toAtrium ? SceneAtrium : SceneHall;
            string spawn = restPending ? "Spawn" : toAtrium ? SeqDoorSpawn(seqNumber) : "At_" + f.Statue;
            Logger.LogInfo("Return: going back to " + room);
            yield return StartCoroutine(FinishReturn(room, spawn));
        }

        // Игра сама ведёт героя в комнату мода (SceneHost.cs); после этого сейв как до боя и экран включается
        IEnumerator FinishReturn(string room, string spawn)
        {
            int menu = menuTicket;
            yield return StartCoroutine(GoRoom(room, spawn));
            if (menu != menuTicket) yield break;   // вышли в меню посреди возврата (MenuReset.cs)
            tRoom = tHall = Time.realtimeSinceStartup;
            returning = false;
            if (HeroController.instance != null) HeroController.instance.RegainControl();
            AfterFightCleanup();
            RestoreSnapshot("after the fight");     // сейв как до боя, полное здоровье и шёлк
            if (restPending) { restPending = false; seqReturn = false; RestCarry(); }   // комната отдыха: забег идёт дальше
            else if (seqReturn) { seqReturn = false; SequenceOver(); }   // пантеон закончен: итог на экран
            bool cut = cutReturn; cutReturn = false;
            if (!loadOk)
            {
                Logger.LogError("Return: the room of the mod did not load, leaving the mod");
                yield return StartCoroutine(Leave());
                yield break;
            }
            yield return null;
            if (cut) fade = 0f;                         // после смерти: сразу в полную яркость
            else yield return FadeTo(0f, ReturnFade);
            float tEnd = Time.realtimeSinceStartup;
            Logger.LogInfo("Return: back in " + (curScene == SceneAtrium ? "the Atrium" : curScene == SceneRest ? "the rest room" : "the Hall at " + returnFight.Statue)
                + " in " + (tEnd - tLeave).ToString("0.0") + " s (leave " + (tGo - tLeave).ToString("0.0") + ", room " + (tRoom - tGo).ToString("0.0")
                + ", fade-in " + (tEnd - tHall).ToString("0.0") + (cut ? ", cut in with no fade" : "") + ")" + ScreenNote());
            StartCoroutine(ScreenProbe(returnFight.Name));
        }

        // Через полторы секунды после возврата меряем, насколько светлый экран на самом деле (9 точек по экрану).
        // Так «чёрный экран» попадёт в лог сам, вместе с тем, что игра в этот момент думает о темноте, времени и камере.
        IEnumerator ScreenProbe(string after)
        {
            yield return new WaitForSecondsRealtime(1.5f);
            if (!inRoom || currentFight != null || returning || fade > 0.01f) yield break;
            yield return new WaitForEndOfFrame();
            float lum;
            try
            {
                int w = Screen.width, h = Screen.height;
                var tex = new Texture2D(4, 4, TextureFormat.RGB24, false);
                float sum = 0f; int n = 0;
                for (int ix = 1; ix <= 3; ix++)
                    for (int iy = 1; iy <= 3; iy++)
                    {
                        tex.ReadPixels(new Rect(w * ix / 4 - 2, h * iy / 4 - 2, 4, 4), 0, 0, false);
                        foreach (var c in tex.GetPixels32()) { sum += (c.r * 0.299f + c.g * 0.587f + c.b * 0.114f) / 255f; n++; }
                    }
                Destroy(tex);
                lum = n > 0 ? sum / n : -1f;
            }
            catch (Exception e) { Logger.LogWarning("Hall: screen probe failed: " + e.Message); yield break; }
            string text = "brightness " + lum.ToString("0.000") + " after " + after;
            if (lum >= 0f && lum < 0.02f) Logger.LogWarning("Hall: THE SCREEN LOOKS BLACK, " + text + ScreenNote());
            else Logger.LogInfo("Hall: screen " + text);
        }

        // Для поиска «чёрного экрана»: что игра думает о темноте и времени в этот момент
        static bool vignetteDumped;
        string ScreenNote()
        {
            try
            {
                var hero = HeroController.SilentInstance;
                var gm = GameManager.SilentInstance;
                var vig = hero != null ? hero.vignetteFSM : null;
                string level = "?", state = "?";
                if (vig != null)
                {
                    var v = vig.FsmVariables.FindFsmInt("Darkness Level");
                    if (v != null) level = v.Value.ToString();
                    state = vig.ActiveStateName;
                    if (!vignetteDumped) { vignetteDumped = true; DumpVignette(vig); }
                }
                string room = gm != null && gm.sm != null ? gm.sm.darknessLevel.ToString() : "?";
                string noted = PlayerData.instance != null ? PlayerData.instance.previousDarkness.ToString() : "?";
                string cam = "?";
                var gc = GameCameras.SilentInstance;
                if (gc != null && gc.cameraController != null && hero != null)
                {
                    var d = gc.cameraController.transform.position - hero.transform.position;
                    cam = d.x.ToString("0.#") + ", " + d.y.ToString("0.#");
                }
                return " (darkness: on screen " + level + ", state '" + state + "', room " + room + ", noted " + noted
                    + "; time x" + Time.timeScale.ToString("0.##") + "; camera from hero " + cam
                    + "; game " + (gm != null ? gm.GameState.ToString() : "?") + ")";
            }
            catch (Exception e) { return " (screen note failed: " + e.Message + ")"; }
        }

        // Один раз за запуск: как устроена FSM темноты (состояния, переходы, действия). Нужно, чтобы понять её правила.
        void DumpVignette(PlayMakerFSM vig)
        {
            try
            {
                var sb = new System.Text.StringBuilder("Darkness FSM '" + vig.FsmName + "' on '" + vig.gameObject.name + "':");
                foreach (var t in vig.FsmGlobalTransitions) sb.Append("\n  any state: " + t.EventName + " -> " + t.ToState);
                foreach (var st in vig.FsmStates)
                {
                    sb.Append("\n  [" + st.Name + "]");
                    foreach (var a in st.Actions) sb.Append(" " + (a == null ? "null" : a.GetType().Name));
                    foreach (var t in st.Transitions) sb.Append(" | " + t.EventName + " -> " + t.ToState);
                }
                Logger.LogInfo(sb.ToString());
            }
            catch (Exception e) { Logger.LogWarning("Darkness FSM could not be listed: " + e.Message); }
        }

        // Своя «дверь» в настоящей комнате: игра ищет вход по имени (так же сделан вход в бой)
        static void MakeGate(Scene scene, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1f, 4f);
            col.enabled = false;
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SceneManager.MoveGameObjectToScene(go, scene);
            var tp = go.AddComponent<TransitionPoint>();
            tp.alwaysEnterRight = true;
            tp.alwaysEnterLeft = false;
            tp.respawnMarker = go.AddComponent<HazardRespawnMarker>();
            tp.targetScene = "";
            tp.entryPoint = "";
            tp.dontWalkOutOfDoor = true;
            tp.hardLandOnExit = false;
            tp.isADoor = true;
            tp.OnDoorEnter = new UnityEngine.Events.UnityEvent();
            tp.Activate();
        }

        // ---------- мелкие помощники ----------
        static void SetWait(FsmState s, int index, float time)
        {
            if (s == null || index >= s.Actions.Length) return;
            if (s.Actions[index] is Wait w) w.time = time;
        }

        static void Append(FsmState s, FsmStateAction a)
        {
            var list = new List<FsmStateAction>(s.Actions) { a };
            s.Actions = list.ToArray();
        }
    }

    // Своё действие для FSM: выполняет Run и сразу заканчивается
    class FsmCall : FsmStateAction
    {
        public Action Run;
        public override void OnEnter()
        {
            try { Run?.Invoke(); }
            catch (Exception e) { UnityEngine.Debug.LogError("Fight: step failed: " + e); }
            Finish();
        }
    }

    // Невидимая зона: когда в неё входит герой, один раз выполняет Run и удаляется
    class StartTrigger : MonoBehaviour
    {
        public Action Run;
        void OnTriggerEnter2D(Collider2D c) { Fire(); }
        void OnTriggerStay2D(Collider2D c) { Fire(); }
        void Fire()
        {
            var r = Run; Run = null;
            if (r != null)
            {
                try { r(); }
                catch (Exception e) { UnityEngine.Debug.LogError("Fight: start trigger failed: " + e); }
            }
            Destroy(gameObject);
        }
    }
}
