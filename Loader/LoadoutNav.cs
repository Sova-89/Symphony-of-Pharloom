// ============================================================================
//  LoadoutNav.cs: управление окном снаряжения клавишами самой игры.
//
//  Управление кнопками, на которые в игре назначены движения.
//  Берутся действия игры (InputHandler.inputActions), поэтому работают те клавиши и тот геймпад, что назначены в настройках
//  игры, а не какие-то свои:
//    влево / вправо / вверх / вниз  — перейти к соседней плитке (держишь — идёт дальше);
//    подтверждение в меню игры или прыжок — как левая кнопка мыши (включить, следующий уровень, выбрать);
//    «дополнительно» в меню игры или удар — как правая кнопка мыши (прежний уровень, очистить слот);
//    отмена в меню игры              — закрыть список инструментов, а если он закрыт, окно.
//  Мышь работает как раньше; кто двинул мышь, тот и выбирает.
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SymphonyLoader.Loadout
{
    internal sealed partial class Window
    {
        struct NavTile { public int Kind, Index; public Rect Box; }

        readonly List<NavTile> navTiles = new List<NavTile>();   // плитки, нарисованные в последний кадр
        readonly List<NavTile> navDrawing = new List<NavTile>();
        int pendingAct;           // 1: «левая кнопка» для выбранной плитки, 2: «правая»; применяется при её рисовании
        bool navKeys;             // последним выбирали клавишами (тогда выбор не отдаём мыши, пока она не сдвинется)
        Vector2 lastMouse = new Vector2(-1f, -1f);
        int heldDir;              // какое направление держат (0 — никакое)
        float nextRepeat;

        const float RepeatFirst = 0.38f, RepeatNext = 0.11f;

        internal const int DirLeft = 1, DirRight = 2, DirUp = 3, DirDown = 4;

        /// Соседняя плитка в сторону dir от прямоугольника from (нет: -1). Чистая функция: её проверяет стенд.
        /// Плитка должна лежать в эту сторону; из таких берётся ближайшая, сдвиг поперёк считается в 2,5 раза дороже.
        internal static int Nearest(Rect from, int dir, List<Rect> boxes, int skip)
        {
            Vector2 c = from.center;
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (i == skip) continue;   // сама выбранная плитка
                Vector2 d = boxes[i].center - c;
                float along, across;
                switch (dir)
                {
                    case DirLeft: along = -d.x; across = Mathf.Abs(d.y); break;
                    case DirRight: along = d.x; across = Mathf.Abs(d.y); break;
                    case DirUp: along = -d.y; across = Mathf.Abs(d.x); break;   // на экране IMGUI y растёт вниз
                    default: along = d.y; across = Mathf.Abs(d.x); break;
                }
                if (along < 4f) continue;
                float score = along + 2.5f * across;
                if (score < bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        static object Actions()
        {
            try
            {
                InputHandler ih = InputHandler.SilentInstance;
                return ih != null ? ih.inputActions : null;
            }
            catch (Exception) { return null; }
        }

        /// Клавиши игры, пока окно открыто (из Update).
        void NavUpdate()
        {
            HeroActions a = Actions() as HeroActions;
            if (a == null) return;
            int dir = a.Left.IsPressed ? DirLeft : a.Right.IsPressed ? DirRight : a.Up.IsPressed ? DirUp : a.Down.IsPressed ? DirDown : 0;
            bool fresh = a.Left.WasPressed || a.Right.WasPressed || a.Up.WasPressed || a.Down.WasPressed;
            if (dir == 0) heldDir = 0;
            else if (fresh || dir != heldDir) { heldDir = dir; nextRepeat = Time.unscaledTime + RepeatFirst; Step(dir); }
            else if (Time.unscaledTime >= nextRepeat) { nextRepeat = Time.unscaledTime + RepeatNext; Step(dir); }

            // подтверждение: кнопка меню игры или прыжок (чтобы плитки переключались пробелом, если прыжок на нём)
            // назад: «дополнительно» меню или удар
            if (a.MenuSubmit.WasPressed || a.Jump.WasPressed) { pendingAct = 1; navKeys = true; }
            else if (a.MenuExtra.WasPressed || a.Attack.WasPressed) { pendingAct = 2; navKeys = true; }
            // страницы окна листаются как страницы инвентаря игры. На клавиатуре это бывают [ и ], и если одна из них закрывает само окно, её пропускаем
            if ((a.PaneLeft.WasPressed || a.PaneRight.WasPressed) && !Input.GetKey(Host.WindowKey)) SetPage((page + (a.PaneLeft.WasPressed ? Pages - 1 : 1)) % Pages);
            // Escape в игре тоже «отмена», его уже разобрал Update: второй раз не считаем
            if (a.MenuCancel.WasPressed && !Input.GetKey(KeyCode.Escape))
            {
                if (pickSlot >= 0) { pickSlot = -1; navKeys = true; }
                else Close("cancel");
            }
        }

        void Step(int dir)
        {
            navKeys = true;
            if (navTiles.Count == 0) return;
            int cur = -1;
            for (int i = 0; i < navTiles.Count; i++)
                if (navTiles[i].Kind == selKind && navTiles[i].Index == selIndex) { cur = i; break; }
            if (cur < 0)
            {
                // ничего не выбрано: самая левая верхняя плитка
                int first = 0;
                for (int i = 1; i < navTiles.Count; i++)
                {
                    Rect r = navTiles[i].Box, f = navTiles[first].Box;
                    if (r.y + r.x * 0.5f < f.y + f.x * 0.5f) first = i;
                }
                selKind = navTiles[first].Kind; selIndex = navTiles[first].Index;
                return;
            }
            var boxes = new List<Rect>(navTiles.Count);
            for (int i = 0; i < navTiles.Count; i++) boxes.Add(navTiles[i].Box);
            int next = Nearest(navTiles[cur].Box, dir, boxes, cur);
            if (next >= 0) { selKind = navTiles[next].Kind; selIndex = navTiles[next].Index; }
        }

        /// В начале рисования: новый кадр — новый список плиток; сдвинули мышь — выбирает мышь.
        void NavBegin()
        {
            Event e = Event.current;
            if (e.type != EventType.Repaint) return;
            navTiles.Clear();
            navTiles.AddRange(navDrawing);
            navDrawing.Clear();
            if (lastMouse.x >= 0f && (e.mousePosition - lastMouse).sqrMagnitude > 4f) navKeys = false;
            lastMouse = e.mousePosition;
        }

        /// Каждая плитка при рисовании: запомнить её место; если она выбрана клавишами и нажато действие — вернуть его.
        int NavTileDrawn(Rect box, int kind, int index, bool enabled)
        {
            Event e = Event.current;
            if (e.type != EventType.Repaint) return 0;
            navDrawing.Add(new NavTile { Kind = kind, Index = index, Box = box });
            if (pendingAct == 0 || kind != selKind || index != selIndex) return 0;
            int act = pendingAct;
            pendingAct = 0;
            return enabled ? act : 0;
        }

        /// Выбрана ли плитка клавишами (тогда вокруг неё уголки, как курсор в инвентаре игры).
        bool NavShows(int kind, int index) { return navKeys && kind == selKind && index == selIndex; }

        /// Мышь выбирает, только если ею двигали после клавиш.
        bool MouseSelects { get { return !navKeys; } }
    }
}
