using UnityEngine;

namespace Tidywick
{
    public sealed partial class TidywickGame
    {
        // Where there is enough space, unfold both leaves of the logbook.
        // The puzzle itself always keeps its native 4:5 proportions.
        bool Spread => wide && width >= 2240;
        float LeafWidth => Mathf.Min(758, left - 69);
        Rect RightLeaf => new Rect(roomRect.xMax + 39, top - 16, LeafWidth, 1282);
        Rect Side => new Rect(left + 1038, top - 15, 616, 1280);
        float Footer => roomRect.yMax;
        float Extra => Mathf.Clamp(top, 0, 165);

        void DrawGame()
        {
            table.Cover("desk", full);
            if (wide)
            {
                PaperPage(table, Pad(roomRect, 21), .65f);
                if (!Spread) Binding(panel, Side, .78f);
            }
            else
            {
                // The desk continues under the phone's safe areas. All the
                // actual controls stay inside, even in a short browser tab.
                var binding = new Rect(left - 36, full.y - 44, 1072, full.height + 88);
                DeskEdges(binding);
                Binding(table, binding, .9f);
                table.Shape(Pad(roomRect, 7), C(0x754022));
                table.Shape(Pad(roomRect, 4), C(0xF8C977));
            }
            DrawRoom();
            if (Spread) DrawSpread();
            else if (wide) DrawSidebar();
            else DrawBars();
            if (!board.Clear)
                Medallion(panel, Box(roomRect.xMax - 68, roomRect.y + 70, 111),
                    zoom > 1.05f ? Pin.Less : Pin.Zoom, ToggleZoom);
        }

        // A tablet can show both desk edges. A camera on one side of the
        // display can expose just one. Keep these keepsakes out of hit testing.
        void DeskEdges(Rect binding)
        {
            float margin = binding.xMin - full.xMin;
            if (margin > 90)
            {
                float s = Mathf.Min(1, margin / 170);
                float x = binding.xMin - margin * .67f, y = full.y + full.height * .23f;
                table.Badge(Pin.Letter, Box(x, y, 236 * s), -19);
                table.Badge(Pin.Shell, Box(x + 39 * s, y + 90 * s, 108 * s), 18);
                for (int i = 0; i < 5; ++i)
                    table.Badge(Pin.Paw, Box(x + (i % 2 == 0 ? 24 : -22) * s,
                        full.yMax - (120 + i * 118) * s, 69 * s), 14 - i * 9, C(0x052729, .36f));
            }
            margin = full.xMax - binding.xMax;
            if (margin <= 90) return;
            float size = Mathf.Min(margin * .94f, 217);
            float cx = binding.xMax + margin * .64f;
            float cy = full.y + full.height * .285f;
            var card = Box(cx, cy, size * 1.08f);
            PaperPage(table, card, size / 440, 11);
            table.Landmark(CurrentChapter, Box(cx, cy, size * .86f), 11);
            Pasted(table, new Rect(cx - size * .30f, cy - size * .60f, size * .58f, size * .17f), 1, 5);
            table.Badge(Pin.Pen, Box(cx - .12f * size, full.center.y + size, 1.36f * size), -33);
            table.Badge(Pin.Compass, Box(cx, full.yMax - 1.19f * size, 1.12f * size), 17);
        }

