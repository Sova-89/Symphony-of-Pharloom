// RestRoom.cs: комната отдыха в пантеонах (как в Gods of Pharloom). Сцена SymphonyRest собирается в Unity.
// На месте лечения («+» в списке пантеона) мод после победы ведёт героя не в следующий бой, а в комнату отдыха:
//  - здоровье и шёлк приходят такими, какими были в конце боя;
//  - Bench: «вверх» рядом со скамейкой — полное здоровье;
//  - Silk_Pool: пока герой в зоне лужи, шёлк понемногу набирается до полного; под лужей мод кладёт невидимое дно;
//  - Door_Next: дверь срабатывает, когда герой в неё заходит (без «вверх»), — следующий бой пантеона;
//  - «[» в комнате отдыха заканчивает забег и ведёт в Атриум.
// Если сцены SymphonyRest в бандле нет, пантеон лечит сразу, как раньше.
using System;
using System.Collections;
using UnityEngine;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        const string SceneRest = "SymphonyRest";
        const float SilkStep = 0.12f;      // раз в столько секунд +1 шёлк в луже

        bool restPending;                  // после этой победы идём в комнату отдыха
        int restHealth, restBlue, restSilk; // что было у героя в конце боя
        bool hasPool, hasBench;
        Rect poolRect, benchRect;
        string[] restRespawn;              // точка возрождения до комнаты отдыха (скамейка игры её меняет)
        float silkTimer;
        bool doorNextUsed;
        GameObject poolFloor;
        bool spaActive;                    // стоит настоящая лужа из игры (SpaPool.cs)
        const float SpaFloorDepth = 1.6f;  // дно под настоящей лужей: на столько ниже уровня воды (Хорнет стоит по пояс)

        bool RestRoomInBundle() { return HasSceneIn(bundle, SceneRest); }

        // Маркеры комнаты отдыха (зовётся из LoadRoom для каждого объекта сцены)
        void RestMarker(string n, Vector3 p, Vector3 s)
        {
            if (n == "Silk_Pool")
            {
                poolRect = new Rect(p.x - Mathf.Abs(s.x) * 0.5f, p.y - Mathf.Abs(s.y) * 0.5f, Mathf.Abs(s.x), Mathf.Abs(s.y));
                hasPool = true;
            }
            else if (n == "Bench")
            {
                benchRect = new Rect(p.x - Mathf.Abs(s.x) * 0.5f, p.y - Mathf.Abs(s.y) * 0.5f, Mathf.Abs(s.x), Mathf.Abs(s.y));
                hasBench = true;
                doors.Add(new Door { Name = "Bench", Center = new Vector2(p.x, p.y), Half = new Vector2(Mathf.Abs(s.x) * 0.5f + 0.5f, Mathf.Abs(s.y) * 0.5f) });
            }
        }

        void RestRoomLoaded()
        {
            doorNextUsed = false;
            silkTimer = 0f;
            heroWater = null; spaWasInWater = false; spaDryNoted = false; spaDryFor = 0f;
            if (poolFloor != null) Destroy(poolFloor);
            if (!hasPool) return;
            spaActive = PlaceSpa();   // SpaPool.cs: клон бани из Song_10
            // невидимое дно лужи: если в яме под лужей нет пола, герой не провалится из комнаты.
            // Под настоящей лужей дно выше (как в бане: зона лечения у поверхности воды)
            float floorTop = spaActive ? poolRect.yMax - SpaFloorDepth : poolRect.yMin;
            poolFloor = new GameObject("Symphony Pool Floor");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(poolFloor, roomScene);
            poolFloor.layer = 8;   // Terrain
            poolFloor.transform.position = new Vector3(poolRect.center.x, floorTop - 0.5f, 0f);
            var box = poolFloor.AddComponent<BoxCollider2D>();
            box.size = new Vector2(poolRect.width + 1f, 1f);
            Logger.LogInfo("Rest: pool " + poolRect + ", a floor is put under it");
        }

        void RestClear()
        {
            hasPool = false; hasBench = false; spaActive = false;
            if (benchInRoom != null) { Destroy(benchInRoom); benchInRoom = null; }
            if (spaInRoom != null) { Destroy(spaInRoom); spaInRoom = null; }
            if (poolFloor != null) { Destroy(poolFloor); poolFloor = null; }
        }

        // Каждый кадр в комнате отдыха: лужа с шёлком
        void RestUpdate(HeroController hero)
        {
            if (curScene == SceneRest) SpaWatch(hero);   // SpaPool.cs: что Хорнет делает в луже — в лог
            if (curScene != SceneRest || !hasPool || spaActive || hero == null) return;   // настоящая лужа лечит сама
            var pd = PlayerData.instance;
            if (pd == null) return;
            var hp = (Vector2)hero.transform.position;
            bool inPool = hp.x >= poolRect.xMin && hp.x <= poolRect.xMax && hp.y >= poolRect.yMin - 1f && hp.y <= poolRect.yMax + 1.5f;
            if (!inPool || pd.silk >= pd.CurrentSilkMax) { silkTimer = 0f; return; }
            silkTimer += Time.deltaTime;
            if (silkTimer < SilkStep) return;
            silkTimer = 0f;
            try { hero.AddSilk(1, false); }
            catch (Exception e) { Logger.LogWarning("Rest: silk was not added: " + e.Message); hasPool = false; }
        }

        void RestBench()
        {
            var hero = HeroController.instance;
            var pd = PlayerData.instance;
            if (hero == null || pd == null) return;
            if (pd.health >= pd.CurrentMaxHealth) return;
            try { hero.MaxHealth(); SyncHud("rest room: bench"); }
            catch (Exception e) { Logger.LogWarning("Rest: bench heal failed: " + e.Message); return; }
            FocusForget();   // лечение на скамейке сбрасывает её, как в игре
            Logger.LogInfo("Rest: healed on the bench, health " + pd.health);
        }

        // Победа на месте лечения: в комнату отдыха (через настоящую комнату, как возврат в Атриум)
        IEnumerator GoRest(float wait)
        {
            var pd = PlayerData.instance;
            if (pd != null) { restHealth = pd.health; restBlue = pd.healthBlue; restSilk = pd.silk; }
            RememberPoison();   // BlueMasks.cs
            FocusTake();   // концентрация Охотницы идёт и через комнату отдыха (FightFixes.cs)
            restPending = true;
            Logger.LogInfo("Pantheon " + seqNumber + ": " + currentFight.Name + " beaten, going to the rest room (health " + restHealth + ", silk " + restSilk + ")");
            yield return StartCoroutine(ReturnToHall(wait));
        }

        // Зовётся из FinishReturn после RestoreSnapshot: вернуть здоровье и шёлк, с которыми закончился бой
        void RestCarry()
        {
            var pd = PlayerData.instance;
            if (pd == null) return;
            try
            {
                pd.health = Mathf.Clamp(restHealth, 1, Mathf.Max(1, pd.CurrentMaxHealth));
                pd.silk = Mathf.Clamp(restSilk, 0, Mathf.Max(0, pd.CurrentSilkMax));
                SaveRespawn();
                SyncHud("rest room: health and silk from the fight");
                CarryBlue(restBlue);   // BlueMasks.cs
            }
            catch (Exception e) { Logger.LogWarning("Rest: health and silk were not carried: " + e.Message); }
        }

        // Дверь дальше: следующий бой пантеона
        void RestDoorNext()
        {
            if (doorNextUsed || busy) return;
            if (seq == null || seqIndex + 1 >= seq.Count)
            {
                Flash(Loadout.L.T("Пантеон не идёт: выход через ", "No pantheon is running: leave with ") + ExitKeyName);
                return;
            }
            doorNextUsed = true;
            StartCoroutine(Run(ResumeSequence()));
        }

        IEnumerator ResumeSequence()
        {
            var pd = PlayerData.instance;
            int health = pd != null ? pd.health : 0, blue = pd != null ? pd.healthBlue : 0, silk = pd != null ? pd.silk : 0;
            RestoreRespawn();
            seqIndex++;
            Fight next = seq[seqIndex];
            Logger.LogInfo("Pantheon " + seqNumber + ": out of the rest room, next " + next.Name + " (" + (seqIndex + 1) + " of " + seq.Count
                + "); health " + health + ", silk " + silk);
            fightDifficulty = RunDifficulty();
            hitLogs = 0;
            int menu = menuTicket;
            yield return StartCoroutine(StartFight(next));
            if (menu != menuTicket) yield break;
            if (currentFight != next)
            {
                Logger.LogWarning("Pantheon " + seqNumber + ": " + next.Name + " did not start from the rest room, the run is over");
                seqResult = PantheonTitle(seqNumber) + Loadout.L.T(": бой не запустился, забег прерван", ": the fight did not start, the run is over");
                SequenceOver();
                doorNextUsed = false;
            }
        }

        // Запасной выход: Хорнет в комнате отдыха, а забег не идёт. Клавиша выхода уводит в Атриум.
        IEnumerator LeaveRestVisit()
        {
            Logger.LogInfo("Rest: no run is going, back to the Atrium");
            RestoreRespawn();
            RestoreSnapshot("left the rest room");
            yield return StartCoroutine(Goto(SceneAtrium, null));
        }

        // клавиша выхода в комнате отдыха: конец забега, в Атриум
        IEnumerator QuitRest()
        {
            Logger.LogInfo("Pantheon " + seqNumber + ": left from the rest room");
            RestoreRespawn();
            SequenceOver();
            RestoreSnapshot("left the rest room");   // полное здоровье и шёлк, как после любого забега
            yield return StartCoroutine(Goto(SceneAtrium, SeqDoorSpawn(seqNumber)));
        }
    
        void SaveRespawn()
        {
            var pd = PlayerData.instance;
            if (pd != null) restRespawn = new[] { pd.respawnScene, pd.respawnMarkerName, pd.respawnType.ToString() };
        }

        // Скамейка игры ставит точку возрождения на себя; вернуть прежнюю, чтобы смерть в следующем бою шла как раньше
        void RestoreRespawn()
        {
            var pd = PlayerData.instance;
            if (pd == null || restRespawn == null) return;
            try
            {
                pd.respawnScene = restRespawn[0];
                pd.respawnMarkerName = restRespawn[1];
                int rt; if (int.TryParse(restRespawn[2], out rt)) pd.respawnType = rt;
            }
            catch (Exception e) { Logger.LogWarning("Rest: respawn point was not restored: " + e.Message); }
        }
}
}
