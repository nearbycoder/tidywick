using System;
using UnityEngine;

namespace Tidywick
{
    public sealed partial class TidywickGame
    {
        readonly struct Target
        {
            public readonly Rect rect;
            public readonly Action act;
            public readonly int item;
            public Target(Rect rect, Action act, int item) { this.rect = rect; this.act = act; this.item = item; }
        }

        int selected = -1, hovered = -1, pressed = -1;
        Vector2 down, panStart;
        bool pinching, dragging, touching;
        float pinchDistance;
        Vector2 pinchAt;
        bool Playing => view == View.Game && sheet == Sheet.None && !loading && !loadFailed;

        void Register(Rect rect, Action action, int item = -1) => targets.Add(new Target(rect, action, item));

        Vector2 Local(Vector2 screen) => new Vector2(screen.x - safe.xMin, safe.yMax - screen.y) / canvas.scaleFactor;
        Vector2 World(Vector2 screen) => (screen - roomRect.position - pan) / zoom;

        Rect ScreenItem(int id)
        {
            var p = board.Pieces[id];
            return Box(roomRect.x + pan.x + p.x * zoom, roomRect.y + pan.y + p.y * zoom, p.size * zoom);
        }

        int TargetAt(Vector2 at)
        {
            for (int i = targets.Count - 1; i >= 0; i--)
                if (targets[i].item < 0 && targets[i].rect.Contains(at)) return i;
            if (!Playing || !roomRect.Contains(at) || board.Clear) return -1;
            Vector2 point = World(at);
            if (suggested >= 0 && board.Visible(suggested))
            {
                var goal = board.Pieces[suggested];
                if ((point - new Vector2(goal.x, goal.y)).magnitude < goal.size / 2 + 12) return -suggested - 2;
            }
            int hit = CanvasKit.HitPiece(board, point, zoom);
            return hit < 0 ? -1 : -hit - 2;
        }

        void Activate(int target)
        {
            selected = hovered = pressed = -1;
            if (target < -1 && Playing) Pick(-target - 2);
            else if (target >= 0 && target < targets.Count)
            {
                if (targets[target].item >= 0) { Pick(targets[target].item); return; }
                score.Click();
                targets[target].act();
            }
        }

        void Back()
        {
            if (loadFailed) { loadFailed = false; dirty = true; return; }
            switch (sheet)
            {
                case Sheet.Menu: Show(Sheet.None); break;
                case Sheet.How: Show(returnTo); break;
                case Sheet.Rooms: Show(beforeRooms); break;
                case Sheet.Chapters: Show(beforeChapters); break;
                case Sheet.Memory: Show(Sheet.Rooms); break;
                case Sheet.Restart: Show(Sheet.Menu); break;
                case Sheet.Intro: BeginRoom(); break;
                case Sheet.Found: OpenRooms(); break;
                default:
                    if (zoom > 1) ResetZoom();
                    else if (view == View.Finale) StartView(View.Cover);
                    else OpenMenu();
                    break;
            }
        }

