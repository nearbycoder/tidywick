using System;
using UnityEngine;

namespace Tidywick
{
    public sealed partial class TidywickGame
    {
        void DrawCover()
        {
            bool vertical = width / height < 1.12f;
            float cx = width * (vertical ? .5f : .286f);
            float cy = height * (vertical ? .18f : .33f);
            float size = Mathf.Min(vertical ? width * .83f : width * .455f, vertical ? 850 : 965);
            table.Cover(vertical ? "portrait" : "hero", full, vertical ? .5f : .42f, .18f);
            panel.Picture("title", new Rect(cx - size / 2, cy - size / 6, size, size / 3));
            float buttonTop = cy + size / 6 + (vertical ? 54 : 38);
            string action = save.atEnding ? "Ending" : Current.entered ? "Continue" : "Play";
            Button(panel, new Rect(cx - 211, buttonTop, 422, 123), action, Continue, true, Mark.Play, 48);
            Button(panel, new Rect(cx - 193, buttonTop + 162, 386, 97), "All rooms", OpenLibrary, false, Mark.Rooms, 38, true);
            RoundButton(panel, Box(width - 87, 83, 110), Mark.Settings, OpenMenu);
        }

        void DrawFinale()
        {
            var chapter = island.chapters[CurrentChapter];
            var painting = CurrentChapter != 0 && endingImage ? endingImage : CanvasKit.Art("dusk");
            bool vertical = width / height < 1.12f;
            bool complete = save.Stars == island.rooms.Length;
            if (vertical)
            {
                table.Shape(full, C(0x102E4B), 0, C(0x1E5564));
                table.Cover(painting, new Rect(0, 0, width, height * .55f), .74f, .44f);
            }
            else table.Cover(painting, full, .71f);
            Rect r = vertical ? new Rect((width - 905) / 2, height * .52f, 905, 686)
                : new Rect(Mathf.Max(55, width * .045f), height - 686, 815, 619);
            Card(panel, r);
            panel.Label(chapter.name.ToUpperInvariant(), At(r, 0, 41, r.width, 44), 30, Teal, Face.Bold);
            panel.Label(chapter.ending, At(r, 0, 96, r.width, 88), chapter.ending.Length > 15 ? 58 : 66, Ink, Face.Title);
            panel.Label(chapter.caption, At(r, 60, 189, r.width - 120, 179), 34, Ink, Face.Body, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < Island.ChapterSize; i++)
            {
                int note = ChapterStart + i;
                Rect star = Box(r.center.x + (i - 2.5f) * 100, r.y + 421, 89);
                panel.Picture("star", star, angle: i % 2 == 0 ? -9 : 9);
                Register(star, () => score.Arrive(note));
            }
            Button(panel, At(r, 37, r.height - 124, r.width * .46f - 54, 89),
                complete ? "All songs" : "Hear song", () => score.Song(complete ? 0 : ChapterStart, complete ? island.rooms.Length : Island.ChapterSize),
                false, Mark.Music, 33);
            Button(panel, At(r, r.width * .46f + 10, r.height - 124, r.width * .54f - 46, 89),
                complete ? "Chapters" : "Next chapter", PlayNextChapter, true, complete ? Mark.Rooms : Mark.Next, 34);
            if (vertical && height - r.yMax > 178)
            {
                float y = (height + r.yMax) * .5f;
                int next = save.NextChapter(CurrentChapter);
                string label = next < 0 ? "ALL STARS FOUND" : $"NEXT STOP   •   CHAPTER {next + 1}";
                string place = next < 0 ? "Welcome home, Fig" : island.chapters[next].name;
                panel.Label(label, new Rect(r.x, y - 60, r.width, 44), 28, C(0xFFDB86), Face.Bold);
                panel.Label(place, new Rect(r.x, y - 14, r.width, 71), 48, Cream, Face.Title);
            }
            RoundButton(panel, Box(81, 80, 110), Mark.Home, () => { score.StopSong(); StartView(View.Cover); });
            RoundButton(panel, Box(width - 81, 80, 110), Mark.Settings, OpenMenu);
            RoundButton(panel, Box(width - 81, 224, 110), Mark.Rooms, OpenRooms);
        }

        Rect SheetRect(float w, float h) => new Rect((width - w) / 2, (height - h) / 2, w, h);

        void DrawSheet()
        {
            modal.Shape(full, C(0x113D3F, .59f));
            switch (sheet)
            {
                case Sheet.Menu: DrawMenu(); break;
                case Sheet.How: DrawGuide(); break;
                case Sheet.Rooms: DrawRooms(); break;
                case Sheet.Chapters: DrawChapters(); break;
                case Sheet.Restart: DrawConfirm(); break;
                default: DrawStory(); break;
            }
        }