        void DrawRoom()
        {
            scene.RoomPicture(roomImage, new Rect(0, 0, 1000, 1250));
            pile.Render(board, suggested);
            if (board.Clear)
            {
                if (sheet == Sheet.Found) return;
                scene.Shape(Box(500, 744, 412), C(0xFFDF79, .23f), 206);
                scene.Shape(Box(500, 744, 326), C(0xFFF2AF, .40f), 163);
                scene.Picture("star", Box(500, 741, 279), angle: -7);
                var sign = new Rect(227, 932, 546, 115);
                Sign(scene, sign, Enamel.Teal);
                Raised(scene, "Tap the singing star", Across(sign, -1, 115, 55), 40, Cream, Night);
                Register(Shift(new Rect(220, 530, 560, 534), roomRect.x, roomRect.y), FindStar, "Collect the singing star");
                return;
            }

            for (int i = 0; i < board.DrawOrder.Length; i++)
            {
                int id = board.DrawOrder[i];
                if (!board.Visible(id) || board.Cover(id) >= 0) continue;
                RegisterPiece(id);
            }
            if (suggested >= 0 && board.Visible(suggested))
            {
                Piece p = board.Pieces[suggested];
                Rect r = Box(p.x, p.y, p.size);
                scene.Shape(Pad(r, 15), Yellow, 180);
                scene.Shape(Pad(r, 7), Cream, 180);
                scene.Item(p.icon, r, p.tilt);
            }
        }

        Rect CardBounds(int index) => Spread ?
            At(RightLeaf, 41, 159 + index * 345, LeafWidth - 72, 314) : wide ?
            At(Side, 44, 211 + index * 249, 534, 231) :
            new Rect(left + 13 + index * 492, top + 105, 482, 199);

        Rect CardItem(int index, int slot)
        {
            Rect b = CardBounds(index);
            Rect hit = Box(b.center.x + (slot - 1) * b.width * .307f, b.y + b.height * .607f, b.height * .686f);
            float horizontal = Mathf.Max(0, hit.width - b.width * .30f);
            hit.xMin += horizontal * .5f;
            hit.xMax -= horizontal * .5f;
            return hit;
        }

        void DrawRequest(int index)
        {
            Rect b = CardBounds(index);
            int q = board.RequestAt(index);
            bool done = q < 0;
            panel.Shape(Shift(Pad(b, -3), 0, 7), Night, 29);
            panel.Picture(index == 0 ? "list-port" : "list-bow", b);
            Rect caption = Across(b, 4, b.height * .238f, 32);
            Raised(panel, done ? "All packed" : Room.requests[q].name, caption,
                Spread ? 46 : wide ? 38 : 34, Cream, index == 0 ? Night : Toast);
            if (done)
            {
                panel.Badge(Pin.Parcel, Box(b.center.x - 39, b.y + b.height * .593f, b.height * .61f), -6);
                panel.Badge(Pin.Check, Box(b.center.x + 47, b.y + b.height * .618f, b.height * .43f), 8);
                return;
            }
            for (int i = 0; i < 3; i++)
            {
                int goal = q * 3 + i;
                Rect box = CardItem(index, i);
                bool packed = board.GoalDone(goal);
                if (i != 0)
                    panel.Shape(new Rect(box.center.x - b.width * .154f, b.y + b.height * .317f,
                        2.8f, b.height * .53f), C(0xBD864A, .41f), 2);
                int start = panel.Cursor;
                Rect art = Box(box.center.x, b.y + b.height * .49f, b.height * .478f);
                destinations[goal] = art;
                panel.Item(Room.icons[goal], art, tint: packed ? C(0xFFFFFF, .43f) : White);
                if (packed) panel.Badge(Pin.Check, Box(box.center.x, b.y + b.height * .715f, b.height * .29f));
                else
                {
                    Rect count = new Rect(box.x + 3, b.y + b.height * .691f, box.width - 6, b.height * .215f);
                    panel.Label($"{board.State.Count(goal)}/{Room.quantities[goal]}", count,
                        Spread ? 41 : wide ? 35 : 32, Ink, Face.Bold);
                    Register(box, () => Hint(board.Locate(goal)), "Find " + Room.requests[q].items[i], panel.Since(start));
                }
            }
        }