        void ReadInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Back(); return; }
            if (sheet == Sheet.Rooms)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) { Browse(-1); return; }
                if (Input.GetKeyDown(KeyCode.RightArrow)) { Browse(1); return; }
            }
            if (sheet == Sheet.Chapters)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) { BrowseBook(-1); return; }
                if (Input.GetKeyDown(KeyCode.RightArrow)) { BrowseBook(1); return; }
            }
            if (Input.GetKeyDown(KeyCode.Tab) && targets.Count > 0)
            {
                if (Playing && zoom > 1) ResetZoom();
                int direction = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? -1 : 1;
                selected = selected < 0 ? (direction == 1 ? 0 : targets.Count - 1) :
                    (selected + direction + targets.Count) % targets.Count;
                return;
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            {
                if (selected >= 0 && selected < targets.Count) Activate(selected);
                else if (sheet == Sheet.Intro) BeginRoom();
                else if (sheet == Sheet.Found) Advance();
                else if (sheet == Sheet.None && view == View.Cover) Continue();
                else if (Playing && board.Clear) FindStar();
                return;
            }
            if (Playing)
            {
                if (Input.GetKeyDown(KeyCode.U) || Input.GetKeyDown(KeyCode.Z)) { Undo(); return; }
                if (Input.GetKeyDown(KeyCode.H)) { Hint(); return; }
                if (!board.Clear)
                {
                    if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) ToggleZoom();
                    if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) ResetZoom();
                    float delta = Input.mouseScrollDelta.y;
                    Vector2 where = Local(Input.mousePosition);
                    if (Mathf.Abs(delta) > .01f && roomRect.Contains(where))
                        ZoomAt(zoom * Mathf.Exp(delta * .14f), where);
                }
            }
            int fingers = Input.touchCount;
            if (fingers >= 2)
            {
                hovered = pressed = -1;
                if (!Playing || board.Clear) return;
                var a = Local(Input.GetTouch(0).position);
                var b = Local(Input.GetTouch(1).position);
                var center = (a + b) * .5f;
                float distance = Mathf.Max(1, Vector2.Distance(a, b));
                if (!pinching)
                {
                    if (!roomRect.Contains(center)) return;
                    pinching = true;
                    pinchDistance = distance / zoom;
                    pinchAt = World(center);
                }
                zoom = Mathf.Clamp(distance / pinchDistance, 1, 3.5f);
                pan = center - roomRect.position - pinchAt * zoom;
                ApplyZoom();
                return;
            }
            if (pinching)
            {
                if (fingers == 0) { pinching = false; touching = false; }
                return;
            }
            if (fingers == 1)
            {
                touching = true;
                Touch touch = Input.GetTouch(0);
                var point = Local(touch.position);
                if (touch.phase == TouchPhase.Began) Press(point);
                else if (touch.phase == TouchPhase.Canceled) pressed = -1;
                else if (touch.phase == TouchPhase.Ended) Release(point);
                else Drag(point);
                return;
            }
            if (touching) { touching = false; hovered = pressed = -1; return; }
            Vector2 mouse = Local(Input.mousePosition);
            hovered = TargetAt(mouse);
            if (Input.GetMouseButtonDown(0)) Press(mouse);
            if (Input.GetMouseButton(0)) Drag(mouse);
            if (Input.GetMouseButtonUp(0)) Release(mouse);
        }

        void Press(Vector2 at)
        {
            selected = -1;
            pressed = TargetAt(at);
            dragging = false;
            down = at;
            panStart = pan;
            if (view == View.Game) score.Wake();
        }

        void Drag(Vector2 at)
        {
            if (!Playing || zoom <= 1 || !roomRect.Contains(down)) return;
            var delta = at - down;
            if (delta.sqrMagnitude > 18 * 18) dragging = true;
            if (!dragging) return;
            pan = panStart + delta;
            ApplyZoom();
        }

        void Release(Vector2 at)
        {
            int previous = pressed;
            pressed = -1;
            if ((sheet == Sheet.Rooms || sheet == Sheet.Chapters) &&
                Mathf.Abs(at.x - down.x) > 142 && Mathf.Abs(at.y - down.y) < 105)
            {
                int step = at.x < down.x ? 1 : -1;
                if (sheet == Sheet.Rooms) Browse(step);
                else BrowseBook(step);
                return;
            }
            if (dragging || previous == -1) return;
            bool jitter = Vector2.Distance(at, down) < 22;
            if (TargetAt(at) == previous || jitter) Activate(previous);
        }

        void ResetZoom()
        {
            pan = Vector2.zero;
            zoom = 1;
            ApplyZoom();
        }

        void ToggleZoom()
        {
            if (zoom > 1.05f) ResetZoom();
            else ZoomAt(2.15f, roomRect.center);
        }

        void CenterRoom(Vector2 focus)
        {
            pan = roomRect.size * .5f - focus * zoom;
            ApplyZoom();
        }

        void ZoomAt(float amount, Vector2 at)
        {
            Vector2 from = World(at);
            zoom = Mathf.Clamp(amount, 1, 3.5f);
            pan = at - roomRect.position - from * zoom;
            ApplyZoom();
        }

        void ApplyZoom()
        {
            pan.x = Mathf.Clamp(pan.x, 1000 * (1 - zoom), 0);
            pan.y = Mathf.Clamp(pan.y, 1250 * (1 - zoom), 0);
            var room = scene.root;
            room.pivot = new Vector2(0, 1);
            room.anchorMin = room.anchorMax = Vector2.up;
            room.sizeDelta = roomRect.size;
            room.localScale = new Vector3(zoom, zoom, 1);
            room.anchoredPosition = new Vector2(pan.x, -pan.y);
            dirty = true;
        }
    }
}