        void CloseAt(Rect r, Action act) => RoundButton(modal, Box(r.xMax - 78, r.y + 76, 90), Mark.Close, act);

        void DrawStory()
        {
            bool found = sheet != Sheet.Intro;
            bool reviewing = sheet == Sheet.Memory;
            int index = reviewing ? memory : save.current;
            Room room = island.rooms[index];
            Rect r = SheetRect(865, found ? 882 : 772);
            Card(modal, r, 58);
            Rect token = Box(r.center.x, r.y + 38, 226);
            modal.Shape(Pad(token, 14), Cream, 150);
            modal.Picture(found ? "star" : "fig", token, angle: found ? -8 : 4);
            modal.Label($"ROOM {index + 1}   /   {room.time.ToUpperInvariant()}", At(r, 0, 175, r.width, 52), 33, Teal, Face.Bold);
            modal.Label(found ? room.note : room.name, At(r, 0, 246, r.width, 93), 60, Ink, Face.Title);
            modal.Label(found ? room.discovery : room.introduction, At(r, 66, 355, r.width - 132, 211), 39,
                Ink, Face.Body, TextAnchor.MiddleCenter, true);
            if (found)
            {
                int start = index / Island.ChapterSize * Island.ChapterSize;
                for (int i = 0; i < Island.ChapterSize; i++)
                {
                    int star = start + i;
                    Rect badge = Box(r.center.x + (i - 2.5f) * 92, r.y + 636, 75);
                    if (save.pages[star].found)
                    {
                        modal.Picture("star", badge);
                        Register(badge, () => score.Arrive(star));
                    }
                    else modal.Icon(Mark.Star, Inside(badge, 51), Line);
                }
                if (reviewing)
                {
                    CloseAt(r, () => Show(Sheet.Rooms));
                    Button(modal, At(r, 70, 730, 331, 102), "Hear note", () => score.Arrive(index), false, Mark.Music, 35);
                    Button(modal, At(r, 432, 730, 365, 102), save.pages[index].replaying ? "Continue" : "Replay",
                        () => Visit(index, !save.pages[index].replaying), true, Mark.Play, 37);
                }
                else
                {
                    Button(modal, At(r, 60, 725, 271, 103), "Rooms", OpenRooms, false, Mark.Rooms, 35, true);
                    Button(modal, At(r, 359, 725, 447, 103), (index + 1) % Island.ChapterSize == 0 ? "Hear the song" : "Next room",
                        Advance, true, Mark.Next, 41);
                }
            }
            else
            {
                Button(modal, At(r, 164, 605, 537, 109), index == 0 ? "Let’s tidy" : "Start room", BeginRoom, true, Mark.Play, 43);
                CloseAt(r, BeginRoom);
            }
        }

        void DrawMenu()
        {
            bool playing = view == View.Game;
            Rect r = SheetRect(850, playing ? 1102 : 869);
            Card(modal, r, 56);
            CloseAt(r, () => Show(Sheet.None));
            modal.Label(playing ? "Take a break" : "Settings", At(r, 0, 44, r.width, 106), 61, Ink, Face.Title);
            Switch(r, 184, "Music", Mark.Music, !save.quiet, () => { save.quiet = !save.quiet; score.Sync(); });
            Switch(r, 313, "Sound effects", save.silent ? Mark.Mute : Mark.Audio, !save.silent, () => save.silent = !save.silent);
            Switch(r, 442, "Reduce motion", Mark.Motion, save.still, () => save.still = !save.still);
            Button(modal, At(r, 53, 602, 356, 91), "How to play", Help, false, Mark.Help, 33, true);
            Button(modal, At(r, 441, 602, 356, 91), "Rooms", OpenRooms, false, Mark.Rooms, 34, true);
            if (playing)
            {
                Button(modal, At(r, 53, 733, 356, 91), "Restart", () => Show(Sheet.Restart), false, Mark.Restart, 34, true);
                Button(modal, At(r, 441, 733, 356, 91), "Title", () => StartView(View.Cover), false, Mark.Home, 34, true);
                modal.Label(unsaved ? "This session only" : "Progress saved on this device", At(r, 0, 857, r.width, 60), 29, Muted);
            }
            Button(modal, At(r, 147, r.height - 148, 556, 101), playing ? "Resume" : "Done", () => Show(Sheet.None), true, playing ? Mark.Play : Mark.Check, 41);
        }