        void Progress(Rect r, bool shortLabel = false)
        {
            float portion = (float)board.PackedCount / board.Pieces.Length;
            float size = shortLabel ? 46 : 61;
            float label = shortLabel ? 158 : 225;
            var track = At(r, size * .35f, r.height / 2 - 9, r.width - label - size * .8f - 12, 20);
            panel.Shape(Pad(track, 4), C(0xDBA24E), 14, C(0xFFE0A3));
            panel.Shape(track, Night, 12, C(0x185462));
            if (portion > 0)
            {
                var progress = track;
                progress.width = Mathf.Max(9, portion * progress.width);
                panel.Shape(progress, C(0x8AF4DC), 12, C(0x36C3B7));
            }
            panel.Badge(Pin.Boat, Box(track.x + portion * track.width, r.center.y - 8, size), -5);
            string count = $"{board.PackedCount} / {board.Pieces.Length}";
            panel.Label(shortLabel ? count : count + " packed", At(r, r.width - label, 0, label, r.height),
                shortLabel ? 32 : 31, Cream, Face.Bold);
        }

        int Stored
        {
            get
            {
                int n = 0;
                for (int s = 0; s < board.Spaces; s++) if (board.State.Slot(s) >= 0) n++;
                return n;
            }
        }

        void DrawBasket(float cx, float cy, float cell, float spacing)
        {
            float trayWidth = spacing * Board.Capacity + 43;
            var tray = new Rect(cx - trayWidth / 2, cy - cell * .687f, trayWidth, cell * 1.374f);
            panel.Picture("tray", tray);
            if (board.Expanded)
            {
                spacing *= (float)Board.Capacity / board.Spaces;
                cell = spacing - 5;
            }
            for (int s = 0; s < board.Spaces; s++)
            {
                var r = Box(cx + (s - (board.Spaces - 1) * .5f) * spacing, cy, cell);
                int id = board.State.Slot(s);
                slots[s] = r;
                if (id == suggested && id >= 0) panel.Shape(Pad(r, 9), Yellow, 28);
                else if (s >= Board.Capacity) panel.Shape(Pad(r, 4), Brass, 25);
                panel.Pocket(1, Pad(r, 2));
                if (id >= 0)
                {
                    panel.Item(board.Pieces[id].icon, Pad(r, -5));
                    var hit = Pad(r, 4);
                    if (board.Expanded) hit = new Rect(r.center.x - spacing / 2, tray.y, spacing, tray.height);
                    Register(hit, () => Pick(id), "Return " + ItemName(id) + " to the room");
                }
            }
        }

        string Guidance()
        {
            if (message != null) return message;
            if (board.Clear) return "Tap the star to hear its note.";
            if (board.Full) return "Basket full. Tap an item to return it.";
            if (board.State.HasItems) return "Tap a basket item to put it back.";
            if (board.PackedCount == 0) return "Tap an item that matches either list.";
            if (board.PackedCount < 6) return "Tap a list picture for a clue.";
            if (zoom > 1) return "Drag to move around the room.";
            if (board.PackedCount < 15) return "Zoom in, then drag to move.";
            if (board.PackedCount < 32) return "Hold an item to take a closer look.";
            return "Tap Fig or the lantern for a hint.";
        }

        void FigNote(Rect r)
        {
            float size = wide ? 148 : 127;
            PaperPage(panel, new Rect(r.x + size * .57f, r.y, r.width - size * .57f, r.height), .36f);
            panel.Fig(board.Clear ? Pose.Happy : message != null ? Pose.Welcome : Pose.Curious,
                Box(r.x + size / 2, r.center.y - 4, size), -5);
            panel.Label(Guidance(), At(r, size + 1, 10, r.width - size - 29, r.height - 23),
                Spread ? 39 : wide ? 31 : 35, Ink, Face.Body, TextAnchor.MiddleCenter, wide);
            if (!board.Clear) Register(r, () => Hint(), "Ask Fig for a hint");
        }

        void BasketTitle(Rect r)
        {
            string label = board.Full ? "Basket full" : $"Basket   {Stored} / {board.Spaces}";
            panel.Label(label, r, Spread ? 45 : 32, Brass, Face.Bold);
        }

