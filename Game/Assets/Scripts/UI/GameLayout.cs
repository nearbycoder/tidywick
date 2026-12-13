using System;
using UnityEngine;
using UnityEngine.UI;

namespace Tidywick
{
    public sealed partial class TidywickGame
    {
        static Rect Box(float x, float y, float size) => new Rect(x - size / 2, y - size / 2, size, size);
        static Rect Shift(Rect r, float x, float y) => new Rect(r.x + x, r.y + y, r.width, r.height);
        static Rect Pad(Rect r, float p) => new Rect(r.x - p, r.y - p, r.width + p * 2, r.height + p * 2);
        static Rect At(Rect r, float x, float y, float w, float h) => new Rect(r.x + x, r.y + y, w, h);
        static Rect Inside(Rect r, float size) => Box(r.center.x, r.center.y, size);

        static void Card(CanvasKit ui, Rect rect, float radius = 42)
        {
            ui.Shape(Shift(Pad(rect, 4), 0, 12), Shadow, radius + 3);
            ui.Shape(Shift(rect, 0, 7), C(0xB79062), radius);
            ui.Shape(rect, Cream, radius, C(0xFFF3D8));
        }

        void Button(CanvasKit ui, Rect rect, string title, Action act, bool primary = true,
            Mark? symbol = null, int fontSize = 37, bool small = false)
        {
            float r = rect.height / 2;
            var baseColor = primary ? Red : small ? C(0xD3BB8D) : Deep;
            ui.Shape(Shift(rect, 0, 9), C(0x512A15, .2f), r);
            ui.Shape(Shift(rect, 0, 6), baseColor, r);
            ui.Shape(rect, primary ? C(0xFF8355) : small ? Cream : C(0x29938A), r,
                primary ? Coral : small ? Sand : Teal);
            ui.Shape(At(rect, r, 5, rect.width - 2 * r, 3), C(0xFFFFFF, .28f), 1.5f);
            Color fg = small ? Ink : White;
            float offset = 0;
            if (symbol.HasValue)
            {
                offset = fontSize * .78f;
                float cx = rect.center.x - title.Length * fontSize * .282f - fontSize * .22f;
                ui.Icon(symbol.Value, Box(cx, rect.center.y, fontSize * 1.07f), fg);
            }
            ui.Label(title, Shift(rect, offset, -1), fontSize, fg, Face.Bold);
            Register(rect, act);
        }

        void RoundButton(CanvasKit ui, Rect rect, Mark symbol, Action act, bool light = true, bool inactive = false)
        {
            var r = rect.width * .5f;
            ui.Shape(Shift(rect, 0, 6), light ? C(0xBE996B) : Deep, r);
            ui.Shape(rect, light ? Cream : C(0x33998E), r, light ? Sand : Teal);
            ui.Icon(symbol, Inside(rect, rect.width * .55f), inactive ? C(0xA69D85) : light ? Ink : White);
            Register(rect, act);
        }

        void DrawGame()
        {
            table.Cover("desk", full);
            if (!wide)
            {
                table.Shape(new Rect(left - 14, full.y, 1028, full.height), C(0xE7C38E));
                table.Shape(new Rect(left, full.y, 1000, full.height), Cream, 0, C(0xF5E3BF));
            }
            else Card(table, Pad(roomRect, 14), 22);
            DrawRoom();
            if (wide) DrawSidebar(); else DrawBars();
            if (!board.Clear)
            {
                var zoomRect = Box(roomRect.xMax - 65, roomRect.y + 65, 93);
                RoundButton(panel, zoomRect, zoom > 1.05f ? Mark.Less : Mark.Zoom, ToggleZoom);
            }
        }

        void DrawRoom()
        {
            scene.RoomPicture(roomImage, new Rect(0, 0, 1000, 1250));
            pile.Render(board, suggested);
            if (board.Clear)
            {
                if (sheet == Sheet.Found) return;
                scene.Shape(Box(500, 744, 360), C(0xFFDF79, .32f), 180);
                scene.Shape(Box(500, 744, 306), C(0xFFF2AF, .5f), 153);
                scene.Picture("star", Box(500, 741, 262), angle: -7);
                scene.Shape(new Rect(274, 936, 452, 91), Ink, 46);
                scene.Label("Tap the singing star", new Rect(274, 936, 452, 91), 36, White, Face.Bold);
                Register(Shift(new Rect(274, 548, 452, 483), roomRect.x, roomRect.y), FindStar);
                return;
            }

            for (int i = 0; i < board.DrawOrder.Length; i++)
            {
                int id = board.DrawOrder[i];
                if (!board.Visible(id) || board.Cover(id) >= 0) continue;
                Register(ScreenItem(id), null, id);
            }
            if (suggested >= 0 && board.Visible(suggested))
            {
                Piece p = board.Pieces[suggested];
                Rect r = Box(p.x, p.y, p.size);
                scene.Shape(Pad(r, 14), Yellow, 180);
                scene.Shape(Pad(r, 6), C(0xFFF9D6), 180);
                scene.Item(p.icon, r, p.tilt);
            }
        }

