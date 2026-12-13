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
            if (!save.still) flights.Add(new Flight(Room.pieces[id].icon, from, to, delay));
        }

        void Animate()
        {
            effects.Begin();
            float t = Time.unscaledTime;
            if (selected >= 0 && selected < targets.Count)
            {
                var r = Pad(targets[selected].rect, 5);
                effects.Shape(r, C(0xFFDC5B, .3f), 25);
                effects.Icon(Mark.Next, Box(r.x + 9, r.center.y, 61), Red);
            }
            else
            {
                int hot = pressed != -1 ? pressed : hovered;
                if (hot >= 0 && hot < targets.Count)
                {
                    var r = targets[hot].rect;
                    effects.Shape(r, pressed != -1 ? C(0x23362B, .13f) : C(0xFFFFFF, .13f),
                        r.width < 160 ? r.width * .5f : r.height * .45f);
                }
                else if (hot < -1 && Playing)
                {
                    int id = -hot - 2;
                    if ((board.Remaining & (1 << id)) != 0 && board.Blockers(id) == 0)
                    {
                        var r = ScreenItem(id);
                        if (roomRect.Contains(r.min) && roomRect.Contains(r.max))
                        {
                            var p = Room.pieces[id];
                            effects.Item(p.icon, Pad(r, pressed != -1 || save.still ? 0 : 4), p.tilt,
                                pressed != -1 ? C(0xE8CF96) : Color.white);
                        }
                    }
                }
            }
            if (Playing && (suggested >= 0 || board.Clear))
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
            effects.End();
        }
    }
}