        void Switch(Rect r, int y, string words, Mark icon, bool on, Action toggle)
        {
            Rect row = At(r, 55, y, r.width - 110, 109);
            modal.Shape(row, Sand, 31);
            modal.Icon(icon, At(row, 28, 23, 62, 62), Ink);
            modal.Label(words, At(row, 115, 0, 410, 109), 39, Ink, Face.Bold, TextAnchor.MiddleLeft);
            Rect rail = At(row, row.width - 157, 20, 129, 69);
            modal.Shape(rail, on ? Green : C(0x927F64), 35);
            modal.Shape(Box(rail.x + (on ? 94 : 35), rail.center.y, 54), Cream, 27);
            modal.Icon(on ? Mark.Check : Mark.Close, Box(rail.x + (on ? 35 : 94), rail.center.y, 37), White);
            Register(row, () => { toggle(); Persist(); dirty = true; });
        }

        void DrawGuide()
        {
            Rect r = SheetRect(881, 1089);
            Card(modal, r, 59);
            CloseAt(r, () => Show(returnTo));
            modal.Label("How to play", At(r, 0, 39, r.width, 122), 65, Ink, Face.Title);
            Explain(r, 196, "gull", "Fill either list", "Tap a matching item in the room. A new list opens when all three are packed.");
            Explain(r, 403, "basket", "Lift the top item", "Stash other things in your basket. Tap one there to put it back. A full basket is safe.");
            Explain(r, 610, "fig", "Ask Fig", "Tap a list picture for a clue, or use Hint. Zoom in, then drag to look around.");
            modal.Label(wide ? "U   Undo      H   Hint      + / −   Zoom      Esc   Menu" : "Clear the room to find a singing star.",
                At(r, 12, 832, r.width - 24, 55), 31, Muted, Face.Bold);
            Button(modal, At(r, 198, 933, 485, 102), "Got it", () => Show(Sheet.None), false, Mark.Check, 42);
        }

        void Explain(Rect r, float y, string picture, string title, string words)
        {
            modal.Picture(picture, At(r, 50, y + 17, 143, 143));
            modal.Label(title, At(r, 217, y, 595, 55), 41, Ink, Face.Title, TextAnchor.MiddleLeft);
            modal.Label(words, At(r, 217, y + 63, 605, 131), 33, Ink, Face.Body, TextAnchor.UpperLeft, true);
        }

        void DrawConfirm()
        {
            Rect r = SheetRect(840, 516);
            Card(modal, r);
            modal.Label("Restart this room?", At(r, 0, 67, r.width, 90), 56, Ink, Face.Title);
            modal.Label("This puts every item back. You’ll keep your stars and other rooms.", At(r, 65, 170, 710, 142), 37, Ink, Face.Body, TextAnchor.MiddleCenter, true);
            Button(modal, At(r, 64, 351, 335, 103), "Cancel", () => Show(Sheet.Menu), false, null, 38, true);
            Button(modal, At(r, 436, 351, 340, 103), "Restart", () => Visit(save.current, true), true, Mark.Restart, 36);
        }

        Sheet beforeRooms;
        void OpenRooms()
        {
            beforeRooms = sheet;
            browseChapter = CurrentChapter;
            Show(Sheet.Rooms);
        }

        void Browse(int step)
        {
            browseChapter = (browseChapter + step + island.chapters.Length) % island.chapters.Length;
            Show(Sheet.Rooms);
        }

