// ============================================================================
//  LoadoutMusic.cs: страница «Музыка» в окне снаряжения: что играет в Атриуме, Зале и комнате отдыха.
//  Слева три комнаты, в середине темы игры в два столбца, справа описание. Нажал на комнату, потом на тему.
//  В комнате мода выбранная тема сразу звучит, а когда страницу закрыли, возвращается тема той комнаты, где стоит Хорнет.
//  Страницы переключают вкладки сверху или кнопки страниц инвентаря игры. Сама музыка в HallMusic.cs.
// ============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace SymphonyLoader.Loadout
{
    internal sealed partial class Window
    {
        const int PageGear = 0, PageMusic = 1, PageExit = 2, Pages = 3;
        const float DivRooms = 500f;   // линия между комнатами и темами: левее, чем на первой странице, чтобы названия мест влезли
        const float RoomH = 104f, RoomGap = 26f, ThemeH = 48f;

        int page;
        int musicRoom;              // для какой комнаты выбираем
        bool musicTouched;          // тему меняли: при закрытии вернуть музыку комнаты
        readonly List<int> themeRows = new List<int>();   // номера тем, которые есть в этой копии игры

        void MusicOpened()
        {
            musicTouched = false;
            if (page == PageMusic) EnterMusic();
        }

        void MusicClosed()
        {
            if (musicTouched) Host.ListenOver();
            musicTouched = false;
        }

        void SetPage(int to)
        {
            if (to == page) return;
            MusicClosed();
            page = to;
            catching = false;   // ExitKey.cs
            status = "";
            pickSlot = -1;
            if (page == PageMusic) EnterMusic();
            else if (page == PageExit) { selKind = KindExit; selIndex = ExitSwitch; }
            else { selKind = KindTab; selIndex = PageGear; }
        }

        void EnterMusic()
        {
            musicRoom = Mathf.Max(0, Host.MusicRoomNow);
            themeRows.Clear();
            for (int i = 0; i < Host.Themes.Length; i++)
                if (Host.ThemeInGame(Host.Themes[i])) themeRows.Add(i);
            selKind = KindRoom;
            selIndex = musicRoom;
        }

        static string RoomName(int room)
        {
            return room == 0 ? L.T("Атриум", "Atrium") : room == 1 ? L.T("Зал", "Hall") : L.T("Комната отдыха", "Rest room");
        }

        /// Надпись, которую можно выбрать мышью и клавишами игры. on — яркая (выбранная страница, комната, тема). Возвращает true, если нажали.
        bool TextTile(Rect box, string text, GUIStyle style, bool on, int kind, int index)
        {
            Event e = Event.current;
            bool hover = box.Contains(e.mousePosition);
            if (hover) { hoverKind = kind; hoverIndex = index; }
            bool hit = NavTileDrawn(box, kind, index, true) == 1;
            if (hover && e.type == EventType.MouseDown && e.button == 0) { hit = true; e.Use(); }
            bool lit = hover && MouseSelects || NavShows(kind, index);
            Tint(on ? 1f : lit ? 0.85f : 0.5f);
            GUI.Label(box, text, style);
            if (NavShows(kind, index)) SelectCorners(box);
            Tint(1f);
            return hit;
        }

        void DrawTabs()
        {
            int to = -1;
            if (TextTile(R(70f, frameTop + 4f, 200f, 40f), L.T("Снаряжение", "Gear"), Theme.PaneName, page == PageGear, KindTab, PageGear)) to = PageGear;
            if (TextTile(R(296f, frameTop + 4f, 120f, 40f), L.T("Музыка", "Music"), Theme.PaneName, page == PageMusic, KindTab, PageMusic)) to = PageMusic;
            if (TextTile(R(442f, frameTop + 4f, 120f, 40f), L.T("Выход", "Exit"), Theme.PaneName, page == PageExit, KindTab, PageExit)) to = PageExit;
            // смена страницы между проходами рисования IMGUI ничего не ломает: своих полей ввода у окна нет
            if (to >= 0) SetPage(to);
        }

        void DrawMusic()
        {
            float dy = RY(262f), dh = (940f - 262f) * RefK;
            Divider(DivRooms, dy, dh);
            Divider(DivX2, dy, dh);

            // комнаты
            float ry = dy + (dh - (3f * RoomH + 2f * RoomGap)) / 2f;
            for (int i = 0; i < 3; i++)
            {
                float y = ry + i * (RoomH + RoomGap);
                bool on = i == musicRoom;
                if (on)
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.07f * fade);
                    GUI.DrawTexture(R(90f, y, DivRooms - 120f, RoomH), Theme.Plain);
                    Tint(1f);
                }
                if (TextTile(R(90f, y, DivRooms - 120f, RoomH), "", Theme.PaneName, on, KindRoom, i)) musicRoom = i;
                Tint(on ? 1f : 0.6f);
                GUI.Label(R(90f, y + 12f, DivRooms - 120f, 44f), RoomName(i), Theme.PaneTitle);
                Tint(on ? 0.85f : 0.5f);
                GUI.Label(R(90f, y + 60f, DivRooms - 120f, 32f), Host.ThemeName(Host.RoomTheme(i)), Theme.SmallCenter);
                Tint(1f);
            }

            // темы в два столбца
            float x = DivRooms + 30f, half = (DivX2 - DivRooms - 60f) / 2f;
            int rows = (themeRows.Count + 1) / 2;
            // строк больше, чем влезает при обычной высоте: сжать, чтобы список остался на одной странице
            float rowH = Mathf.Min(ThemeH, dh / Mathf.Max(1, rows)), pad = rowH < ThemeH ? 1f : 4f;
            float ty = dy + (dh - rows * rowH) / 2f;
            Plugin.Theme now = Host.RoomTheme(musicRoom);
            if (themeRows.Count == 0)
                GUI.Label(R(x, dy, 2f * half, 60f), L.T("Темы игры не нашлись", "The themes of the game were not found"), Theme.SmallCenter);
            for (int i = 0; i < themeRows.Count; i++)
            {
                Plugin.Theme t = Host.Themes[themeRows[i]];
                bool on = t == now;
                float cx = x + (i / rows) * half, cy = ty + (i % rows) * rowH;
                if (on) GUI.DrawTexture(R(cx + 2f, cy + rowH / 2f - 9f, 18f, 18f), Theme.OrnamentDiamond, ScaleMode.ScaleToFit, true);
                if (TextTile(R(cx + 26f, cy + pad, half - 30f, rowH - 2f * pad), Host.ThemeName(t), Theme.PaneName, on, KindTheme, themeRows[i]))
                {
                    Host.ChooseTheme(musicRoom, t);
                    musicTouched = true;
                }
            }
        }

        void DrawMusicInfo()
        {
            string title, text;
            DescribeMusic(out title, out text);
            GUI.Label(R(InfoX, RY(285f) - 20f, InfoW, 44f), title, Theme.PaneTitle);
            GUI.Label(R(InfoX + 6f, RY(342f) - 17f, InfoW - 12f, 420f), text, Theme.PaneText);
        }

        void DescribeMusic(out string title, out string text)
        {
            title = L.T("Музыка", "Music");
            text = L.T("Что играет в комнатах мода. Слева комната, в середине тема из игры.",
                       "What plays in the rooms of the mod. Pick a room on the left, then a theme of the game.");
            if (selKind == KindRoom && selIndex >= 0 && selIndex < 3)
            {
                title = RoomName(selIndex);
                text = L.T("Сейчас: ", "Now: ") + Host.ThemeName(Host.RoomTheme(selIndex)) + "." + Save
                     + L.T("Нажми на комнату, потом на тему.", "Click the room, then a theme.");
            }
            else if (selKind == KindTheme && selIndex >= 0 && selIndex < Host.Themes.Length)
            {
                Plugin.Theme t = Host.Themes[selIndex];
                title = Host.ThemeName(t);
                string where = "";
                for (int i = 0; i < 3; i++) if (Host.RoomTheme(i) == t) where += (where.Length > 0 ? ", " : "") + RoomName(i);
                text = (where.Length > 0 ? L.T("Стоит: ", "Set for: ") + where + "." + Save : "")
                     + L.T("Нажми, чтобы поставить. Комната: ", "Click to set. Room: ") + RoomName(musicRoom) + "." + Save
                     + (Host.MusicRoomNow >= 0
                        ? L.T("Тема сразу зазвучит. Закроешь окно, вернётся музыка этой комнаты.", "It plays at once. Close the window and the music of this room is back.")
                        : L.T("Услышишь её, когда войдёшь в комнату.", "You will hear it when you enter the room."));
            }
        }
    }
}
