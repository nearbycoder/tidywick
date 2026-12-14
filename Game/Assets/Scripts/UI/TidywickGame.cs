using System;
using System.Collections.Generic;
using UnityEngine;
using static Tidywick.CanvasKit;

namespace Tidywick
{
    // One scene, with a drawing layer for the table, a clipped and zoomable
    // room, stationary controls, modal sheets, and short-lived effects.
    public sealed partial class TidywickGame : MonoBehaviour
    {
        enum View { Cover, Game, Finale }
        enum Sheet { None, Intro, Menu, How, Rooms, Chapters, Restart, Found, Memory, Songs, Basket, Privacy }

        Island island;
        Journal save;
        Board board;
        Score score;
        Room Room => board.Room;
        Page Current => save.pages[save.current];
        View view;
        Sheet sheet;
        Sheet returnTo;
        int memory, browseChapter;
        int CurrentChapter => save.current / Island.ChapterSize;
        int ChapterStart => CurrentChapter * Island.ChapterSize;
        Canvas canvas;
        CanvasKit table, clip, scene, panel, modal, effects;
        PileSurface pile;
        Vector2 pan;
        float zoom = 1, width, height, left, top;
        Rect safe, full, roomRect;
        int lastWidth, lastHeight;
        bool wide, unsaved;
        string message;
        float messageEnd;
        int suggested = -1;
        float suggestedUntil;
        bool dirty;
        readonly List<Target> targets = new List<Target>();
        readonly List<Flight> flights = new List<Flight>();
        readonly Rect[] slots = new Rect[Board.MaxCapacity];
        readonly Dictionary<int, Rect> destinations = new Dictionary<int, Rect>();

