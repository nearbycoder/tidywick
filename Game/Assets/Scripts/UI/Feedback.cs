using UnityEngine;

namespace Tidywick
{
    public sealed partial class TidywickGame
    {
        readonly struct Flight
        {
            public readonly int icon;
            public readonly Rect start, goal;
            public readonly float begin;
            public Flight(int icon, Rect start, Rect goal, float delay)
            {
                this.icon = icon; this.start = start; this.goal = goal;
                begin = Time.unscaledTime + delay;
            }
        }

        void Fly(int id, Rect from, Rect to, float delay = 0)
        {
            if (!save.still) flights.Add(new Flight(board.Pieces[id].icon, from, to, delay));
        }

        string ItemName(int id) => Room.chapter.items[board.Pieces[id].icon];

        string ItemUse(int id)
        {
            var piece = board.Pieces[id];
            if (board.Cover(id) >= 0) return "Lift the item on top first";
            if (!board.IsOpen(id)) return board.State.Empty < 0 ? "Basket is full" : "Save in basket";
            int left = Room.quantities[piece.goal] - board.State.Count(piece.goal);
            return $"{Room.requests[piece.Request].name}   •   {left} left";
        }

        void Inspect(int id)
        {
            var p = board.Pieces[id];
            var item = ScreenItem(id);
            var point = item.center;
            float cx = Mathf.Clamp(point.x, roomRect.x + 293, roomRect.xMax - 293);
            float cy = point.y - Mathf.Min(260, 177 + item.width / 2);
            if (cy < roomRect.y + 118) cy = point.y + 253;
            Rect note = new Rect(cx - 267, cy - 88, 534, 176);
            if (roomRect.Contains(item.min) && roomRect.Contains(item.max))
            {
                effects.Shape(Pad(item, 12), Yellow, item.width);
                effects.Shape(Pad(item, 4), Cream, item.width);
                effects.Item(p.icon, item, p.tilt);
            }
            PaperPage(effects, note, .65f);
            Rect glass = Box(note.x + 73, cy - 6, 195);
            effects.Pocket(3, glass);
            effects.Item(p.icon, Pad(glass, -14));
            effects.Label(ItemName(id), At(note, 180, 28, 320, 63), 45, Ink, Face.Title);
            effects.Label(ItemUse(id), At(note, 180, 88, 320, 53), 32, Toast, Face.Bold);
        }

        CanvasKit.Group lifted;
        float previousLift;
        int liftedTarget = -1;

        void PressFeedback()
        {
            int hot = pressed != -1 ? pressed : hovered;
            if (hot < 0 || hot >= targets.Count || save.still || selected != -1 ||
                !targets[hot].graphics.Available) hot = -1;
            float lift = hot == -1 ? 0 : pressed == -1 ? 4 : -6;
            if (lifted.Available && liftedTarget == hot && previousLift == lift) return;
            lifted.Slide(-previousLift);
            liftedTarget = hot;
            previousLift = lift;
            lifted = hot < 0 ? default : targets[hot].graphics;
            lifted.Slide(lift);
        }

        void Animate()
        {
            PressFeedback();
            effects.Begin();
            float t = Time.unscaledTime;
            if (inspecting)
            {
                if (inspected >= 0 && Playing) Inspect(inspected);
            }
            else if (selected >= 0 && selected < targets.Count && targets[selected].item >= 0)
            {
                Inspect(targets[selected].item);
            }
            else if (selected >= 0 && selected < targets.Count)
            {
                var r = Pad(targets[selected].rect, 5);
                effects.Shape(r, C(0xFFDC5B, .25f), 25);
                effects.Badge(Pin.Paw, Box(r.x + 9, r.center.y, 64), -18);
                effects.Shape(At(r, 10, r.height - 8, r.width - 20, 8), Brass, 4);
            }
            else
            {
                int hot = pressed != -1 ? pressed : hovered;
                if (hot >= 0 && hot < targets.Count && !lifted.Available)
                {
                    var r = targets[hot].rect;
                    effects.Shape(r, pressed != -1 ? C(0x23362B, .13f) : C(0xFFFFFF, .13f),
                        r.width < 160 ? r.width * .5f : r.height * .45f);
                }
                else if (hot < -1 && Playing)
                {
                    int id = -hot - 2;
                    if (board.Visible(id) && board.Cover(id) < 0)
                    {
                        var r = ScreenItem(id);
                        if (roomRect.Contains(r.min) && roomRect.Contains(r.max))
                        {
                            var p = board.Pieces[id];
                            effects.Item(p.icon, Pad(r, pressed != -1 || save.still ? 0 : 4), p.tilt,
                                pressed != -1 ? C(0xE8CF96) : Color.white);
                        }
                    }
                }
            }
            if (Playing && !inspecting && (suggested >= 0 || board.Clear))
            {
                int s = suggested < 0 ? -1 : board.State.SlotOf(suggested);
                var r = board.Clear ? Box(roomRect.center.x, roomRect.y + 745, 245) :
                    s < 0 ? ScreenItem(suggested) : slots[s];
                float wave = save.still ? 0 : Mathf.Sin(4 * t);
                for (int i = 0; i < 4; i++)
                {
                    float angle = i * Mathf.PI / 2 + .6f + wave * .17f;
                    var pt = r.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (r.width * .57f + 3 * wave);
                    if (s < 0 && !roomRect.Contains(pt)) continue;
                    effects.Icon(Mark.Sparkle, Box(pt.x, pt.y, 53 + 8 * wave), Yellow);
                    effects.Icon(Mark.Sparkle, Box(pt.x, pt.y, 33 + 5 * wave), Cream);
                }
            }
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                Flight f = flights[i];
                float age = t - f.begin;
                if (age > .52f) { flights.RemoveAt(i); continue; }
                if (age < 0) continue;
                if (age < .29f)
                {
                    float k = Mathf.SmoothStep(0, 1, age / .29f);
                    var point = Vector2.Lerp(f.start.center, f.goal.center, k);
                    point.y -= 117 * 4 * k * (1 - k);
                    float size = Mathf.Lerp(f.start.width, f.goal.width * .8f, k);
                    Rect r = Box(point.x, point.y, size);
                    effects.Item(f.icon, Shift(r, 4, 9), 0, C(0x602F10, .25f));
                    effects.Item(f.icon, r, 15 * Mathf.Sin(Mathf.PI * k));
                }
                else
                {
                    float k = (age - .29f) / .23f;
                    for (int star = 0; star < 6; star++)
                    {
                        float a = star * Mathf.PI / 3;
                        var p = f.goal.center + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (45 + 58 * k);
                        effects.Icon(Mark.Sparkle, Box(p.x, p.y, 40 - 32 * k), C(0xFFB42B, 1 - k));
                    }
                }
            }
            ShowChime(t);
            effects.End();
        }
    }
}
