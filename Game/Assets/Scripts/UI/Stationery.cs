using System;
using UnityEngine;

namespace Tidywick
{
    public sealed partial class TidywickGame
    {
        static Rect Box(float x, float y, float size) => new Rect(x - size / 2, y - size / 2, size, size);
        static Rect Shift(Rect r, float x, float y) => new Rect(r.x + x, r.y + y, r.width, r.height);
        static Rect Pad(Rect r, float p) => new Rect(r.x - p, r.y - p, r.width + p * 2, r.height + p * 2);
        static Rect At(Rect r, float x, float y, float w, float h) => new Rect(r.x + x, r.y + y, w, h);
        static Rect Inside(Rect r, float size) => Box(r.center.x, r.center.y, size);
        static Rect Across(Rect r, float y, float h, float inset = 0) => At(r, inset, y, r.width - 2 * inset, h);
        static readonly Color Brass = C(0xFFDC87), Toast = C(0x864323), Sea = C(0x103E47);
        static readonly Color Night = C(0x082B35), Shade = C(0x24150D, .28f);
        enum Enamel { Orange, Teal, Ivory, Navy }

        static void Binding(CanvasKit ui, Rect r, float scale = 1, float angle = 0)
        {
            ui.Shape(Shift(Pad(r, -6), 4, 14), Shade, 45 * scale, angle: angle);
            ui.Frame("logbook", r, scale, angle);
        }

        static void PaperPage(CanvasKit ui, Rect r, float scale = 1, float angle = 0)
        {
            ui.Shape(Shift(Pad(r, -6), 3, 10), Shade, 36 * scale, angle: angle);
            ui.Frame("paper", r, scale, angle);
        }

        static void Sign(CanvasKit ui, Rect r, Enamel paint)
        {
            string name = paint == Enamel.Orange ? "sign-orange" : paint == Enamel.Teal ? "sign-green" :
                paint == Enamel.Ivory ? "sign-pearl" : "sign-navy";
            ui.Shape(Shift(Pad(r, -4), 0, r.height * .10f), Shade, r.height * .35f);
            ui.Frame(name, r, r.height / 134f);
        }

        static void Raised(CanvasKit ui, string title, Rect r, int size, Color color,
            Color shade, Face face = Face.Bold, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            ui.Label(title, Shift(r, 0, size * .065f), size, shade, face, alignment);
            ui.Label(title, r, size, color, face, alignment);
        }

        void Button(CanvasKit ui, Rect r, string title, Action act, Enamel paint = Enamel.Orange,
            Pin? icon = null, int size = 39, bool inactive = false)
        {
            int start = ui.Cursor;
            Sign(ui, r, paint);
            bool light = paint == Enamel.Ivory;
            float edge = r.height * .49f;
            var text = Across(r, -r.height * .012f, r.height, edge);
            if (icon.HasValue)
            {
                float d = Mathf.Min(r.height * .69f, r.width * .214f);
                Rect badge = Box(text.x + d * .50f, r.center.y - 2, d);
                ui.Badge(icon.Value, badge, tint: inactive ? C(0x887C68, .7f) : White);
                text.xMin += d + 3;
            }
            Raised(ui, title, text, size, inactive ? C(0x89785C) : light ? Ink : Cream,
                light ? White : paint == Enamel.Orange ? C(0x852B12) : Night);
            if (!inactive) Register(r, act, title, ui.Since(start));
        }

        void Medallion(CanvasKit ui, Rect r, Pin pin, Action act)
        {
            int start = ui.Cursor;
            bool round = pin == Pin.Close || pin == Pin.Pause || pin == Pin.Help;
            if (round) ui.Shape(Shift(Pad(r, -7), 0, 6), C(0x271906, .37f), r.width / 2);
            else ui.Badge(pin, Shift(r, 1, 6), tint: Shade);
            ui.Badge(pin, r);
            Register(Inside(r, Mathf.Max(106, r.width)), act, pin == Pin.Less ? "Zoom out" : pin == Pin.Zoom ? "Zoom in" : pin.ToString(), ui.Since(start));
        }

        void PageTurn(Rect r, bool next, Action act)
        {
            int start = modal.Cursor;
            modal.Pocket(2, r);
            modal.Icon(next ? Mark.Next : Mark.Back, Inside(r, r.width * .60f), Cream);
            Register(Pad(r, 7), act, next ? "Next chapter" : "Previous chapter", modal.Since(start));
        }

        static void Divide(CanvasKit ui, Rect r, Color color)
        {
            ui.Shape(new Rect(r.x, r.center.y - 1, r.width, 2), color, 1);
        }

        static void Pasted(CanvasKit ui, Rect r, int style = 0, float angle = -5) =>
            ui.Picture("tape-" + style, r, angle: angle);
    }
}
