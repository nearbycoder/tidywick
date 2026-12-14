using System;
using UnityEngine;

namespace Tidywick
{
    public sealed partial class TidywickGame
    {
        Rect SheetRect(float w, float h) => new Rect((width - w) / 2, (height - h) / 2, w, h);

        void DrawCover()
        {
            bool vertical = !wide;
            float x = vertical ? width / 2 : Mathf.Max(width * .285f, width / 2 - 600);
            float size = Mathf.Min(vertical ? width * .85f : width * .46f, vertical ? 890 : 979);
            float y = vertical ? Mathf.Min(height * .17f, height * .47f - 540) : height * .305f;
            y = Mathf.Max(size / 6 + 74, y);
            table.Cover(vertical ? "portrait" : "hero", full, vertical ? .5f : .45f, vertical ? .33f : .36f);
            panel.Picture("title", new Rect(x - size / 2, y - size / 6, size, size / 3));
            float first = y + size / 6 + (vertical ? 36 : 53);
            string label = save.atEnding ? "See ending" : Current.entered ? "Continue" : "Play";
            Button(panel, new Rect(x - 283, first, 566, 148), label, Continue, Enamel.Orange, Pin.Paw, 58);
            Button(panel, new Rect(x - 249, first + 169, 498, 120), "Chapter map", OpenLibrary, Enamel.Teal, Pin.Map, 44);
            if (Current.entered)
            {
                Rect marker = new Rect(x - 244, first + 315, 488, 79);
                PaperPage(panel, marker, .31f, -1);
                panel.Landmark(CurrentChapter, Box(marker.x + 36, marker.center.y - 5, 100));
                panel.Label($"No. {save.current + 1}   {island.rooms[save.current].name}",
                    At(marker, 91, 0, 365, 73), 33, Ink, Face.Bold);
                Register(marker, OpenRooms, "Choose a room");
            }
            Medallion(panel, Box(width - 80, 82, 110), Pin.Settings, OpenMenu);
        }

        void DrawFinale()
        {
            var chapter = island.chapters[CurrentChapter];
            var painting = CurrentChapter != 0 && endingImage ? endingImage : CanvasKit.Art("dusk");
            bool complete = save.Stars == island.rooms.Length;
            Rect r;
            if (wide)
            {
                table.Cover(painting, full, .71f);
                r = new Rect(Mathf.Max(62, width * .043f), height - 833, 836, 757);
            }
            else
            {
                table.Shape(full, Night, 0, C(0x133B50));
                float start = Mathf.Min(height - 877, height * .519f);
                table.Cover(painting, new Rect(full.x, full.y, full.width, start + 90 - full.y), .75f, .41f);
                r = new Rect((width - 918) / 2, start, 918, 775);
            }
            Binding(panel, Pad(r, 22), .96f, -2);
            PaperPage(panel, r, 1.06f);
            Pasted(panel, At(r, r.width / 2 - 115, -14, 230, 50), 2, -3);
            panel.Badge(Pin.Seal, Box(r.xMax - 57, r.y + 66, 143), 13);
            panel.Label(chapter.name.ToUpperInvariant(), Across(r, 69, 48, 100), 32, Teal, Face.Bold);
            panel.Label(chapter.ending, Across(r, 119, 92, 68), 60, Ink, Face.Title);
            panel.Label(chapter.caption, Across(r, 215, 195, 77), 36, Ink, Face.Body, TextAnchor.MiddleCenter, true);
            NoteString(panel, Across(r, 420, 96, 81), ChapterStart);
            panel.Label("Tap a star to play its note", Across(r, 519, 44, 54), 28, Toast, Face.Bold);
            float split = r.width * .46f;
            Button(panel, At(r, 47, r.height - 166, split - 55, 108),
                score.IsRinging ? "Stop" : save.silent ? "Sound off" : complete ? "All songs" : "Hear song", () =>
                {
                    if (score.IsRinging) score.StopSong();
                    else if (save.silent) OpenMenu();
                    else score.Song(complete ? 0 : ChapterStart, complete ? island.rooms.Length : Island.ChapterSize);
                    dirty = true;
                }, Enamel.Teal, Pin.Music, 36);
            Button(panel, At(r, split + 7, r.height - 166, r.width - split - 55, 108),
                complete ? "Chapters" : "Next chapter", PlayNextChapter, Enamel.Orange, complete ? Pin.Map : Pin.Boat, 37);
            if (!wide && height - r.yMax > 170)
            {
                float y = (height + r.yMax) / 2;
                int next = save.NextChapter(CurrentChapter);
                string label = next < 0 ? "ALL STARS FOUND" : $"NEXT STOP   •   CHAPTER {next + 1}";
                string place = next < 0 ? "Welcome home, Fig" : island.chapters[next].name;
                panel.Label(label, new Rect(r.x, y - 60, r.width, 44), 28, Brass, Face.Bold);
                panel.Label(place, new Rect(r.x, y - 15, r.width, 74), 48, Cream, Face.Title);
            }
            Medallion(panel, Box(81, 80, 118), Pin.Home, () => { score.StopSong(); StartView(View.Cover); });
            Medallion(panel, Box(width - 81, 80, 110), Pin.Settings, OpenMenu);
            Medallion(panel, Box(width - 81, 219, 118), Pin.Map, OpenLibrary);
        }