        static Color C(uint rgb, float alpha = 1) => new Color32(
            (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(alpha * 255));
        static readonly Color Ink = C(0x154D50), Muted = C(0x507170), Cream = C(0xFFF9E9),
            Red = C(0xAD4129), Teal = C(0x167875), Yellow = C(0xFFBF43), White = Color.white;

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Input.multiTouchEnabled = true;
            island = JsonUtility.FromJson<Island>(Resources.Load<TextAsset>("Content/island").text);
            island.Compile();
#if TIDYWICK_VERIFY_PLAYER
            save = Journal.Decode(island, "");
            save.silent = save.quiet = save.still = true;
            Application.runInBackground = true;
#else
            save = Journal.Read(island);
#endif
            score = new Score(gameObject, island, save);
            score.Chimed += NotePlayed;
            score.SongFinished += () => { if (sheet == Sheet.Songs || view == View.Finale) dirty = true; };

            canvas = new GameObject("Tidywick", typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var safeArea = new CanvasKit(canvas.transform, "Safe area");
            table = new CanvasKit(safeArea.root, "Table");
            clip = new CanvasKit(safeArea.root, "Room viewport", true);
            scene = new CanvasKit(clip.root, "Objects");
            pile = new GameObject("Pile", typeof(RectTransform), typeof(CanvasRenderer), typeof(PileSurface)).GetComponent<PileSurface>();
            pile.transform.SetParent(scene.root, false);
            pile.raycastTarget = false;
            Stretch(pile.rectTransform);
            panel = new CanvasKit(safeArea.root, "Packing list");
            modal = new CanvasKit(safeArea.root, "Journal");
            effects = new CanvasKit(safeArea.root, "Feedback");
            Layout();
#if UNITY_WEBGL && !UNITY_EDITOR
            // The site already showed the title and its Play button.
            int initial = -1;
            bool play = false;
            foreach (string part in Application.absoluteURL.Split('?', '&', '#'))
            {
                if (part == "play=1") play = true;
                if (part.StartsWith("chapter=", StringComparison.Ordinal) &&
                    int.TryParse(part.Substring(8), out int n) && n > 0 && n <= island.chapters.Length)
                    initial = n - 1;
            }
            if (initial >= 0) StartChapter(initial);
            else if (play) Continue();
#endif
            Draw();
        }

        void Layout()
        {
            CancelGesture();
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            safe = Screen.safeArea;
#if TIDYWICK_VERIFY_PLAYER && UNITY_IOS
            if (proofTexture)
            {
                lastWidth = proofTexture.width;
                lastHeight = proofTexture.height;
                safe = proofSafe;
            }
#endif
            if (safe.width <= 0 || safe.height <= 0) safe = new Rect(0, 0, lastWidth, lastHeight);
            wide = safe.width / safe.height >= 1.015f;
            float scale = wide ? Mathf.Min(safe.width / 1680, safe.height / 1330)
                                : Mathf.Min(safe.width / 1000, safe.height / 1850);
            scale = Mathf.Max(.05f, scale);
            canvas.scaleFactor = scale;
            var safeRoot = (RectTransform)table.root.parent;
            safeRoot.offsetMin = safe.min / scale;
            safeRoot.offsetMax = (safe.max - new Vector2(lastWidth, lastHeight)) / scale;
            full = new Rect(-safe.xMin / scale, -(lastHeight - safe.yMax) / scale, lastWidth / scale, lastHeight / scale);
            width = safe.width / scale;
            height = safe.height / scale;
            left = (width - (wide && !Spread ? 1640 : 1000)) / 2;
            top = (height - (wide ? 1250 : 1850)) / 2;
            roomRect = new Rect(left, top + (wide ? 0 : 315), 1000, 1250);
            Place(clip.root, roomRect);
            ResetZoom();
            flights.Clear();
            dirty = true;
        }

        void Update()
        {
            bool resized = Screen.width != lastWidth || Screen.height != lastHeight || safe != Screen.safeArea;
#if TIDYWICK_VERIFY_PLAYER && UNITY_IOS
            if (proofTexture) resized = false;
#endif
            if (resized) Layout();
            if (message != null && Time.unscaledTime >= messageEnd) { message = null; dirty = true; }
            if (suggested != -1 && Time.unscaledTime > suggestedUntil) { suggested = -1; dirty = true; }
            if (dirty) Draw();
            if (loading)
            {
                effects.Begin();
                effects.End();
                return;
            }
#if !TIDYWICK_VERIFY_PLAYER
            ReadInput();
#endif
            if (dirty) Draw();
            Animate();
        }

        void Draw()
        {
            dirty = false;
            targets.Clear();
            notesFirst = -1;
            destinations.Clear();
            scene.Begin(); panel.Begin(); table.Begin(); modal.Begin();
            clip.root.gameObject.SetActive(view == View.Game);
            if (view == View.Game) DrawGame();
            else if (view == View.Cover) DrawCover();
            else DrawFinale();
            if (sheet != Sheet.None)
            {
                targets.Clear();
                DrawSheet();
            }
            if (loading || loadFailed) DrawLoad();
            if (unsaved) modal.Label("Progress is only available this session", new Rect(0, height - 50, width, 45), 26, White, Face.Bold);
            scene.End(); panel.End(); table.End(); modal.End();
#if UNITY_WEBGL && !UNITY_EDITOR
            Announce();
#endif
        }

        void Show(Sheet next)
        {
            if (sheet == Sheet.Songs && next != sheet) score.StopSong();
            sheet = next;
            CancelGesture();
            flights.Clear();
            dirty = true;
        }

        void StartView(View next)
        {
            view = next;
            Show(Sheet.None);
            ClearMessage();
            ResetZoom();
        }

        void Continue()
        {
            if (save.atEnding) ShowEnding(CurrentChapter);
            else Visit(save.current);
        }

        void StartChapter(int index)
        {
            int room = save.ResumeIndex(index);
            if (save.pages[room].Solved) ShowEnding(index);
            else Visit(room);
        }

        void Visit(int index, bool replay = false)
        {
            if (!save.CanVisit(index)) return;
            Prepare(index, replay);
        }

        void Enter(int index, bool replay)
        {
            score.StopSong();
            save.current = index;
            save.atEnding = false;
            var page = Current;
            if (replay)
            {
                page.moves = Array.Empty<int>();
                page.extraSpaces = false;
                page.replaying = page.found;
            }
            board = page.Solved ? Board.Completed(island.rooms[index])
                                : Board.Restore(island.rooms[index], page.moves, expanded: page.extraSpaces);
#if UNITY_IOS && !UNITY_EDITOR
            offerSeen = false;
#endif
            StartView(View.Game);
            if (!page.entered)
            {
                Show(Sheet.Intro);
                score.Arrive(index);
            }
            else if (page.Solved) Show(Sheet.Found);
            Persist();
        }

        void BeginRoom()
        {
            Current.entered = true;
            Persist();
            Show(Sheet.None);
        }

        void Persist()
        {
            if (view == View.Game && board != null) Current.moves = Current.Solved ? Array.Empty<int>() : board.Save();
#if !TIDYWICK_VERIFY_PLAYER
            unsaved = !save.Write();
#endif
        }

        void FindStar()
        {
            if (view != View.Game || !board.Clear || sheet != Sheet.None) return;
            Current.found = true;
            Current.replaying = false;
            Current.extraSpaces = false;
            Current.moves = Array.Empty<int>();
            score.Song(ChapterStart, save.current % Island.ChapterSize + 1);
            Show(Sheet.Found);
            ClearMessage();
            Persist();
        }

        void Advance()
        {
            if ((save.current + 1) % Island.ChapterSize == 0) ShowEnding(CurrentChapter);
            else Visit(save.current + 1);
        }

        void ShowEnding(int chapter)
        {
            if (loading || save.ChapterStars(chapter) != Island.ChapterSize) return;
            StartCoroutine(LoadEnding(chapter));
        }

        void PlayNextChapter()
        {
            int next = save.NextChapter(CurrentChapter);
            if (next >= 0) StartChapter(next);
            else { OpenRooms(); OpenChapters(); }
        }

        void Say(string words, float seconds = 3.2f)
        {
            message = words;
            messageEnd = Time.unscaledTime + seconds;
            dirty = true;
        }

        void ClearMessage()
        {
            message = null;
            suggested = -1;
            dirty = true;
        }

        void Hint(int id = -1)
        {
            if (board.Clear) { ResetZoom(); Say("Tap the singing star!"); return; }
            if (id < 0) id = board.Hint();
            bool covered = board.Cover(id) >= 0;
            while (board.Cover(id) >= 0) id = board.Cover(id);
            if (board.Full && board.Visible(id) && !board.IsOpen(id))
            {
                // A picture clue may lead to a future object. If there is
                // no space, show a legal step instead of a blocked pickup.
                id = board.Hint();
                covered = false;
            }
            suggested = id;
            suggestedUntil = Time.unscaledTime + 5;
            var piece = board.Pieces[id];
            string name = Room.chapter.items[piece.icon].ToLowerInvariant();
            if (board.State.SlotOf(id) >= 0) Say("Put the " + name + " back for space.", 5);
            else
            {
                if (zoom > 1) CenterRoom(new Vector2(piece.x, piece.y));
                if (covered) Say("The " + name + " is on top.", 5);
                else Say((board.IsOpen(id) ? "Pack" : "Set aside") + " the " + name + ".", 5);
            }
        }

        void Pick(int id)
        {
            var before = board.State;
            int slot = before.SlotOf(id);
            Rect start = slot >= 0 ? slots[slot] : ScreenItem(id);
            int oldA = board.RequestAt(0), oldB = board.RequestAt(1);
            Move move = board.Tap(id);
            ClearMessage();
            if (move == Move.Invalid) return;
            if (move == Move.Covered) { score.Soft(); Hint(id); return; }
            if (move == Move.Full)
            {
                score.Soft();
#if UNITY_IOS && !UNITY_EDITOR
                if (CanOfferSpaces && !offerSeen) { OfferSpaces(); return; }
#endif
                Say("Basket full. Tap a spare to put it back.");
                return;
            }
            if (move == Move.Stashed)
            {
                Fly(id, start, slots[board.State.SlotOf(id)]);
                score.Pocket();
                Say("Saved for later. Tap to put it back.");
            }
            else if (move == Move.Returned)
            {
                Fly(id, start, ScreenItem(id));
                score.Soft();
                Say("Back where you found it.");
            }
            else
            {
                if (destinations.TryGetValue(board.Pieces[id].goal, out Rect goal)) Fly(id, start, goal);
                bool done = oldA != board.RequestAt(0) || oldB != board.RequestAt(1);
                score.Pack(done, board.PackedCount);
                if (done && !board.Clear) Say(Room.requests[board.Pieces[id].Request].name + " packed!", 1.9f);
                for (int s = 0; s < board.Spaces; s++)
                {
                    int other = before.Slot(s);
                    if (other < 0 || !board.IsPacked(other)) continue;
                    int card = board.RequestAt(0) == board.Pieces[other].Request ? 0 : 1;
                    Fly(other, slots[s], CardItem(card, board.Pieces[other].goal % 3), .09f);
                }
                if (board.Clear) { ResetZoom(); ClearMessage(); score.Arrive(save.current); }
            }
            selected = -1;
            Persist();
        }

        void Undo()
        {
            if (!board.CanUndo) { Say("Nothing to undo yet."); return; }
            var old = board.State;
            int id = board.Undo();
            int oldSlot = old.SlotOf(id);
            ClearMessage();
            flights.Clear();
            if (oldSlot >= 0) Fly(id, slots[oldSlot], ScreenItem(id));
            score.Soft();
            Persist();
            Say("Last move undone.", 1.7f);
        }

        void OnApplicationPause(bool paused) { if (paused && save != null) Persist(); }
        void OnApplicationQuit() { if (save != null) Persist(); }
    }
}