        Rect Side => new Rect(left + 1048, top - 9, 590, 1268);
        Rect CardBounds(int index) => wide ?
            At(Side, 30, 211 + index * 239, 530, 218) :
            new Rect(left + 17 + index * 491, top + 109, 475, 187);

        Rect CardItem(int index, int slot)
        {
            Rect bounds = CardBounds(index);
            return Box(bounds.center.x + (slot - 1) * (wide ? 156 : 141), bounds.y + (wide ? 132 : 118), wide ? 138 : 119);
        }

        void DrawRequest(int index)
        {
            Rect bounds = CardBounds(index);
            int q = board.RequestAt(index);
            bool done = q < 0;
            panel.Shape(Shift(bounds, 0, 5), C(0xCEB082), 29);
            panel.Shape(bounds, done ? C(0xDBEAD6) : index == 0 ? C(0xD2EEE5) : C(0xFFE0BC), 29);
            if (done)
            {
                panel.Icon(Mark.Check, Box(bounds.center.x, bounds.center.y - 17, 73), Green);
                panel.Label("Packed", Shift(bounds, 0, 44), 33, Green, Face.Bold);
                return;
            }
            panel.Label(Room.requests[q].name, At(bounds, 0, 4, bounds.width, wide ? 59 : 52),
                wide ? 37 : 35, Ink, Face.Bold);
            for (int i = 0; i < 3; i++)
            {
                int goal = q * 3 + i;
                Rect box = CardItem(index, i);
                destinations[goal] = box;
                bool packed = board.GoalDone(goal);
                panel.Shape(box, packed ? C(0xF6FFF2, .62f) : Cream, 24);
                Rect art = Box(box.center.x, box.center.y - (wide ? 15 : 14), box.width * .76f);
                panel.Item(Room.icons[goal], art, tint: packed ? C(0xFFFFFF, .46f) : White);
                Rect count = new Rect(box.center.x - 49, box.yMax - 36, 98, 39);
                panel.Shape(count, packed ? Green : Ink, 22);
                if (packed) panel.Icon(Mark.Check, Inside(count, 34), White);
                else
                {
                    panel.Label($"{board.State.Count(goal)}/{Room.quantities[goal]}", count, 28, White, Face.Bold);
                    Register(box, () => Hint(board.Locate(goal)));
                }
            }
        }

        void Progress(Rect bounds)
        {
            int count = board.PackedCount;
            panel.Shape(bounds, C(0xD6BE94), 12, C(0xEFDCB7));
            if (count > 0) panel.Shape(new Rect(bounds.position, new Vector2(bounds.width * count / board.Pieces.Length, bounds.height)),
                C(0x41B6A7), 12, Teal);
        }

        void DrawBasket(float cx, float cy, float cell)
        {
            for (int s = 0; s < Board.Capacity; s++)
            {
                var r = Box(cx + (s - 2) * (cell + 11), cy, cell);
                int id = board.State.Slot(s);
                slots[s] = r;
                if (id == suggested && id >= 0) panel.Shape(Pad(r, 8), Yellow, 35);
                panel.Shape(r, C(0xC9A374), 28);
                panel.Shape(Shift(Pad(r, -3), 0, 3), C(0xE7C99B), 26, Sand);
                if (id < 0) panel.Icon(Mark.Basket, Inside(r, cell * .45f), C(0x9E7953, .55f));
                else
                {
                    panel.Item(board.Pieces[id].icon, Pad(r, -6));
                    Register(r, () => Pick(id));
                }
            }
        }

        string Guidance()
        {
            if (message != null) return message;
            if (board.Clear) return "You found a singing star!";
            if (board.State.Empty < 0) return "Tap a spare to put it back.";
            if (board.State.HasItems) return "Your basket saves things for later.";
            if (board.PackedCount == 0 && save.current == 0) return "Tap items that match either list.";
            if (board.PackedCount < 4 && save.current == 0) return "Tap a picture on a list for a clue.";
            if (board.PackedCount < 15) return "Pinch or use + to zoom. Drag to pan.";
            return "Tap Fig for a hint.";
        }

