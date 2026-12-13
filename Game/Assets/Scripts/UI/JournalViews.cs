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
            string action = save.finished && Current.moves.Length == 0 ? "Finale" : Current.entered ? "Continue" : "Play";
            Button(panel, new Rect(cx - 211, buttonTop, 422, 123), action, Continue, true, Mark.Play, 48);
            Button(panel, new Rect(cx - 193, buttonTop + 162, 386, 97), "Rooms", OpenRooms, false, Mark.Rooms, 38, true);
            RoundButton(panel, Box(width - 87, 83, 110), Mark.Settings, OpenMenu);
        }

        void DrawFinale()
        {
            bool vertical = width / height < 1.12f;
            if (vertical)
            {
                table.Shape(full, C(0x102E4B), 0, C(0x1E5564));
                table.Cover("dusk", new Rect(0, height * .05f, width, height * .46f), .62f, .35f);
            }
            else table.Cover("dusk", full);
            Rect r = vertical ? new Rect((width - 905) / 2, height * .52f, 905, 704)
                : new Rect(Mathf.Max(55, width * .06f), height - 686, 815, 619);
            Card(panel, r);
            panel.Label("THE LIGHTHOUSE SONG", At(r, 0, 48, r.width, 44), 30, Teal, Face.Bold);
            panel.Label("Welcome home", At(r, 0, 108, r.width, 84), 68, Ink, Face.Title);
            panel.Label("The lantern boats are back. The keeper steps ashore, opens her coat, and out tumbles Fig’s favorite sock.",
                At(r, 61, 199, r.width - 122, 166), 35, Ink, Face.Body, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < island.rooms.Length; i++)
            {
                int note = i;
                Rect star = Box(r.center.x + (i - 2.5f) * 100, r.y + 418, 89);
                panel.Picture("star", star, angle: i % 2 == 0 ? -9 : 9);
                Register(star, () => score.Arrive(note));
            }
            Button(panel, At(r, 49, r.height - 125, r.width * .5f - 65, 86), "Hear song", () => score.Song(island.rooms.Length), false, Mark.Music, 35);
            Button(panel, At(r, r.width / 2 + 15, r.height - 125, r.width * .5f - 64, 86), "Rooms", OpenRooms, true, Mark.Rooms, 35);
            RoundButton(panel, Box(81, 80, 110), Mark.Home, () => StartView(View.Cover));
            RoundButton(panel, Box(width - 81, 80, 110), Mark.Settings, OpenMenu);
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
            Room chapter = island.rooms[index];
            Rect r = SheetRect(865, found ? 882 : 772);
            Card(modal, r, 58);
            Rect token = Box(r.center.x, r.y + 38, 226);
            modal.Shape(Pad(token, 14), Cream, 150);
            modal.Picture(found ? "star" : "fig", token, angle: found ? -8 : 4);
            modal.Label($"ROOM {index + 1}   /   {chapter.time.ToUpperInvariant()}", At(r, 0, 175, r.width, 52), 33, Teal, Face.Bold);
            modal.Label(found ? chapter.note : chapter.name, At(r, 0, 246, r.width, 93), 60, Ink, Face.Title);
            modal.Label(found ? chapter.discovery : chapter.introduction, At(r, 66, 355, r.width - 132, 211), 39,
                Ink, Face.Body, TextAnchor.MiddleCenter, true);
            if (found)
            {
                for (int i = 0; i < island.rooms.Length; i++)
                {
                    int star = i;
                    Rect badge = Box(r.center.x + (i - 2.5f) * 92, r.y + 636, 75);
                    if (save.pages[i].found)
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
                    Button(modal, At(r, 432, 730, 365, 102), save.pages[index].moves.Length > 0 ? "Continue" : "Replay",
                        () => Visit(index, save.pages[index].moves.Length == 0), true, Mark.Play, 37);
                }
                else
                {
                    Button(modal, At(r, 60, 725, 271, 103), "Rooms", OpenRooms, false, Mark.Rooms, 35, true);
                    Button(modal, At(r, 359, 725, 447, 103), index + 1 == island.rooms.Length ? "Light the lamp" : "Next room",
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
            Show(Sheet.Rooms);
        }

        void DrawRooms()
        {
            Rect r = SheetRect(926, 1214);
            Card(modal, r, 57);
            CloseAt(r, () => Show(beforeRooms));
            modal.Label("The lighthouse", At(r, 0, 37, r.width, 89), 56, Ink, Face.Title);
            modal.Label($"{save.Stars} of {island.rooms.Length} singing stars", At(r, 0, 131, r.width, 55), 34, Teal, Face.Bold);
            for (int i = 0; i < island.rooms.Length; i++)
            {
                int index = i;
                var room = island.rooms[i];
                bool unlocked = save.CanVisit(i), found = save.pages[i].found;
                Rect box = At(r, 51 + i % 2 * 423, 219 + i / 2 * 284, 399, 254);
                modal.Shape(Shift(box, 0, 4), C(0xC6A777), 27);
                modal.Shape(box, Sand, 27);
                var crop = At(box, 8, 8, 383, 177);
                modal.Cover(room.key, crop, .5f, .025f);
                if (!unlocked)
                {
                    modal.Shape(crop, C(0x183C42, .59f));
                    modal.Icon(Mark.Lock, Inside(crop, 67), Cream);
                }
                if (found) modal.Picture("star", At(box, 296, -6, 97, 97), angle: 12);
                modal.Label(room.name, At(box, 0, 188, box.width, 61), 35, unlocked ? Ink : Muted, Face.Bold);
                if (unlocked) Register(box, () =>
                {
                    if (found) { memory = index; Show(Sheet.Memory); }
                    else Visit(index);
                });
            }
            if (save.Stars == island.rooms.Length)
                Button(modal, At(r, 214, 1083, 498, 90), "Play finale", () =>
                {
                    StartView(View.Finale);
                    score.Song(island.rooms.Length);
                }, true, Mark.Music);
            else modal.Label("Find each star to open the next room.", At(r, 0, 1078, r.width, 92), 33, Muted);
        }
    }
}
