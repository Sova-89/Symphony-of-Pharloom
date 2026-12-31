// GopShim.cs: то, на что опираются перенесённые правки из GopPort.cs: сигнал старта и победы,
// вставка действий в состояния FSM, зоны-датчики, таблица здоровья по фазам.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using HutongGames.PlayMaker;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    static partial class Gop
    {
        public const string StartEvent = "SYM FIGHT START";   // то же событие, что рассылает Plugin.Arrive
        public const float waitForBossDeathAnim = 1.6f;
        public static readonly string Mode = "Attuned";                 // режим сложности: у нас один, обычный

        // Состояния Матери Шёлка, перед которыми нет замаха (для сторожа зависших атак)
        static readonly HashSet<string> silkBossStatesWithoutPrepare = new HashSet<string>
        {
            "Idle", "Rubble Attack?", "Attack Choice", "Set Primary Hand", "Hand Ptn Choice", "Stomp Swipe", "Swipe Stomp", "Swipe Claw", "Claw Swipe", "Pincer Claw", "Pincer Stomp", "Pincer Swipe", "Pincer Swipe H", "Swp Stomp Swp", "Stomp Swp Stomp", "Wait For Hands Ready", "Rubble Pull Pos", "Rubble Hero L", "Rubble Hero R", "Rubble L", "Rubble R", "Rubble M", "Rubble P", "Rubble Pull Recover", "Spike Lift Type", "Spike Lift Aim", "Repeat?", "Spike Lift Aim 2", "Spike Intro Pause", "Spike Lift Intro"
        };

        // Скорость аниматора без ссылки на модуль анимации Unity
        internal static void AnimatorSpeed(GameObject go, float speed) { SetAnimatorSpeed(go, speed); }

        static void SetAnimatorSpeed(GameObject go, float speed)
        {
            var a = go != null ? go.GetComponent("Animator") : null;
            if (a == null) return;
            var prop = a.GetType().GetProperty("speed");
            if (prop != null) prop.SetValue(a, speed, null);
        }

        static readonly Func<object, MethodInfo, object[], object> InvokeMethod = (instance, method, args) => method.Invoke(instance, args);
        // Ищутся при первом обращении (а не при загрузке класса): так правки можно прогонять на стенде без игры
        static MethodInfo activateChildOnTriggerM, heroSetStateM;
        static MethodInfo activateChildOnTrigger
        {
            get { return activateChildOnTriggerM ?? (activateChildOnTriggerM = AccessTools.Method(typeof(ActivateChildrenOnContact), "OnTriggerEnter2D")); }
        }
        static MethodInfo heroSetState
        {
            get { return heroSetStateM ?? (heroSetStateM = AccessTools.Method(typeof(HeroController), "SetState")); }
        }

        // Правка сообщает: босс побеждён
        static void BossDead() { Plugin.BossDeadSignal(); }

        // «Битва» из волн врагов (Forum Battle): победа, когда сцена боя отметила себя завершённой.
        // У GoP после этого пауза 2,5 с; у нас та же, что у боссов (waitForBossDeathAnim), чтобы не ломать темп.
        internal static IEnumerator WatchBattleEnd(BattleScene scene) { return WaitForEndBattle(scene); }

        static IEnumerator WaitForEndBattle(BattleScene scene)
        {
            var completed = typeof(BattleScene).GetField("completed", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (completed == null) { Note("Fight: BattleScene has no 'completed' field, the end of the battle will not be seen"); yield break; }
            while (scene != null && !(bool)completed.GetValue(scene)) yield return null;
            if (scene == null) yield break;
            yield return new WaitForSeconds(waitForBossDeathAnim);
            BossDead();
        }

        // У GoP правки спрашивают его «последовательность боёв». У нас это текущий бой у статуи.
        public class GopBossScene { public string bossName; }
        static bool InSequence { get { return Plugin.CurrentFightName != null; } }
        static bool HeroDead { get { return Plugin.IsLeaving; } }
        static GopBossScene CurrentScene
        {
            get
            {
                string n = Plugin.CurrentFightName;
                return n == null ? null : new GopBossScene { bossName = GopName(n) };
            }
        }
        static BepInEx.Logging.ManualLogSource GopLog { get { return Plugin.LogSource; } }

        // Название боя, как оно записано в GoP (у пяти боёв оно другое)
        static string GopName(string ours)
        {
            switch (ours)
            {
                case "Lace (Deep Docks)": return "Lace in Deep Docks";
                case "Lace (Cradle)": return "Lace in the Cradle";
                case "Savage Beastfly (Chapel)": return "Savage Beastfly in Chapel of The Beast";
                case "Savage Beastfly (Far Fields)": return "Savage Beastfly in Far Fields";
                case "Second Sentinel": return "Second Sentiel";
                default: return ours;
            }
        }

        // Заготовки из бандла GoP. Нужна одна: «Black», прямоугольник, из которого правки делают невидимые стены.
        static readonly Dictionary<string, GameObject> bundleStandIns = new Dictionary<string, GameObject>();
        static GameObject BundleResource(string name)
        {
            GameObject go;
            if (bundleStandIns.TryGetValue(name, out go) && go != null) return go;
            go = new GameObject("SYM_" + name);
            go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>().enabled = false;
            go.transform.position = new Vector3(-9999f, -9999f, 0f);
            UnityEngine.Object.DontDestroyOnLoad(go);
            bundleStandIns[name] = go;
            return go;
        }

        // Правки GoP писались под более старую игру: с тех пор в части состояний действия сдвинулись.
        // Берём действие нужного типа по номеру; если там теперь другое, берём ближайшее такого типа и пишем об этом.
        static T Act<T>(FsmState state, int index) where T : FsmStateAction
        {
            if (state == null) throw new InvalidOperationException("the state is missing (" + typeof(T).Name + " at [" + index + "])");
            var a = state.Actions;
            if (index >= 0 && index < a.Length && a[index] is T) return (T)a[index];
            int found = -1;
            for (int d = 1; d < a.Length + 1 && found < 0; d++)
            {
                int hi = index + d, lo = index - d;
                if (hi >= 0 && hi < a.Length && a[hi] is T) found = hi;          // чаще действия добавляют, чем убирают
                else if (lo >= 0 && lo < a.Length && a[lo] is T) found = lo;
            }
            string here = index >= 0 && index < a.Length ? (a[index] == null ? "nothing" : a[index].GetType().Name) : "no action";
            if (found < 0)
                throw new InvalidOperationException("state '" + state.Name + "': no " + typeof(T).Name + " (was at [" + index + "], there is " + here + ")");
            Note("Fight: state '" + state.Name + "': " + typeof(T).Name + " moved from [" + index + "] to [" + found
                + "] in this game version (at [" + index + "] there is " + here + ")");
            return (T)a[found];
        }

        // Предупреждение в лог; если лога почему-то нет, правка из-за этого падать не должна
        static void Note(string text) { var log = GopLog; if (log != null) log.LogWarning(text); }

        static void SetTransitionToState(FsmState state, FsmState to, int transitionIndex)
        {
            // В новой игре у состояния может не остаться переходов (оно стало последним): тогда продолжаем по FINISHED
            if (state.Transitions.Length == 0 && transitionIndex == 0)
            {
                state.Transitions = new[] { new FsmTransition { FsmEvent = FsmEvent.GetFsmEvent("FINISHED") } };
                Note("Fight: state '" + state.Name + "' has no transitions in this game version, added FINISHED");
            }
            state.Transitions[transitionIndex].ToState = to.Name;
            state.Transitions[transitionIndex].ToFsmState = to;
        }

        static T[] InsertInArray<T>(T[] array, T elem, int index)
        {
            var list = array.ToList();
            list.Insert(index, elem);
            return list.ToArray();
        }

        static T[] RemoveFromArray<T>(T[] array, int index)
        {
            var list = array.ToList();
            list.RemoveAt(index);
            return list.ToArray();
        }

        // Невидимая зона 25x18: герой вошёл = сработало. Берём самую новую загруженную сцену с таким именем.
        static GameObject CreateTrigger(string sceneName)
        {
            var go = new GameObject("CustomTrigger");
            Scene target = default(Scene);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc.isLoaded && string.Equals(sc.name, sceneName, StringComparison.OrdinalIgnoreCase)) { target = sc; break; }
            }
            if (!target.IsValid()) target = SceneManager.GetSceneByName(sceneName);
            if (target.IsValid()) SceneManager.MoveGameObjectToScene(go, target);
            go.layer = 13;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(25f, 18f);
            return go;
        }

        // Возвращает герою управление, если игра оставила его в состоянии «без ввода»
        static bool ReleaseHeroInput(string reason)
        {
            try
            {
                var hc = HeroController.instance;
                if (hc == null || hc.hero_state != GlobalEnums.ActorStates.no_input || hc.controlReqlinquished) return false;
                if (hc.cState != null && (hc.cState.dead || hc.cState.hazardDeath || hc.cState.transitioning)) return false;
                if (heroSetState == null) return false;
                heroSetState.Invoke(hc, new object[] { GlobalEnums.ActorStates.idle });
                Plugin.Log("Fight: hero input released (" + reason + ")");
                return true;
            }
            catch (Exception e) { Plugin.Log("Fight: ReleaseHeroInput: " + e.Message); return false; }
        }

        // Действие FSM: выполнить код (сразу или с задержкой), при необходимости каждый кадр
        public class CustomLogicFsm : FsmStateAction
        {
            public Action<Fsm> action;
            public Action updateAction;
            public float time;
            public bool finishOnEnter;
            public Fsm fsm;

            public CustomLogicFsm(Fsm fsm, float time, bool finishOnEnter)
            {
                this.fsm = fsm; this.time = time; this.finishOnEnter = finishOnEnter;
            }

            public override void OnEnter()
            {
                if (time == 0f) action?.Invoke(fsm);
                else Plugin.self.StartCoroutine(Delayed());
                if (updateAction == null && time == 0f) Finish();
                if (finishOnEnter) Finish();
            }

            public override void OnUpdate() { updateAction?.Invoke(); }

            IEnumerator Delayed()
            {
                yield return new WaitForSeconds(time);
                action?.Invoke(fsm);
                Finish();
            }
        }

        public class CustomWaitConditionFsm : FsmStateAction { }

        public class ReleaseHeroInputFsm : FsmStateAction
        {
            public bool onEnter;
            public bool onExit;
            public string reason;
            public override void OnEnter() { if (onEnter) ReleaseHeroInput(reason); Finish(); }
            public override void OnExit() { if (onExit) ReleaseHeroInput(reason); }
        }

        public class CustomTrigger : MonoBehaviour
        {
            public Action<Fsm, FsmStateAction> action;
            public FsmStateAction fsmAction;
            public Fsm fsm;
            void OnTriggerStay2D(Collider2D collider) { action?.Invoke(fsm, fsmAction); Destroy(gameObject); }
            void OnTriggerEnter2D(Collider2D collider) { action?.Invoke(fsm, fsmAction); Destroy(gameObject); }
        }

        // Здоровье боссов по фазам (в порядке боя: сколько хп снимается в каждой фазе). Таблица «HP/Порядок боссов» (формулы по фазам).
        // Father of the Flame: по 120 каждый фонарик, тело 250; порог «половина фонарей» = 240. Bell Eater пока как в GoP.
        public class PhaseHp { public int hp { get; set; } }

        public class EnemyHp
        {
            public PhaseHp[] phases;
            public Dictionary<string, int> hpFullDict;
            public static readonly Dictionary<string, EnemyHp> enemies = Build();

            static Dictionary<string, EnemyHp> Build()
            {
                var d = new Dictionary<string, EnemyHp>();
                foreach (var kv in Data)
                    d[kv.Key] = new EnemyHp
                    {
                        phases = kv.Value.Select(x => new PhaseHp { hp = x }).ToArray(),
                        hpFullDict = new Dictionary<string, int> { { Mode, kv.Value.Sum() } },
                    };
                return d;
            }
        }

        static readonly Dictionary<string, int[]> Data = new Dictionary<string, int[]>
        {
            { "Moss Mother", new[] { 100, 100, 100, 150 } },
            { "Moss Mother Double 1", new[] { 0, 0, 250, 300 } },
            { "Moss Mother Double 2", new[] { 75, 75, 200, 200 } },
            { "Bell Beast", new[] { 100, 250, 300 } },
            { "Fourth Chorus", new[] { 250, 250, 250, 250 } },
            { "Great Conchflies", new[] { 500, 300 } },
            { "Lace in Deep Docks", new[] { 500, 400 } },
            { "The Last Judge", new[] { 400, 500, 500 } },
            { "Phantom", new[] { 300, 300, 400 } },
            { "Moorwing", new[] { 450, 550 } },
            { "Savage Beastfly in Chapel of The Beast", new[] { 150, 450, 500 } },
            { "Beastfly", new[] { 20 } },
            { "Kilik", new[] { 26 } },
            { "Vicious Caranid", new[] { 100 } },
            { "Sister Splinter", new[] { 200, 450, 550 } },
            { "Splinterbark", new[] { 24 } },
            { "Skull Tyrant", new[] { 800 } },
            { "Widow", new[] { 300, 475, 475 } },
            { "Cogwork Dancers", new[] { 450, 450, 450, 150 } },
            { "Disgraced Chef Lugoli", new[] { 400, 350 } },
            { "Father of the Flame", new[] { 120, 120, 120, 120, 240, 250 } },
            { "First Sinner", new[] { 300, 500, 500 } },
            { "Forebrothers_Sigins", new[] { 100, 200, 200, 600 } },
            { "Forebrothers_Gron", new[] { 750 } },
            { "Flintstone Flyer", new[] { 36 } },
            { "Smokerock Sifter", new[] { 47 } },
            { "Garmond & Zaza", new[] { 500 } },
            { "Voltvyrm", new[] { 200, 250, 250 } },
            { "Groal the Great", new[] { 400, 400 } },
            { "Lace in the Cradle", new[] { 200, 500, 400 } },
            { "Raging Conchfly", new[] { 500, 600 } },
            { "Savage Beastfly in Far Fields", new[] { 200, 550, 550 } },
            { "Tarmite", new[] { 34 } },
            { "Second Sentiel", new[] { 600, 700 } },
            { "Shakra", new[] { 700 } },
            { "The Unravelled", new[] { 250, 350, 400 } },
            { "Trobbio", new[] { 700, 500 } },
            { "Palestag", new[] { 300, 300 } },
            { "Bell Eater", new[] { 400, 400, 300, 200 } },
            { "Crawfather", new[] { 900, 700 } },
            { "Pin Wielder Craw", new[] { 66 } },
            { "Dagger Craw", new[] { 66 } },
            { "Tinie Craw", new[] { 55 } },
            { "Crust King Khann", new[] { 450, 600, 600 } },
            { "Gurr the Outcast", new[] { 200, 500, 500 } },
            { "Lost Garmond", new[] { 900 } },
            { "Nyleth", new[] { 625, 625 } },
            { "Watcher at the Edge", new[] { 450, 450 } },
            { "Pinstress", new[] { 500, 500 } },
            { "Plasmified Zango", new[] { 100, 225, 225, 225, 225 } },
            { "Shrine Guardian Seth", new[] { 200, 550, 500 } },
            { "Skarrsinger Karmelita", new[] { 400, 600, 600 } },
            { "Clover Dancers", new[] { 600, 600 } },
            { "Tormented Trobbio", new[] { 150, 800, 550 } },
            { "Grand Mother Silk", new[] { 150, 250, 300, 200, 300, 400 } },
            { "Lost Lace", new[] { 400, 500, 700, 600 } },
        };
    }
}