        void DrawRooms()
        {
            Rect r = SheetRect(926, 1214);
            Card(modal, r, 57);
            CloseAt(r, () => Show(beforeRooms));
            Button(modal, At(r, 43, 32, 292, 81), "Chapters", OpenChapters, false, Mark.Book, 34, true);
            modal.Picture("star", At(r, 421, 31, 72, 72), angle: -8);
            modal.Label($"{save.Stars} / {island.rooms.Length}", At(r, 508, 35, 235, 73), 37, Teal, Face.Bold, TextAnchor.MiddleLeft);
            RoundButton(modal, At(r, 47, 136, 87, 87), Mark.Back, () => Browse(-1), false);
            RoundButton(modal, At(r, 792, 136, 87, 87), Mark.Next, () => Browse(1), false);
            var chapter = island.chapters[browseChapter];
            modal.Label(chapter.name, At(r, 139, 130, 648, 97), 50, Ink, Face.Title);
            int first = browseChapter * Island.ChapterSize;
            for (int i = 0; i < Island.ChapterSize; i++)
            {
                int index = first + i;
                var room = island.rooms[index];
                bool unlocked = save.CanVisit(index), found = save.pages[index].found;
                Rect box = At(r, 51 + i % 2 * 423, 252 + i / 2 * 271, 399, 245);
                modal.Shape(Shift(box, 0, 4), C(0xC6A777), 27);
                modal.Shape(box, Sand, 27);
                var crop = At(box, 8, 8, 383, 177);
                modal.Picture("preview-" + chapter.key, crop, uv: new Rect(i % 2 * .5f, (2 - i / 2) / 3f, .5f, 1f/3));
                if (!unlocked)
                {
                    modal.Shape(crop, C(0x183C42, .56f));
                    modal.Icon(Mark.Lock, Inside(crop, 65), Cream);
                }
                Rect number = At(crop, 9, 9, 62, 54);
                modal.Shape(number, Ink, 21);
                modal.Label((index + 1).ToString(), number, 29, Cream, Face.Bold);
                if (found) modal.Picture("star", At(box, 296, -6, 97, 97), angle: 12);
                if (!save.pages[index].Solved && save.pages[index].moves.Length > 0)
                {
                    Rect badge = At(box, 208, 121, 175, 56);
                    modal.Shape(badge, Teal, 28);
                    modal.Label("Continue", badge, 29, White, Face.Bold);
                }
                modal.Label(room.name, At(box, 0, 185, box.width, 59), room.name.Length >= 15 ? 32 : 35, unlocked ? Ink : Muted, Face.Bold);
                if (unlocked) Register(box, () =>
                {
                    if (found) { memory = index; Show(Sheet.Memory); }
                    else Visit(index);
                });
            }
            modal.Label($"Chapter {browseChapter + 1} of {island.chapters.Length}", At(r, 48, 1083, 310, 74), 32, Teal, Face.Bold);
            if (save.ChapterStars(browseChapter) == Island.ChapterSize)
                Button(modal, At(r, 422, 1071, 448, 90), "View ending", () => ShowEnding(browseChapter), true, Mark.Music, 36);
            else
                Button(modal, At(r, 422, 1071, 448, 90),
                    save.pages[save.ResumeIndex(browseChapter)].entered ? "Continue" : "Start chapter",
                    () => StartChapter(browseChapter), true, Mark.Play, 36);
        }

        const int ChaptersPerBook = 10;
        int book;
        Sheet beforeChapters;
        int BookCount => (island.chapters.Length + ChaptersPerBook - 1) / ChaptersPerBook;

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
            Rect r = SheetRect(936, 1248);
            Card(modal, r, 57);
            RoundButton(modal, Box(r.xMax - 64, r.y + 55, 82), Mark.Close, () => Show(beforeChapters));
            int first = book * ChaptersPerBook;
            int end = Math.Min(first + ChaptersPerBook, island.chapters.Length);
            if (BookCount == 2)
            {
                modal.Label("Choose a chapter", At(r, 78, 8, 780, 89), 52, Ink, Face.Title);
                for (int part = 0; part < BookCount; part++)
                {
                    int page = part;
                    Rect tab = At(r, 47 + 432 * part, 107, 410, 76);
                    modal.Shape(tab, book == part ? Teal : Sand, 38);
                    modal.Label(part == 0 ? "Around the island" : "Beyond the bay", tab, 35,
                        book == part ? Cream : Ink, Face.Bold);
                    Register(tab, () => BrowseBook(page - book));
                }
            }
            else
            {
                modal.Label($"Book {book + 1} of {BookCount}", At(r, 78, 12, 780, 93), 52, Ink, Face.Title);
                RoundButton(modal, At(r, 49, 86, 87, 87), Mark.Back, () => BrowseBook(-1), false);
                RoundButton(modal, At(r, 708, 86, 87, 87), Mark.Next, () => BrowseBook(1), false);
                modal.Label($"Chapters {first + 1}–{end}", At(r, 143, 100, 562, 60), 32, Teal, Face.Bold);
            }
            for (int i = first; i < end; ++i)
            {
                int number = i;
                var chapter = island.chapters[i];
                int slot = i - first;
                Rect box = At(r, 40 + slot % 2 * 437, 197 + slot / 2 * 204, 418, 183);
                bool active = browseChapter == i;
                modal.Shape(Shift(box, 0, 5), active ? Deep : C(0xC6A777), 28);
                modal.Shape(box, active ? Teal : Sand, 28);
                Rect crop = At(box, 7, 7, box.width - 14, 113);
                modal.Picture("preview-" + chapter.key, crop, uv: new Rect(.002f, .764f, .496f, .202f));
                var progress = At(crop, crop.width - 122, 9, 113, 56);
                modal.Shape(progress, Ink, 27);
                modal.Picture("star", At(progress, 3, 1, 52, 52));
                modal.Label(save.ChapterStars(i) + "/6", At(progress, 48, 0, 59, progress.height), 27, White, Face.Bold);
                modal.Label(chapter.name, At(box, 0, 121, box.width, 58), 34, active ? Cream : Ink, Face.Bold);
                Register(box, () => { browseChapter = number; Show(Sheet.Rooms); });
            }
        }
    }
}