        void DrawSheet()
        {
            modal.Shape(full, C(0x072A32, .70f), 0, C(0x092B35, .78f));
            switch (sheet)
            {
                case Sheet.Menu: DrawMenu(); break;
                case Sheet.Songs: DrawSongs(); break;
                case Sheet.How: DrawGuide(); break;
                case Sheet.Rooms: DrawRooms(); break;
                case Sheet.Chapters: DrawChapters(); break;
                case Sheet.Restart: DrawConfirm(); break;
#if UNITY_IOS && !UNITY_EDITOR
                case Sheet.Basket: DrawBasketOffer(); break;
                case Sheet.Privacy: DrawPrivacy(); break;
#endif
                default: DrawStory(); break;
            }
        }

        void CloseAt(Rect r, Action act) =>
            Medallion(modal, Box(r.xMax - 37, r.y + 41, 107), Pin.Close, act);

        void NoteString(CanvasKit ui, Rect r, int first)
        {
            notesFirst = first;
            float step = r.width / Island.ChapterSize;
            ui.Shape(At(r, step / 2, r.height / 2, r.width - step, 6), C(0xAB7437), 3);
            ui.Shape(At(r, step / 2, r.height / 2, r.width - step, 3), Brass, 2);
            for (int i = 0; i < Island.ChapterSize; i++)
            {
                int note = first + i;
                Rect star = Box(r.x + (i + .5f) * step, r.center.y, Mathf.Min(r.height, step * .95f));
                if (save.pages[note].found)
                {
                    noteSpots[i] = star;
                    ui.Picture("star", star, angle: i % 2 == 0 ? -7 : 7);
                    Register(Inside(star, step), () => { score.StopSong(); score.Arrive(note); dirty = true; }, "Hear " + island.rooms[note].note);
                }
                else
                {
                    ui.Shape(Inside(star, 60), C(0xC49451), 31, C(0xF5DB9F));
                    ui.Icon(Mark.Star, Inside(star, 39), Cream);
                }
            }
        }

