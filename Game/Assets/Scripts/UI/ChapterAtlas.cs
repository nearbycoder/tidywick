using System;
using UnityEngine;
using UnityEngine.UI;

namespace Tidywick
{
    public sealed partial class TidywickGame
    {
        const int ChaptersPerBook = 10;
        int book;
        int BookCount => (island.chapters.Length + ChaptersPerBook - 1) / ChaptersPerBook;
        Sheet beforeChapters, beforeRooms;
        string lockedMessage;

        void OpenRooms()
        {
            beforeRooms = sheet;
            browseChapter = CurrentChapter;
            Browse(0);
        }

        void Browse(int step)
        {
            browseChapter = (browseChapter + step + island.chapters.Length) % island.chapters.Length;
            lockedMessage = null;
            Show(Sheet.Rooms);
        }

        void OpenChapters()
        {
            beforeChapters = sheet;
            book = browseChapter / ChaptersPerBook;
            Show(Sheet.Chapters);
        }

        void OpenLibrary()
        {
            beforeRooms = sheet;
            browseChapter = CurrentChapter;
            OpenChapters();
        }

        void BrowseBook(int step)
        {
            book = (book + step + BookCount) % BookCount;
            Show(Sheet.Chapters);
        }

        void DrawChapters()
        {
            Rect r = wide ? SheetRect(1570, 1208) : SheetRect(958, 1626);
            Binding(modal, r, .89f);
            int first = book * ChaptersPerBook;
            int n = Math.Min(ChaptersPerBook, island.chapters.Length - first);
            Rect chart = At(r, 49, 260, r.width - 88, r.height - 321);
            PaperPage(modal, Pad(chart, 16), .64f);
            modal.Cover("chart", chart, .5f, .55f);
            modal.Badge(Pin.Compass, Box(r.x + 121, r.y + 91, 127), -15);
            Raised(modal, "Chapter map", At(r, 203, 34, r.width - 520, 107), 59, Cream, Night, Face.Title,
                TextAnchor.MiddleLeft);
            Button(modal, At(r, r.width - 337, 47, 244, 90), "Songs", () =>
                OpenSongs(browseChapter / ChaptersPerBook == book ? browseChapter : first), Enamel.Teal, Pin.Music, 34);
            CloseAt(r, () => Show(beforeChapters));
            float tabWidth = Mathf.Min(495, (r.width - 125) / BookCount);
            float step = tabWidth + 21;
            for (int i = 0; i < BookCount; i++)
            {
                int page = i;
                bool active = i == book;
                float x = r.center.x + 4 + (i - (BookCount - 1) / 2f) * step - tabWidth / 2;
                var tab = new Rect(x, r.y + 147, tabWidth, 95);
                string label = i == 0 ? "Around the island" : i == 1 ? "Beyond the bay" : $"Book {i + 1}";
                Button(modal, tab, label, () => BrowseBook(page - book), active ? Enamel.Orange : Enamel.Ivory, null, 36);
                if (active) modal.Badge(Pin.Tack, Box(tab.x + 22, tab.y + 18, 62), -6);
            }
            int across = wide ? 5 : 2;
            int down = ChaptersPerBook / across;
            float w = (chart.width - 27) / across;
            float h = (chart.height - 37) / down;
            var stops = new Rect[n];
            for (int i = 0; i < n; i++)
            {
                // Wind back the other way at each edge, like a ferry route.
                int row = i / across;
                int col = row % 2 == 0 ? i % across : across - 1 - (i % across);
                float offset = (col + row) % 2 == 0 ? -1 : 1;
                stops[i] = At(chart, 14 + col * w + (wide ? 0 : offset * 16),
                    18 + row * h + (wide ? offset * 34 : offset * 12), w, h);
            }
            for (int i = 1; i < n; ++i) SeaRoute(stops[i - 1], stops[i]);
            for (int i = 0; i < n; ++i) Port(stops[i], first + i);
        }

