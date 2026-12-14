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
            public readonly string description;
            public readonly CanvasKit.Group graphics;
            public Target(Rect rect, Action act, int item, string description, CanvasKit.Group graphics = default)
            {
                this.rect = rect;
                this.act = act;
                this.item = item;
                this.description = description;
                this.graphics = graphics;
            }
        }

        int selected = -1, hovered = -1, pressed = -1;
        Vector2 down, panStart;
        bool pinching, dragging, touching, inspecting;
        float pressStart;
        int inspected = -1;
        float pinchDistance;
        Vector2 pinchAt;
        bool Playing => view == View.Game && sheet == Sheet.None && !loading && !loadFailed;

        void Register(Rect rect, Action action, string description, CanvasKit.Group graphics = default) =>
            targets.Add(new Target(rect, action, -1, description, graphics));

        void RegisterPiece(int id) => targets.Add(new Target(ScreenItem(id), null, id, null));

        void CancelGesture()
        {
            inspected = selected = hovered = pressed = -1;
            inspecting = dragging = false;
        }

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
            CancelGesture();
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
            if (inspecting) { CancelGesture(); return; }
            if (loadFailed) { CancelGesture(); loadFailed = false; dirty = true; return; }
            switch (sheet)
            {
                case Sheet.Menu: Show(Sheet.None); break;
#if UNITY_IOS && !UNITY_EDITOR
                case Sheet.Basket: DismissBasket(); break;
                case Sheet.Privacy: ClosePrivacy(); break;
#endif
                case Sheet.How: Show(returnTo); break;
                case Sheet.Rooms: Show(beforeRooms); break;
                case Sheet.Chapters: Show(beforeChapters); break;
                case Sheet.Songs: CloseSongs(); break;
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
            if (sheet == Sheet.Songs)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) { BrowseSongs(-1); return; }
                if (Input.GetKeyDown(KeyCode.RightArrow)) { BrowseSongs(1); return; }
                for (int i = 0; i < Island.ChapterSize; i++)
                {
                    if (!Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) continue;
                    PlayKey(songChapter * Island.ChapterSize + i);
                    return;
                }
            }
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
                MoveFocus(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? -1 : 1);
                return;
            }
            if (Playing && !board.Clear)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) { ChoosePiece(Vector2.left); return; }
                if (Input.GetKeyDown(KeyCode.RightArrow)) { ChoosePiece(Vector2.right); return; }
                if (Input.GetKeyDown(KeyCode.UpArrow)) { ChoosePiece(Vector2.down); return; }
                if (Input.GetKeyDown(KeyCode.DownArrow)) { ChoosePiece(Vector2.up); return; }
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            {
                if (selected >= 0 && selected < targets.Count) Activate(selected);
                else if (loadFailed) Retry();
                else if (sheet == Sheet.Intro) BeginRoom();
                else if (sheet == Sheet.Found) Advance();
                else if (sheet == Sheet.None && view == View.Cover) Continue();
                else if (Playing && board.Clear) FindStar();
                else if (Playing && suggested >= 0) Pick(suggested);
                return;
            }
            if (Playing)
            {
                if (Input.GetKeyDown(KeyCode.U) || Input.GetKeyDown(KeyCode.Z)) { CancelGesture(); Undo(); return; }
                if (Input.GetKeyDown(KeyCode.H)) { CancelGesture(); Hint(); return; }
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
                CancelGesture();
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
                else if (touch.phase == TouchPhase.Canceled) CancelGesture();
                else if (touch.phase == TouchPhase.Ended) Release(point);
                else Drag(point);
                return;
            }
            if (touching) { touching = false; CancelGesture(); return; }
            Vector2 mouse = Local(Input.mousePosition);
            hovered = TargetAt(mouse);
            if (Input.GetMouseButtonDown(0)) Press(mouse);
            if (Input.GetMouseButton(0)) Drag(mouse);
            if (Input.GetMouseButtonUp(0)) Release(mouse);
        }

        void Press(Vector2 at)
        {
            CancelGesture();
            pressStart = Time.unscaledTime;
            pressed = TargetAt(at);
            dragging = false;
            down = at;
            panStart = pan;
            if (view == View.Game) score.Wake();
        }

        void Drag(Vector2 at)
        {
            if (!Playing || !roomRect.Contains(down)) return;
            var delta = at - down;
            // Holding a piece turns the pointer into a loupe. Slide across
            // the pile to inspect more things. Lifting never takes one.
            if (pressed < -1 && !dragging && !inspecting && delta.sqrMagnitude < 25 * 25 &&
                Time.unscaledTime - pressStart >= .38f) inspecting = true;
            if (inspecting)
            {
                int target = TargetAt(at);
                inspected = target < -1 ? -target - 2 : -1;
                return;
            }
            if (zoom <= 1) return;
            if (delta.sqrMagnitude > 18 * 18) dragging = true;
            if (!dragging) return;
            pan = panStart + delta;
            ApplyZoom();
        }

        void Release(Vector2 at)
        {
            if (inspecting) { CancelGesture(); return; }
            int previous = pressed;
            pressed = -1;
            if ((sheet == Sheet.Rooms || sheet == Sheet.Chapters || sheet == Sheet.Songs) &&
                Mathf.Abs(at.x - down.x) > 142 && Mathf.Abs(at.y - down.y) < 105)
            {
                int step = at.x < down.x ? 1 : -1;
                if (sheet == Sheet.Rooms) Browse(step);
                else if (sheet == Sheet.Songs) BrowseSongs(step);
                else BrowseBook(step);
                return;
            }
            if (dragging || previous == -1) return;
            bool jitter = Vector2.Distance(at, down) < 22;
            if (TargetAt(at) == previous || jitter) Activate(previous);
        }

        void MoveFocus(int direction)
        {
            // Treat the entire pile as one Tab stop. Arrow keys explore the
            // pieces, so every main control stays a few keystrokes away.
            int n = targets.Count;
            int next = selected < 0 ? (direction == 1 ? 0 : n - 1) : (selected + direction + n) % n;
            if (Playing && !board.Clear && targets[next].item >= 0)
            {
                if (selected >= 0 && targets[selected].item < 0)
                {
                    ChoosePiece(Vector2.zero);
                    return;
                }
                for (int i = 0; i < n && targets[next].item >= 0; i++) next = (next + direction + n) % n;
            }
            FocusTarget(next);
        }

        void ChoosePiece(Vector2 direction)
        {
            bool moving = selected >= 0 && selected < targets.Count && targets[selected].item >= 0;
            Vector2 origin = moving ? targets[selected].rect.center : roomRect.center;
            int best = -1;
            float score = float.PositiveInfinity;
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i].item < 0 || i == selected) continue;
                var delta = targets[i].rect.center - origin;
                float forward = Vector2.Dot(delta, direction);
                if (moving && forward <= 0) continue;
                float distance = delta.sqrMagnitude;
                if (moving) distance += (distance - forward * forward) * 3;
                if (distance >= score) continue;
                score = distance;
                best = i;
            }
            if (best >= 0) FocusTarget(best);
        }

        void FocusTarget(int index)
        {
            selected = index;
            var target = targets[index];
            if (target.item >= 0 && zoom > 1 && !Pad(roomRect, -64).Contains(target.rect.center))
            {
                var p = board.Pieces[target.item];
                CenterRoom(new Vector2(p.x, p.y));
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            TidywickFocus(target.item >= 0 ? ItemName(target.item) + ". " + ItemUse(target.item) : target.description);
#endif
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