        void DrawStory()
        {
            bool found = sheet != Sheet.Intro;
            bool reviewing = sheet == Sheet.Memory;
            int index = reviewing ? memory : save.current;
            var room = island.rooms[index];
            int first = index / Island.ChapterSize * Island.ChapterSize;
            Rect page, photo, text;
            if (wide)
            {
                var journal = SheetRect(1484, 874);
                Binding(modal, journal, 1.05f, -1);
                page = At(journal, 669, 43, 773, 780);
                photo = At(journal, 80, 76, 540, 692);
                text = page;
            }
            else
            {
                page = SheetRect(907, 1170);
                Binding(modal, Pad(page, 20), 1.05f, -1.6f);
                photo = At(page, 89, 92, 725, 306);
                text = At(page, 21, 391, page.width - 42, 779);
            }
            PaperPage(modal, page, 1.08f);
            modal.Shape(Shift(Pad(photo, 16), 1, 10), Shade, 4, angle: -1.8f);
            modal.Shape(Pad(photo, 16), C(0xFFFEF6), 5, angle: -1.8f);
            var picture = reviewing ? Preview(room, index, photo) : modal.Cover(roomImage, photo, .5f, .065f);
            CanvasKit.Place(picture.rectTransform, photo, -1.8f);
            Pasted(modal, At(photo, photo.width * .5f - 105, -41, 210, 51), found ? 3 : 1, 4);
            var fig = Box(photo.xMax - (wide ? 98 : 85), photo.yMax - (wide ? 121 : 83), wide ? 338 : 260);
            if (!found && room.introduction.Contains("Pip"))
                modal.Picture("pip", new Rect(fig.x - 18, fig.y + 10, fig.width * 1.15f, fig.height * .96f), angle: 5);
            else modal.Fig(found ? Pose.Happy : Pose.Welcome, fig, 4);
            modal.Badge(found ? Pin.Seal : Pin.Letter, Box(photo.x + 25, photo.yMax - 12, wide ? 157 : 131), -14);
            string line = found ? $"ROOM {index + 1}   •   STAR {index - first + 1} OF 6" :
                $"ROOM {index + 1}   •   {room.time.ToUpperInvariant()}";
            modal.Label(line, Across(text, 62, 51, 75), 33, Teal, Face.Bold);
            modal.Label(found ? room.note : room.name, Across(text, 122, 91, 56), 61, Ink, Face.Title);
            modal.Label(found ? room.discovery : room.introduction, Across(text, 228, 204, 67),
                38, Ink, Face.Body, TextAnchor.MiddleCenter, true);
            float buttons = text.height - 176;
            if (found)
            {
                NoteString(modal, Across(text, 467, 95, 91), first);
                float split = text.width * .433f;
                Button(modal, At(text, 46, buttons, split - 57, 110), reviewing ? "Hear note" : "Rooms",
                    reviewing ? (Action)(() => score.Arrive(index)) : OpenRooms, Enamel.Teal, reviewing ? Pin.Music : Pin.Map, 36);
                Button(modal, At(text, split + 6, buttons, text.width - split - 59, 110),
                    reviewing ? save.pages[index].replaying ? "Continue" : "Replay" :
                    (index + 1) % Island.ChapterSize == 0 ? "Hear the song" : "Next room",
                    reviewing ? (Action)(() => Visit(index, !save.pages[index].replaying)) : Advance, Enamel.Orange,
                    reviewing ? Pin.Restart : (index + 1) % Island.ChapterSize == 0 ? Pin.Music : Pin.Paw, 40);
                if (reviewing) CloseAt(page, () => Show(Sheet.Rooms));
            }
            else
            {
                Divide(modal, Across(text, 439, 9, 97), C(0xDAB57A));
                modal.Label($"Match {board.Pieces.Length} items to the packing lists.", Across(text, 478, 71, 63),
                    34, Toast, Face.Bold);
                Button(modal, At(text, text.width * .5f - 261, buttons - 9, 522, 121),
                    index == 0 ? "Let’s tidy" : "Start room", BeginRoom, Enamel.Orange, Pin.Paw, 47);
                CloseAt(page, BeginRoom);
            }
        }

        void DrawMenu()
        {
            bool playing = view == View.Game;
            Rect r = SheetRect(870, playing ? 1122 : 932);
            Binding(modal, Pad(r, 22), 1, -1.7f);
            PaperPage(modal, r, 1.05f);
            modal.Fig(playing ? Pose.Rest : Pose.Curious, Box(r.x + 122, r.y + 48, 230), -6);
            CloseAt(r, () => Show(Sheet.None));
            modal.Label(playing ? "Take a break" : "Settings", At(r, 238, 65, 535, 90), 60, Ink, Face.Title);
            Switch(r, 190, "Music", Pin.Music, !save.quiet, () => { save.quiet = !save.quiet; score.Sync(); });
            Switch(r, 317, "Sound effects", Pin.Sound, !save.silent, () => save.silent = !save.silent);
            Switch(r, 444, "Reduce motion", Pin.Motion, save.still, () => save.still = !save.still);
            Button(modal, At(r, 66, 609, 358, 106), "How to play", Help, Enamel.Ivory, Pin.Help, 35);
            Button(modal, At(r, 445, 609, 358, 106), "Rooms", OpenRooms, Enamel.Ivory, Pin.Map, 36);
            if (playing)
            {
                Button(modal, At(r, 66, 737, 358, 106), "Restart", () => Show(Sheet.Restart), Enamel.Ivory, Pin.Restart, 36);
                Button(modal, At(r, 445, 737, 358, 106), "Title", () => StartView(View.Cover), Enamel.Ivory, Pin.Home, 37);
#if UNITY_IOS && !UNITY_EDITOR
                if (CanOfferSpaces)
                    Button(modal, At(r, 166, 848, 538, 88), "More basket space", OfferSpaces, Enamel.Teal, Pin.Parcel, 36);
                else
#endif
                    modal.Label(unsaved ? "Progress lasts for this session" : "Saved on this device",
                        Across(r, 862, 61), 30, Muted);
            }
#if UNITY_IOS && !UNITY_EDITOR
            Button(modal, At(r, 66, r.height - 175, 358, 111), "Privacy & ads", OpenPrivacy, Enamel.Ivory, Pin.Seal, 35);
            Button(modal, At(r, 445, r.height - 175, 358, 111), playing ? "Resume" : "Done",
                () => Show(Sheet.None), Enamel.Orange, playing ? Pin.Paw : Pin.Check, 40);
#else
            Button(modal, At(r, 177, r.height - 175, 516, 115), playing ? "Resume" : "Done",
                () => Show(Sheet.None), Enamel.Orange, playing ? Pin.Paw : Pin.Check, 45);
#endif
        }