        void DrawSidebar()
        {
            Rect side = Side;
            Card(panel, side, 49);
            RoundButton(panel, At(side, 28, 30, 91, 91), Mark.Menu, OpenMenu);
            panel.Label($"ROOM {save.current + 1} / {island.rooms.Length}", At(side, 105, 19, 380, 45), 26, Muted, Face.Bold);
            panel.Label(Room.name, At(side, 98, 65, 394, 66), Room.name.Length > 13 ? 34 : 43, Ink, Face.Title);
            RoundButton(panel, At(side, 471, 30, 91, 91), Mark.Help, Help);
            Progress(At(side, 43, 162, 322, 18));
            panel.Label($"{board.PackedCount} / {board.Pieces.Length}", At(side, 372, 142, 200, 52), 31, Ink, Face.Bold);
            DrawRequest(0);
            DrawRequest(1);
            panel.Picture("basket", At(side, 181, 697, 64, 64));
            panel.Label("Basket", At(side, 254, 702, 194, 56), 35, Ink, Face.Bold, TextAnchor.MiddleLeft);
            DrawBasket(side.center.x, side.y + 836, 99);
            Rect chat = At(side, 32, 936, 526, 132);
            panel.Shape(chat, Sand, 37);
            panel.Picture("fig", At(chat, -5, -2, 135, 135), angle: -5);
            panel.Label(Guidance(), At(chat, 140, 0, 365, 132), 30, Ink, Face.Body, TextAnchor.MiddleLeft, true);
            Register(chat, () => Hint());
            Button(panel, At(side, 29, 1105, 251, 106), "Undo", Undo, false, Mark.Undo, 37, true);
            Button(panel, At(side, 303, 1105, 255, 106), "Hint", () => Hint(), false, Mark.Hint, 37);
        }

        void DrawBars()
        {
            if (top >= 99)
            {
                var strip = new Rect(left + 45, top - 79, 910, 63);
                panel.Icon(Mark.Book, At(strip, 0, 7, 48, 48), Teal);
                panel.Label(Room.chapter.name, At(strip, 65, 0, 525, 63), 33, Teal, Face.Bold, TextAnchor.MiddleLeft);
                panel.Label($"Room {save.current + 1} of {island.rooms.Length}", At(strip, 581, 0, 329, 63), 32, Muted, Face.Bold, TextAnchor.MiddleRight);
                Register(strip, OpenRooms);
            }
            RoundButton(panel, new Rect(left + 20, top, 91, 91), Mark.Menu, OpenMenu);
            panel.Label(Room.name, new Rect(left + 132, top - 4, 405, 96), Room.name.Length > 13 ? 36 : 45, Ink, Face.Title, TextAnchor.MiddleLeft);
            Progress(new Rect(left + 533, top + 37, 148, 20));
            panel.Label($"{board.PackedCount} / {board.Pieces.Length}", new Rect(left + 684, top, 199, 92), 33, Ink, Face.Bold);
            RoundButton(panel, new Rect(left + 890, top, 91, 91), Mark.Help, Help);
            DrawRequest(0);
            DrawRequest(1);
            float footer = roomRect.yMax;
            panel.Shape(new Rect(left, footer, 1000, 92), C(0xFFECC8));
            panel.Picture("fig", new Rect(left + 35, footer - 13, 113, 113), angle: -7);
            panel.Label(Guidance(), new Rect(left + 161, footer + 1, 808, 89), 35, Ink, Face.Body);
            Register(new Rect(left, footer, 1000, 92), () => Hint());
            DrawBasket(left + 500, footer + 191, 118);
            RoundButton(panel, Box(left + 87, footer + 172, 116), Mark.Undo, Undo, true, !board.CanUndo);
            panel.Label("Undo", new Rect(left - 13, footer + 237, 200, 48), 32, Ink, Face.Bold);
            RoundButton(panel, Box(left + 913, footer + 172, 116), Mark.Hint, () => Hint(), false);
            panel.Label("Hint", new Rect(left + 813, footer + 237, 200, 48), 32, Ink, Face.Bold);
            if (top >= 99)
            {
                var progress = new Rect(left + 216, footer + 290, 568, 75);
                for (int i = 0; i < Island.ChapterSize; i++)
                {
                    var star = Box(progress.center.x + (i - 2.5f) * 75, progress.center.y, 59);
                    if (save.pages[ChapterStart + i].found) panel.Picture("star", star);
                    else panel.Icon(Mark.Star, Inside(star, 43), ChapterStart + i == save.current ? Coral : C(0xC7A974));
                }
                Register(progress, OpenRooms);
            }
        }

        void OpenMenu() => Show(Sheet.Menu);
        void Help()
        {
            returnTo = sheet;
            Show(Sheet.How);
        }
    }
}