        void DrawSpread()
        {
            var r = new Rect(left - 39 - LeafWidth, top - 16, LeafWidth, 1282);
            var map = Across(r, 23, 791, 17);
            Binding(panel, r, 1);
            PaperPage(panel, map, 1);
            Rect harbor = Across(map, 32, 305, 34);
            panel.Cover("chart", harbor, .13f, .35f);
            panel.Landmark(CurrentChapter, Box(harbor.center.x, harbor.center.y - 14, 244));
            Medallion(panel, Box(r.x + 99, r.y + 102, 132), Pin.Pause, OpenMenu);
            Medallion(panel, Box(r.xMax - 99, r.y + 102, 132), Pin.Help, Help);
            var location = Across(map, 292, 88, 65);
            Sign(panel, location, Enamel.Navy);
            Raised(panel, Room.chapter.name, Across(location, -2, location.height, 42), 38, Cream, Night);
            panel.Label($"ROOM {save.current + 1} OF {island.rooms.Length}", Across(map, 400, 52, 57), 35, Teal, Face.Bold);
            panel.Label(Room.name, Across(map, 457, 102, 57), 61, Ink, Face.Title);
            DrawChapterStars(Across(map, 561, 79, 51));
            Button(panel, Across(map, 642, 116, 69), "Rooms", OpenRooms, Enamel.Teal, Pin.Map, 44);
            FigNote(Across(r, 851, 168, 48));
            float buttonWidth = (r.width - 117) / 2;
            Button(panel, At(r, 48, 1070, buttonWidth, 124), "Undo", Undo, Enamel.Ivory, Pin.Undo, 44, !board.CanUndo);
            Button(panel, At(r, r.width - buttonWidth - 39, 1070, buttonWidth, 124), "Hint", () => Hint(), Enamel.Orange, Pin.Hint, 44);
            var right = RightLeaf;
            Binding(panel, right);
            Raised(panel, "Packing lists", Across(right, 44, 95, 60), 56, Cream, Night, Face.Title);
            DrawRequest(0);
            DrawRequest(1);
            BasketTitle(Across(right, 838, 72, 57));
            float step = (right.width - 96) / 5;
            DrawBasket(right.center.x + 6, right.y + 1011, step - 4, step);
            Progress(Across(right, 1134, 74, 51));
        }

        void DrawChapterStars(Rect r)
        {
            float step = Mathf.Min(85, r.width / Island.ChapterSize);
            for (int i = 0; i < Island.ChapterSize; i++)
            {
                var star = Box(r.center.x + (i - 2.5f) * step, r.center.y, step * .88f);
                if (save.pages[ChapterStart + i].found) panel.Picture("star", star);
                else if (i == save.current - ChapterStart) panel.Badge(Pin.Paw, Inside(star, step * .72f));
                else panel.Icon(Mark.Star, Inside(star, step * .67f), Spread ? C(0xBC9859) : C(0x8BB5AB, .74f));
            }
            if (Spread) Register(r, OpenRooms, "Choose a room");
        }

        void DrawSidebar()
        {
            Rect side = Side;
            Medallion(panel, Box(side.x + 94, side.y + 102, 97), Pin.Pause, OpenMenu);
            Medallion(panel, Box(side.xMax - 86, side.y + 102, 97), Pin.Help, Help);
            Rect chapter = At(side, 147, 34, 329, 116);
            panel.Label($"ROOM {save.current + 1} OF {island.rooms.Length}", Across(chapter, 0, 46),
                27, Brass, Face.Bold);
            Raised(panel, Room.name, Across(chapter, 44, 69), 46, Cream, Night, Face.Title);
            Register(chapter, OpenRooms, "Choose a room");
            Progress(At(side, 71, 147, 483, 58));
            DrawRequest(0);
            DrawRequest(1);
            BasketTitle(At(side, 60, 698, 502, 56));
            DrawBasket(side.center.x + 4, side.y + 818, 99, 104);
            FigNote(At(side, 42, 913, 540, 140));
            Button(panel, At(side, 47, 1095, 253, 104), "Undo", Undo, Enamel.Ivory, Pin.Undo, 38, !board.CanUndo);
            Button(panel, At(side, 320, 1095, 253, 104), "Hint", () => Hint(), Enamel.Orange, Pin.Hint, 40);
        }