        void Switch(Rect r, float y, string words, Pin icon, bool on, Action toggle)
        {
            Rect row = At(r, 82, y, r.width - 164, 122);
            Divide(modal, Across(row, 119, 3, 3), C(0xD9AF72));
            modal.Badge(icon, At(row, 4, 14, 89, 89));
            modal.Label(words, At(row, 119, 2, 370, 109), 40, Ink, Face.Bold, TextAnchor.MiddleLeft);
            Rect rail = At(row, row.width - 192, 17, 189, 83);
            modal.Shape(Pad(rail, 3), C(0xB17835), 45, C(0xFDD57C));
            modal.Shape(rail, on ? Ink : C(0x785742), 43, on ? Teal : C(0x997155));
            modal.Label(on ? "On" : "Off", At(rail, on ? 16 : 76, 0, 95, 80), 32, White, Face.Bold);
            modal.Badge(Pin.Paw, Box(rail.x + (on ? 147 : 42), rail.center.y, 66));
            Register(row, () => { toggle(); Persist(); dirty = true; }, words + (on ? " on" : " off"));
        }

        void DrawGuide()
        {
            Rect r = SheetRect(910, 1168);
            Binding(modal, Pad(r, 21), .87f, -1.7f);
            PaperPage(modal, r, 1.05f);
            Pasted(modal, At(r, 75, -13, 205, 46), 1, -7);
            CloseAt(r, () => Show(returnTo));
            modal.Label("How to play", Across(r, 56, 101, 120), 62, Ink, Face.Title);
            Explain(r, 193, 0, "Match either list", "Tap an item you see on a list. Pack every copy of its three items to get a new list.");
            Explain(r, 422, 1, "Make some space", "Tap an extra item to move it to your basket. Tap it again to put it back. You start with five spaces.");
            Explain(r, 650, 2, "Find a hidden item", "Tap a list picture for a clue. Hold an item to inspect it. Zoom with the magnifier and drag to move.");
            modal.Label(wide ? "U   Undo      H   Hint      + / −   Zoom      Esc   Menu" : "Clear the room to hear its singing star.",
                Across(r, 890, 59, 58), 32, Teal, Face.Bold);
            Button(modal, At(r, 215, 987, 480, 116), "Got it", () => Show(returnTo), Enamel.Teal, Pin.Check, 42);
        }

        void Explain(Rect r, float y, int index, string title, string words)
        {
            Rect art = At(r, 64, y + 21, 155, 155);
            if (index == 0 && board != null && view == View.Game)
            {
                modal.Pocket(3, art);
                int q = Mathf.Max(0, board.RequestAt(0));
                modal.Item(Room.icons[q * 3], Pad(art, -17), -10);
            }
            else if (index == 0) modal.Badge(Pin.Parcel, art, -7);
            else if (index == 1) modal.Picture("basket", art, angle: 4);
            else modal.Badge(Pin.Hint, art, -6);
            modal.Label(title, At(r, 247, y, 580, 57), 42, Ink, Face.Title, TextAnchor.MiddleLeft);
            modal.Label(words, At(r, 247, y + 63, 588, 145), 33, Ink, Face.Body, TextAnchor.UpperLeft, true);
            Divide(modal, At(r, 78, y + 207, 745, 4), C(0xDAB67B));
        }

        void DrawConfirm()
        {
            Rect r = SheetRect(852, 573);
            PaperPage(modal, r, 1.06f);
            modal.Badge(Pin.Restart, Box(r.center.x, r.y + 14, 165), -19);
            modal.Label("Restart this room?", Across(r, 118, 90, 60), 55, Ink, Face.Title);
            modal.Label(board.Expanded ? "This puts every item back and resets your basket to five spaces. You’ll keep your stars."
                : "This puts every item back. You’ll keep your stars and progress in other rooms.",
                Across(r, 220, 145, 77), 37, Ink, Face.Body, TextAnchor.MiddleCenter, true);
            Button(modal, At(r, 70, 399, 341, 108), "Cancel", () => Show(Sheet.Menu), Enamel.Ivory, null, 40);
            Button(modal, At(r, 437, 399, 341, 108), "Restart", () => Visit(save.current, true), Enamel.Orange, Pin.Restart, 39);
        }
    }
}
