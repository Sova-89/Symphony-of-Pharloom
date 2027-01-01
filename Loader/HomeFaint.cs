// HomeFaint.cs: вход через зеркало так, как сама игра уводит Хорнет в глубокое воспоминание.
// Она доиграла на Иголине, оседает и падает, темнеет, в Атриуме она лежит и поднимается.
//
// Всё взято из игры (объект thread_memory и дверь door_wakeInMemory в её комнатах):
//   падение     «Needolin Deep End» (25 кадров, 12 в секунду; на 12-м кадре тело касается пола)
//   лежит       «Prostrate», встаёт «Prostrate Rise»
//   голос, звук Garama_weak_follow_up, Garama_weak_collapse, hornet_fall_over_demo_end, hornet_misc_foley_move_1 и 2
//   камера      медленно приближается, пока Хорнет падает
// Нет анимации: Хорнет входит как раньше, просто через темноту. Нет звука: вход без звука.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const string FaintVoices = "Assets/Audio/Voices/Hornet_Silksong/", FaintSounds = "Assets/Audio/SFX/Heroes/Hornet/";
        const float FaintFloorAt = 11f / 12f;   // когда тело касается пола
        const float FaintLies = 0.7f;           // сколько Хорнет лежит в Атриуме, пока светлеет

        bool homeFaint;       // этот вход идёт через зеркало
        bool homeHeld;        // управление Хорнет сейчас у нас
        readonly object homeBlock = new object();
        AudioSource homeVoice;

        // Берём Хорнет и включаем анимацию. false: такой анимации нет, управление не тронуто.
        bool HomeHold(string clipName, out float seconds)
        {
            seconds = 0f;
            var hero = HeroController.SilentInstance;
            if (hero == null) return false;
            var body = hero.GetComponent<tk2dSpriteAnimator>();
            var anims = hero.GetComponent<HeroAnimationController>();
            var clip = anims != null ? anims.GetClip(clipName) : null;
            if (body == null || clip == null || clip.frames == null || clip.frames.Length == 0 || clip.fps <= 0f)
            {
                Logger.LogWarning("Home: the game has no animation " + clipName);
                return false;
            }
            if (!homeHeld) { homeHeld = true; hero.AddInputBlocker(homeBlock); }
            hero.RelinquishControl();
            hero.StopAnimationControl();
            body.Play(clip);
            seconds = clip.frames.Length / clip.fps;
            return true;
        }

        // Отдаём управление. Можно звать сколько угодно раз.
        void HomeAwake(string why)
        {
            if (!homeHeld) return;
            homeHeld = false;
            HomeZoom(0f, 0f);
            var hero = HeroController.SilentInstance;
            if (hero == null) return;
            hero.RemoveInputBlocker(homeBlock);
            hero.RegainControl();
            hero.StartAnimationControl();
            Logger.LogInfo("Home: Hornet is awake (" + why + ")");
        }

        IEnumerator HomeFall()
        {
            float all;
            if (!HomeHold("Needolin Deep End", out all)) yield break;
            Logger.LogInfo("Home: Hornet faints at the mirror");
            HomeZoom(-2f, 2f);
            HomeSound(FaintVoices + "Garama_weak_follow_up.wav");
            int menu = menuTicket, again = 0;
            bool down = false;
            float t = 0f;
            while (t < all)
            {
                yield return null;
                if (menu != menuTicket || HeroController.SilentInstance == null) yield break;
                // Иголин, заканчиваясь, мог вернуть Хорнет в обычную стойку: укладываем снова
                if (t < 0.3f && again < 3)
                {
                    var body = HeroController.SilentInstance.GetComponent<tk2dSpriteAnimator>();
                    if (body != null && !body.IsPlaying("Needolin Deep End"))
                    {
                        again++; t = 0f;
                        if (!HomeHold("Needolin Deep End", out all)) yield break;
                    }
                }
                t += Time.deltaTime;
                if (!down && t >= FaintFloorAt)
                {
                    down = true;
                    HomeSound(FaintVoices + "Garama_weak_collapse.wav");
                    HomeSound(FaintSounds + "hornet_fall_over_demo_end.wav");
                }
            }
            // переход, начатый с паузы, не заканчивается (TimeGuard.cs)
            while (GamePaused()) { yield return null; if (menu != menuTicket) yield break; }
            yield return FadeTo(1f, 0.7f);
            HomeZoom(0f, 0f);
        }

        // Экран ещё чёрный, Хорнет уже в Атриуме
        IEnumerator HomeWake()
        {
            float all;
            int menu = menuTicket;
            if (HomeHold("Prostrate", out all))
            {
                yield return FadeTo(0f, FaintLies);
                if (menu == menuTicket && HomeHold("Prostrate Rise", out all))
                {
                    HomeSound(FaintSounds + "hornet_misc_foley_move_1.wav");
                    bool second = false;
                    for (float t = 0f; t < all && menu == menuTicket && HeroController.SilentInstance != null; t += Time.deltaTime)
                    {
                        if (!second && t > all * 0.6f) { second = true; HomeSound(FaintSounds + "hornet_misc_foley_move_2.wav"); }
                        yield return null;
                    }
                }
                HomeAwake("in the Atrium");
            }
            else yield return FadeTo(0f, 0.3f);
        }

        void HomeZoom(float offset, float seconds)
        {
            try
            {
                var cams = GameCameras.SilentInstance;
                if (cams != null && cams.forceCameraAspect != null)
                    cams.forceCameraAspect.SetFovOffset(offset, seconds, AnimationCurve.EaseInOut(0f, 0f, 1f, 1f));
            }
            catch (Exception e) { Logger.LogWarning("Home: the camera did not move: " + e.Message); }
        }

        // Звуки Хорнет лежат в наборе файлов, который игра держит загруженным вместе с ней
        readonly Dictionary<string, AudioClip> homeSounds = new Dictionary<string, AudioClip>();

        void HomeSound(string path)
        {
            try
            {
                AudioClip clip;
                if (!homeSounds.TryGetValue(path, out clip) || clip == null)
                {
                    clip = null;
                    foreach (var b in AssetBundle.GetAllLoadedAssetBundles())
                        if (b != null && !b.isStreamedSceneAssetBundle && b.Contains(path)) { clip = b.LoadAsset<AudioClip>(path); break; }
                    homeSounds[path] = clip;
                    if (clip == null) Logger.LogWarning("Home: the game has no sound " + path);
                }
                if (clip == null) return;
                if (homeVoice == null)
                {
                    homeVoice = gameObject.AddComponent<AudioSource>();
                    homeVoice.playOnAwake = false;
                    homeVoice.spatialBlend = 0f;
                }
                // громкость эффектов из настроек игры: тот же канал микшера, что у голоса Хорнет
                var hero = HeroController.SilentInstance;
                if (homeVoice.outputAudioMixerGroup == null && hero != null)
                    foreach (var s in hero.GetComponentsInChildren<AudioSource>(true))
                        if (s.outputAudioMixerGroup != null) { homeVoice.outputAudioMixerGroup = s.outputAudioMixerGroup; break; }
                homeVoice.PlayOneShot(clip);
            }
            catch (Exception e) { Logger.LogWarning("Home: no sound " + path + ": " + e.Message); }
        }
    }
}