        void SeaRoute(Rect from, Rect to)
        {
            Vector2 a = from.center - Vector2.up * 29;
            Vector2 b = to.center - Vector2.up * 29;
            bool vertical = Mathf.Abs(b.y - a.y) > Mathf.Abs(b.x - a.x);
            int count = Mathf.CeilToInt(Vector2.Distance(a, b) / 26);
            for (int step = 1; step < count; step++)
            {
                float u = (float)step / count;
                if (u < .19f || u > .81f) continue;
                Vector2 p = Vector2.Lerp(a, b, u);
                if (vertical) p.x += (a.x > width / 2 ? -1 : 1) * Mathf.Sin(u * Mathf.PI) * (wide ? 128 : 179);
                else p.y += Mathf.Sin(2 * u * Mathf.PI) * 31;
                modal.Shape(Box(p.x, p.y, 11), C(0x165F63, .74f), 6);
            }
        }

        void Port(Rect stop, int index)
        {
            int start = modal.Cursor;
            bool active = index == browseChapter;
            int stars = save.ChapterStars(index);
            float d = wide ? 221 : 166;
            float cy = stop.center.y - (wide ? 41 : 27);
            Rect icon = Box(stop.center.x, cy, d);
            Rect name = At(stop, wide ? 8 : 31, stop.height / 2 + (wide ? 57 : 52), stop.width - (wide ? 16 : 62), wide ? 77 : 72);
            modal.Shape(new Rect(icon.x + 10, icon.yMax - 37, d - 20, 34), C(0x0C5961, .23f), 17);
            modal.Landmark(index, icon);
            if (active)
            {
                Sign(modal, name, Enamel.Navy);
                Raised(modal, island.chapters[index].name, Across(name, 0, name.height, 32), 34, Cream, Night);
            }
            else
            {
                PaperPage(modal, name, .32f);
                modal.Label(island.chapters[index].name, Across(name, -1, name.height, 20), 34, Ink, Face.Bold);
            }
            float l = wide ? 98 : 134;
            var num = Box(icon.center.x - l, cy - d * .286f, 64);
            modal.Shape(Pad(num, 3), Brass, 34);
            modal.Shape(num, active ? Red : Sea, 32);
            modal.Label((index + 1).ToString(), num, 31, Cream, Face.Bold);
            if (stars > 0)
            {
                var badge = Box(icon.center.x + l, cy - d * .31f, 74);
                modal.Picture("star", badge, angle: 7);
                if (stars < Island.ChapterSize)
                {
                    var count = Shift(badge, 0, 60);
                    modal.Shape(new Rect(count.x - 3, count.y + 14, 80, 46), Sea, 22);
                    modal.Label($"{stars}/6", count, 28, Cream, Face.Bold);
                }
            }
            Register(Pad(stop, -3), () => { browseChapter = index; Browse(0); }, $"Chapter {index + 1}. {island.chapters[index].name}. {stars} of 6 stars.", modal.Since(start));
        }

        RawImage Preview(Room room, int index, Rect crop)
        {
            int i = index % Island.ChapterSize;
            Texture2D texture = CanvasKit.Art("preview-" + room.chapter.key);
            float ratio = (crop.width / crop.height) / (texture.width * .5f / (texture.height / 3f));
            float w = Mathf.Min(1, ratio) * .498f;
            float h = Mathf.Min(1, 1 / ratio) * .331f;
            Rect uv = new Rect(.25f + (i % 2) * .5f - w / 2, (2.5f - i / 2) / 3f - h / 2, w, h);
            return modal.Picture("preview-" + room.chapter.key, crop, uv: uv);
        }