        void DrawBars()
        {
            float h = Extra + 101;
            var bar = new Rect(left, top - Extra, 1000, h);
            bool roomForTitle = h >= 159;
            float center = bar.center.y - (roomForTitle ? 7 : 0);
            float side = roomForTitle ? 113 : 99;
            Medallion(panel, Box(left + 72, center, side), Pin.Pause, OpenMenu);
            Medallion(panel, Box(left + 928, center, side), Pin.Help, Help);
            Rect title;
            if (roomForTitle)
            {
                bool tall = h >= 210;
                if (tall)
                {
                    var chapter = At(bar, 173, 7, 654, h * .29f);
                    panel.Landmark(CurrentChapter, Box(chapter.x + 49, chapter.center.y, 78));
                    panel.Label($"{Room.chapter.name}   •   Room {save.current + 1}", At(chapter, 90, 0, 550, chapter.height),
                        34, Brass, Face.Bold);
                }
                title = At(bar, 150, h * (tall ? .287f : .045f), 700, h * (tall ? .36f : .49f));
                Raised(panel, Room.name, title, 57, Cream, Night, Face.Title);
                Progress(At(bar, 186, h * (tall ? .655f : .57f), 628, h * (tall ? .31f : .37f)));
            }
            else
            {
                title = At(bar, 143, 0, 360, h);
                Raised(panel, Room.name, title, 46, Cream, Night, Face.Title, TextAnchor.MiddleLeft);
                Progress(At(bar, 521, 0, 338, h), true);
            }
            Register(At(bar, 146, 0, 700, h), OpenRooms, "Choose a room");
            DrawRequest(0);
            DrawRequest(1);
            float y = Footer;
            FigNote(new Rect(left + 24, y + 12, 950, 94));
            float cy = y + 191 + Mathf.Min(Extra * .40f, 57);
            DrawBasket(left + 500, cy, 116, 124);
            if (Extra >= 82)
                BasketTitle(new Rect(left + 290, y + 105, 420, 44));
            else if (Extra >= 27)
                BasketTitle(new Rect(left + 308, cy + 74, 384, 40));
            DrawTool(left + 86, cy, Pin.Undo, "Undo", Undo, !board.CanUndo);
            DrawTool(left + 914, cy, Pin.Hint, "Hint", () => Hint());
            if (Extra >= 114)
            {
                Rect progress = new Rect(left + 141, y + 326, 718, 74);
                panel.Badge(Pin.Map, Box(progress.x + 60, progress.center.y, 82));
                panel.Label("Rooms", At(progress, 110, 0, 146, 74), 34, Cream, Face.Bold);
                DrawChapterStars(At(progress, 269, 0, 430, 74));
                Register(progress, OpenRooms, "Choose a room");
            }
        }

        void DrawTool(float x, float y, Pin pin, string label, System.Action act, bool inactive = false)
        {
            int start = panel.Cursor;
            panel.Badge(pin, Box(x, y - 17, 108), tint: inactive ? C(0xBCBCB0, .78f) : White);
            panel.Label(label, new Rect(x - 79, y + 37, 158, 46), 33, inactive ? C(0xBBD6CC) : Cream, Face.Bold);
            if (!inactive) Register(new Rect(x - 72, y - 80, 144, 165), act, label, panel.Since(start));
        }

        void OpenMenu() => Show(Sheet.Menu);
        void Help()
        {
            returnTo = sheet;
            Show(Sheet.How);
        }
    }
}
