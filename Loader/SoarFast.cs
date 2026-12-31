using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using HutongGames.PlayMaker;
using UnityEngine;

namespace SymphonyLoader
{
    // 0.9.7. Окрыляющий шёлк (Silk Soar) в комнатах мода: зарядка сразу, полёт в SoarSpeed раз быстрее (обычный 33 юнита/с).
    // В боях и в обычной игре всё как было: каждый шаг сначала смотрит Fast().
    // Автомат игры: Hero_Hornet / "Superjump". Те же места, что у Gods of Pharloom (там полёт 60 юнитов/с).
    internal static class SoarFast
    {
        internal const int StartDelay = 0, Charge = 1, Throw = 2, Fly = 3, CancelFly = 4;

        static ConfigEntry<float> speed;
        static ManualLogSource log;
        static PlayMakerFSM done;      // автомат, который уже поправлен (героиня новая после каждой загрузки сохранения)
        static bool ours;              // героиня сейчас в комнате мода

        internal static void Init(ConfigFile config, ManualLogSource logger)
        {
            log = logger;
            speed = config.Bind("Hall", "SoarSpeed", 4f,
                "Окрыляющий шёлк в комнатах мода (Атриум, Зал, комната отдыха): во сколько раз быстрее полёт. Зарядка при этом мгновенная. 1: обычная скорость с мгновенной зарядкой. 0: всё как в игре. В боях не действует");
        }

        internal static bool Fast() { return ours && speed != null && speed.Value > 0f; }
        internal static float Times() { return Mathf.Clamp(speed.Value, 1f, 10f); }

        // Из Plugin.FixedUpdate, первой строкой.
        internal static void Tick(bool inOurRoom)
        {
            ours = inOurRoom;
            if (!ours) return;
            var hero = HeroController.SilentInstance;
            if (hero == null) return;
            var f = hero.superJumpFSM;
            if (f == null || f == done || f.Fsm == null) return;
            done = f;                  // и при ошибке: второй раз не пробуем, иначе лог забьётся
            try { Patch(hero, f.Fsm); log.LogInfo("Soar: fast Silk Soar is ready, x" + speed.Value); }
            catch (Exception e) { log.LogWarning("Soar: could not speed up Silk Soar, it stays as in the game: " + e.Message); }
        }

        static void Patch(HeroController hero, Fsm fsm)
        {
            var names = new string[] { "Start Delay", "Ground Charge", "Throw Needle", "Throw Wait", "Dashing", "Cancelable", "Fall Needle Cancel" };
            var states = new FsmState[names.Length];
            for (int i = 0; i < names.Length; i++)      // сначала проверяем всё, потом меняем: половины правки не бывает
            {
                states[i] = fsm.GetState(names[i]);
                if (states[i] == null) throw new InvalidOperationException("no state " + names[i]);
            }
            var jump = Var(fsm, "Jump Speed"); var charge = Var(fsm, "Charge Time"); var wait = Var(fsm, "Cancelable Time");
            var rb = hero.GetComponent<Rigidbody2D>(); var box = hero.GetComponent<BoxCollider2D>();
            if (rb == null || box == null) throw new InvalidOperationException("no body");
            for (int i = 0; i < names.Length; i++)
            {
                var step = new SoarStep();
                step.Kind = i == 0 ? StartDelay : i == 1 ? Charge : i < 4 ? Throw : i < 6 ? Fly : CancelFly;   // по порядку names
                 step.Machine = fsm; step.Jump = jump; step.ChargeTime = charge; step.CancelTime = wait;
                step.Body = rb; step.Box = box;
                step.JumpWas = jump.Value; step.ChargeWas = charge.Value; step.CancelWas = 0.2f;
                var list = new List<FsmStateAction>(states[i].Actions);
                // пропуск паузы идёт последним (остальное в состоянии должно успеть сработать), числа меняются первыми
                if (step.Kind == StartDelay || step.Kind == Throw) list.Add(step); else list.Insert(0, step);
                states[i].Actions = list.ToArray();
            }
        }

        static FsmFloat Var(Fsm fsm, string name)
        {
            var v = fsm.Variables.FindFsmFloat(name);
            if (v == null) throw new InvalidOperationException("no variable " + name);
            return v;
        }
    }

    internal class SoarStep : FsmStateAction
    {
        internal int Kind;
        internal Fsm Machine;
        internal FsmFloat Jump, ChargeTime, CancelTime;
        internal float JumpWas, ChargeWas, CancelWas;
        internal Rigidbody2D Body;
        internal BoxCollider2D Box;

        public override void OnEnter()
        {
            bool fast = SoarFast.Fast();
            if (Kind == SoarFast.Fly)
            {
                // до отмены полёта та же высота, что в игре: время во столько же раз короче
                CancelTime.Value = fast ? CancelWas / SoarFast.Times() : CancelWas;
                Steer();
                return;                // работает, пока длится полёт
            }
            if (Kind == SoarFast.Charge) ChargeTime.Value = fast ? 0.01f : ChargeWas;
            else if (Kind == SoarFast.CancelFly)
            {
                // отменила полёт: гасим лишнюю скорость, иначе героиню по инерции унесёт ещё на несколько рядов
                var v = Body.linearVelocity;
                if (fast && v.y > JumpWas) Body.linearVelocity = new Vector2(v.x, JumpWas);
            }
            else if (fast) Machine.Event("FINISHED");      // StartDelay и Throw: паузу не ждём
            Finish();
        }

        public override void OnUpdate() { if (Kind == SoarFast.Fly) Steer(); }
        public override void OnFixedUpdate() { if (Kind == SoarFast.Fly) Steer(); }

        // Скорость на этот шаг. У потолка тормозим: за шаг не больше половины оставшегося пути, но не медленнее обычного.
        // Так удар о потолок всегда на обычной скорости игры, и пролететь сквозь него героиня не может.
        void Steer()
        {
            float v = JumpWas;
            if (SoarFast.Fast())
            {
                v = JumpWas * SoarFast.Times();
                float step = Time.fixedDeltaTime * 2f;
                var b = Box.bounds;
                var size = new Vector2(b.size.x * 0.9f, b.size.y * 0.9f);
                var hit = Physics2D.BoxCast(b.center, size, 0f, Vector2.up, v * step + 1f, 1 << 8);   // 8: Terrain
                if (hit.collider != null) v = Mathf.Clamp(hit.distance / step, JumpWas, v);
                if (Body.linearVelocity.y > v) Body.linearVelocity = new Vector2(0f, v);
            }
            Jump.Value = v;
        }
    }
}