        void DrawRooms()
        {
            Rect r = wide ? SheetRect(1494, 1154) : SheetRect(944, 1474);
            Binding(modal, r, 1.04f);
            CloseAt(r, () => Show(beforeRooms));
            Button(modal, At(r, 65, 46, 268, 97), "Map", OpenChapters, Enamel.Ivory, Pin.Map, 36);
            modal.Label($"CHAPTER {browseChapter + 1} OF {island.chapters.Length}",
                At(r, 361, 49, r.width - 491, 86), 32, Brass, Face.Bold, TextAnchor.MiddleRight);
            Rect paper = At(r, 62, 175, r.width - 113, r.height - 391);
            PaperPage(modal, paper, .67f);
            PageTurn(Box(paper.x + 83, paper.y + 90, 94), false, () => Browse(-1));
            PageTurn(Box(paper.xMax - 83, paper.y + 90, 94), true, () => Browse(1));
            var chapter = island.chapters[browseChapter];
            modal.Label(chapter.name, Across(paper, 34, 108, 139), 57, Ink, Face.Title);
            int first = browseChapter * Island.ChapterSize;
            int across = wide ? 3 : 2;
            float w = (paper.width - 53) / across;
            float h = (paper.height - 207) / (Island.ChapterSize / across);
            for (int i = 0; i < Island.ChapterSize; i++)
            {
                Rect cell = At(paper, 27 + i % across * w, 166 + i / across * h, w, h);
                Photo(Pad(cell, -13), first + i);
            }
            bool complete = save.ChapterStars(browseChapter) == Island.ChapterSize;
            int nextRoom = save.ResumeIndex(browseChapter);
            float y = r.height - 180;
            if (lockedMessage == null)
            {
                Button(modal, At(r, 68, y - 7, 336, 114), $"{save.ChapterStars(browseChapter)} / 6 stars",
                    () => OpenSongs(browseChapter), Enamel.Teal, Pin.Music, 34);
            }
            else modal.Label(lockedMessage, At(r, 81, y - 6, r.width - 628, 126), 32, Cream,
                Face.Bold, TextAnchor.MiddleLeft, true);
            Button(modal, At(r, r.width - 511, y - 7, 445, 114),
                complete ? "View ending" : save.pages[nextRoom].entered ? "Continue" : "Start chapter",
                complete ? (Action)(() => ShowEnding(browseChapter)) : () => StartChapter(browseChapter),
                Enamel.Orange, complete ? Pin.Music : Pin.Paw, 40);
        }

        void Photo(Rect r, int index)
        {
            var room = island.rooms[index];
            int start = modal.Cursor;
            var page = save.pages[index];
            bool open = save.CanVisit(index);
            float angle = index % 2 == 0 ? -1.6f : 1.6f;
            modal.Shape(Shift(Pad(r, 1), 2, 7), Shade, 7, angle: angle);
            modal.Shape(r, Color.white, 6, C(0xFFFDF1), angle);
            Rect crop = At(r, 12, 13, r.width - 24, r.height - 79);
            Preview(room, index, crop);
            if (!open)
            {
                modal.Shape(crop, C(0x112F3C, .48f));
                modal.Badge(Pin.Lock, Inside(crop, 83), -7);
            }
            Rect number = At(crop, 7, 9, 71, 55);
            modal.Shape(number, Ink, 12);
            modal.Label((index + 1).ToString(), number, 30, Cream, Face.Bold);
            Pasted(modal, At(r, r.width / 2 - 71, -13, 142, 35), index % 3, angle * 3);
            if (page.found) modal.Picture("star", At(r, r.width - 94, -11, 108, 108), angle: 8);
            if (!page.Solved && page.entered)
            {
                var badge = At(crop, crop.width - 190, crop.height - 65, 191, 66);
                Sign(modal, badge, Enamel.Teal);
                modal.Label("Continue", Across(badge, -1, 65, 28), 29, White, Face.Bold);
            }
            modal.Label(room.name, Across(r, r.height - 65, 59, 13), 35, open ? Ink : Muted, Face.Bold);
            Register(r, () =>
            {
                if (!open)
                {
                    lockedMessage = $"Finish {island.rooms[index - 1].name} to unlock this room.";
                    dirty = true;
                }
                else if (page.found) { memory = index; Show(Sheet.Memory); }
                else Visit(index);
            }, $"Room {index + 1}. {room.name}. " + (open ? page.found ? "Found" : "Open" : "Locked"), modal.Since(start));
        }
    }
}
