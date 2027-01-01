// RoomCamera.cs — камера в Атриуме, Зале и комнате отдыха (после 1.0.7).
//
// Раньше мод каждый кадр сам ставил камеру ровно на героиню: ни разгона, ни торможения, у края кадра камера вставала
// рывком, тряска экрана и взгляд вверх/вниз не работали. Теперь камеру ведёт сама игра (CameraController и CameraTarget),
// как в обычных комнатах. От мода ей нужны только границы: центр камеры не выходит за рамку CameraBounds.
using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        // Героиня не ближе этого к краю экрана. На обычном беге не мешает, нужно быстрому окрыляющему шёлку (132 юнита/с)
        internal const float ViewMarginX = 4f, ViewMarginY = 2f;

        static Vector3 camHeroWas;        // где героиня была в прошлом кадре
        static bool camHeroKnown;
        static bool camGameLeads;         // игра в этой комнате уже повела камеру
        static float camStuckSince = -1f;

        void InitRoomCamera(Harmony h)
        {
            var late = AccessTools.Method(typeof(CameraController), "LateUpdate");
            h.Patch(late, prefix: new HarmonyMethod(typeof(Plugin), nameof(RoomCameraPrefix)),
                postfix: new HarmonyMethod(typeof(Plugin), nameof(RoomCameraPostfix)));
            // игра считает границы сама при входе в комнату: для комнаты мода сразу ставим наши
            h.Patch(AccessTools.Method(typeof(CameraController), "GetTilemapInfo"),
                postfix: new HarmonyMethod(typeof(Plugin), nameof(RoomCameraLimits)));
        }

        // Где может быть центр камеры по одной оси. Комната уже экрана: камера стоит посередине
        internal static void CameraSpan(float min, float max, float half, out float from, out float to)
        {
            from = min + half; to = max - half;
            if (from > to) from = to = (min + max) * 0.5f;
        }

        // Камера отстала так, что героиня уходит за край экрана: подтягиваем ровно настолько, чтобы была видна
        internal static float KeepInView(float cam, float hero, float half, float margin, float from, float to)
        {
            float far = Mathf.Max(0f, half - margin);
            return Mathf.Clamp(Mathf.Clamp(cam, hero - far, hero + far), from, to);
        }

        // Героиню переставили (телепорт), а не она пролетела: за кадр прошла намного больше, чем позволяет скорость
        internal static bool Teleported(float moved, float speed, float dt) { return moved > 6f + speed * dt * 3f; }

        static bool ViewHalf(CameraController cc, out float halfW, out float halfH)
        {
            halfW = halfH = 0f;
            var cam = cc.cam != null ? cc.cam : cc.GetComponent<Camera>();
            if (cam == null) return false;
            halfH = cam.orthographic ? cam.orthographicSize
                : Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Abs(cc.transform.position.z);
            halfW = halfH * cam.aspect;
            return true;
        }

        public static void RoomCameraLimits(CameraController __instance)
        {
            if ((object)self == null || !self.inRoom || !self.hasCamBounds) return;
            float w, h, a, b;
            if (!ViewHalf(__instance, out w, out h)) return;
            var r = self.camBounds;
            CameraSpan(r.xMin, r.xMax, w, out a, out b);
            __instance.xLimit.Start = a; __instance.xLimit.End = b;
            CameraSpan(r.yMin, r.yMax, h, out a, out b);
            __instance.yLimit.Start = a; __instance.yLimit.End = b;
        }

        public static void RoomCameraPrefix(CameraController __instance)
        {
            if ((object)self == null || !self.inRoom) { camHeroKnown = false; return; }
            RoomCameraLimits(__instance);   // каждый кадр: угол обзора и форма окна могут смениться
            var hero = HeroController.SilentInstance;
            if (hero == null || Time.timeScale <= Mathf.Epsilon) return;
            var p = hero.transform.position;
            if (camHeroKnown && self.roomReady && !self.busy)
            {
                var rb = hero.GetComponent<Rigidbody2D>();
                float speed = rb != null ? rb.linearVelocity.magnitude : 0f;
                if (Teleported(((Vector2)(p - camHeroWas)).magnitude, speed, Time.deltaTime)) RoomCameraSnap(__instance);
            }
            camHeroWas = p; camHeroKnown = true;
        }

        public static void RoomCameraPostfix(CameraController __instance)
        {
            if ((object)self == null || !self.inRoom || !self.roomReady || self.busy) { camStuckSince = -1f; return; }
            var hero = HeroController.SilentInstance; var gm = GameManager.SilentInstance;
            if (hero == null || gm == null || Time.timeScale <= Mathf.Epsilon) return;
            var target = __instance.camTarget;
            if (target == null) return;
            bool leads = __instance.mode != CameraController.CameraMode.FROZEN && target.mode != CameraTarget.TargetMode.FREE;
            if (!leads)
            {
                // Страховка: после входа игра так и не повела камеру. Потом замершую камеру не трогаем, её мог остановить другой мод
                if (camGameLeads || target.IsFreeModeManual || gm.IsInSceneTransition || gm.GameState != GlobalEnums.GameState.PLAYING) return;
                if (camStuckSince < 0f) { camStuckSince = Time.unscaledTime; return; }
                if (Time.unscaledTime - camStuckSince < 0.5f) return;
                self.Logger.LogWarning("Room camera: the game did not start it (" + __instance.mode + "/" + target.mode + "), started by the mod");
                RoomCameraSnap(__instance);
                camGameLeads = true;
                return;
            }
            if (!camGameLeads)
            {
                camGameLeads = true;
                self.Logger.LogInfo("Room camera: led by the game, mode " + __instance.mode + "/" + target.mode + ", centre x "
                    + (__instance.xLimit.Start - Offset.x).ToString("0.#") + ".." + (__instance.xLimit.End - Offset.x).ToString("0.#") + " y "
                    + (__instance.yLimit.Start - Offset.y).ToString("0.#") + ".." + (__instance.yLimit.End - Offset.y).ToString("0.#"));
            }
            float w, h;
            if (!self.hasCamBounds || !ViewHalf(__instance, out w, out h)) return;
            var t = __instance.transform; var c = t.position; var p = hero.transform.position;
            float x = KeepInView(c.x, p.x, w, ViewMarginX, __instance.xLimit.Start, __instance.xLimit.End);
            float y = KeepInView(c.y, p.y, h, ViewMarginY, __instance.yLimit.Start, __instance.yLimit.End);
            if (x != c.x || y != c.y) t.position = new Vector3(x, y, c.z);
        }

        // Сразу на героиню, без проезда через всю комнату: вход в комнату и телепорт
        static void RoomCameraSnap(CameraController cc)
        {
            try
            {
                if (cc.camTarget == null || cc.camTarget.IsFreeModeManual) return;
                cc.camTarget.mode = CameraTarget.TargetMode.FOLLOW_HERO;
                cc.PositionToHeroInstant(true);
                RoomCameraLimits(cc);   // внутри игра пересчитала границы по-своему
                var c = cc.KeepWithinSceneBounds(cc.transform.position);
                cc.transform.position = new Vector3(c.x, c.y, cc.transform.position.z);
            }
            catch (Exception e) { self.Logger.LogWarning("Room camera: was not placed on the hero: " + e.Message); }
        }

        // Из BuildRoom. Зоны камеры могли приехать с деталями из комнат игры (баня, скамейка), их числа для других мест
        void RoomCameraBuilt(Scene scene)
        {
            camGameLeads = false; camHeroKnown = false; camStuckSince = -1f;
            int n = 0;
            foreach (var r in scene.GetRootGameObjects())
                foreach (var a in r.GetComponentsInChildren<CameraLockArea>(true)) { Destroy(a); n++; }
            if (n > 0) Logger.LogInfo("Room camera: " + n + " camera area(s) of the game removed from " + scene.name);
        }
    }
}
