using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Random = System.Random;

namespace Tidywick.Editor
{
    public static class Checks
    {
        static int checks;
        static void Verify(bool ok, string message)
        {
            checks++;
            if (!ok) throw new Exception("Tidywick validation failed: " + message);
        }

        [MenuItem("Tidywick/Run checks")]
        public static void Run()
        {
            checks = 0;
            var island = JsonUtility.FromJson<Island>(Resources.Load<TextAsset>("Content/island").text);
            island.Compile();
            var journal = Journal.Decode(island, "");
            Verify(journal.Stars == 0 && journal.CanVisit(0) && !journal.CanVisit(1), "new journal");
            Verify(Journal.Decode(island, "{broken").Stars == 0, "malformed journal");
            CheckExpansion(island);
            CheckRewardJournal(island);
            int total = 0, trials = Environment.GetCommandLineArgs().Contains("-stress") ? 500 : 12;
            var types = new HashSet<string>();
            var random = new Random(2309);
            var scores = new HashSet<string>();
            foreach (var chapter in island.chapters)
            {
                var notes = island.rooms.Where(r => r.chapter == chapter).Select(r => r.pitch);
                Verify(scores.Add(string.Join(",", notes)), "repeated melody in " + chapter.name);
                Verify(File.Exists("Assets/StreamingAssets/sheets/" + chapter.key + ".png"), "items " + chapter.key);
                Verify(CanvasKit.Art("preview-" + chapter.key), "preview " + chapter.key);
                Verify(chapter == island.chapters[0] || File.Exists("Assets/StreamingAssets/endings/" + chapter.key + ".jpg"), "ending " + chapter.key);
                Verify(!string.IsNullOrWhiteSpace(chapter.caption), "missing ending text");
            }
            foreach (Room room in island.rooms)
            {
                Verify(!string.IsNullOrWhiteSpace(room.introduction) && !string.IsNullOrWhiteSpace(room.note)
                    && !string.IsNullOrWhiteSpace(room.discovery), "story for " + room.name);
                Verify(File.Exists("Assets/StreamingAssets/rooms/" + room.key + ".jpg"), "room " + room.key);
                Verify(Resources.Load<AudioClip>("Sound/star" + room.pitch), "musical note " + room.pitch);
                Verify(Board.Completed(room).Clear, "completed memory");
                var map = new Scatter(room);
                var twin = new Scatter(room);
                var board = new Board(room, map);
                Verify(board.Pieces.Length >= 200 && board.Pieces.Length <= 300, "per-room density");
                Verify(board.DrawOrder.SequenceEqual(twin.drawOrder), "consistent depth order");
                total += board.Pieces.Length;
                for (int id = 0; id < board.Pieces.Length; id++)
                {
                    Piece item = board.Pieces[id];
                    types.Add(room.chapter.items[item.icon]);
                    Verify(item.x == twin.pieces[id].x && item.y == twin.pieces[id].y, "consistent points");
                    if (board.Cover(id) >= 0) Verify(board.Tap(id) == Move.Covered && !board.CanUndo, "covered item");
                }
                Verify(board.Undo() == -1 && board.Tap(-1) == Move.Invalid, "empty undo");
                CheckBasket(board);
                CheckExtraSpaces(board, map);
                Solve(board);
                Verify(board.PackedCount == board.Pieces.Length && board.Hint() == -1, "clear");
                Verify(Board.Restore(room, board.Save(), map).Clear, "restore clear");
                Verify(!Board.Restore(room, new[] { int.MaxValue }, map).CanUndo, "corrupt save");
                while (board.CanUndo) board.Undo();
                Verify(board.PackedCount == 0 && !board.State.HasItems && board.Save().Length == 0, "undo all");
                for (int trial = 0; trial < trials; trial++)
                {
                    board = new Board(room, map);
                    int length = random.Next(15, 440);
                    for (int i = 0; i < length && !board.Clear; i++)
                    {
                        int action = random.Next(12);
                        if (action == 0) board.Undo();
                        else if (action < 6) board.Tap(board.Hint());
                        else board.Tap(random.Next(board.Pieces.Length));
                    }
                    var clone = Board.Restore(room, board.Save(), map);
                    Verify(clone.State.Same(board.State), "replay snapshot");
                    Solve(clone);
                }
                Debug.Log($"Checked {room.name} / {board.Pieces.Length} items, {room.icons.Length} types, {trials} randomized games");
            }
            for (int i = 0; i < island.rooms.Length; i++)
            {
                journal.current = i;
                journal.pages[i].found = true;
                journal.pages[i].entered = true;
                var roundTrip = Journal.Decode(island, JsonUtility.ToJson(journal));
                Verify(roundTrip.current == i && roundTrip.Stars == i + 1, "unlock progress");
            }
            Verify(journal.NextChapter(0) == -1, "all chapters completed");
            Verify(types.Count == island.chapters.SelectMany(chapter => chapter.items).Distinct().Count(), "all objects used");
            var progress = Journal.Decode(island, "");
            for (int chapter = 0; chapter < island.chapters.Length; chapter++)
            {
                int start = chapter * Island.ChapterSize;
                Verify(progress.ResumeIndex(chapter) == start && progress.CanVisit(start), "independent start");
                Verify(!progress.CanVisit(start + 1), "locked second room");
                progress.current = start;
                progress.pages[start].found = true;
                Verify(progress.CanVisit(start + 1) && progress.ResumeIndex(chapter) == start + 1, "next open room");
                progress.pages[start].replaying = true;
                Verify(Journal.Decode(island, JsonUtility.ToJson(progress)).ResumeIndex(chapter) == start, "resume replay");
            }
            Debug.Log($"TIDYWICK PASS / {checks} checks, {island.rooms.Length} rooms, {types.Count} types, {total} pickups.");
        }

        // Old players can have an unfinished room, six earned stars or
        // an open ending. Appending a new book must preserve each case.
        static void CheckExpansion(Island island)
        {
            int count = Math.Min(60, island.rooms.Length - Island.ChapterSize);
            if (count < Island.ChapterSize) return;
            var old = Journal.Decode(island, "");
            Array.Resize(ref old.pages, count);
            old.current = count - 1;
            old.quiet = true;
            for (int i = 0; i < count; i++)
            {
                old.pages[i].entered = true;
                old.pages[i].found = i != old.current;
            }
            var play = new Board(island.rooms[old.current]);
            for (int step = 0; step < 23; step++) play.Tap(play.Hint());
            old.pages[old.current].moves = play.Save();
            var updated = Journal.Decode(island, JsonUtility.ToJson(old));
            Verify(updated.current == old.current && updated.Stars == count - 1 && updated.quiet, "upgrade journal");
            Verify(updated.pages.Length == island.rooms.Length && updated.CanVisit(count)
                && !updated.pages[count].entered && !updated.CanVisit(count + 1), "new chapter starts fresh");
            Verify(Board.Restore(island.rooms[updated.current], updated.pages[updated.current].moves)
                .State.Same(play.State), "upgrade in-progress puzzle");
            old.atEnding = old.pages[old.current].found = true;
            updated = Journal.Decode(island, JsonUtility.ToJson(old));
            Verify(updated.atEnding && updated.Stars == count &&
                updated.NextChapter(count / Island.ChapterSize - 1) == count / Island.ChapterSize, "next book after old ending");
        }

        static void CheckRewardJournal(Island island)
        {
            var journal = Journal.Decode(island, "");
            var board = new Board(island.rooms[0]);
            CheckBasket(board);
            board.Expand();
            foreach (int id in board.DrawOrder)
                if (!board.Full && board.Visible(id) && !board.IsOpen(id) && board.Cover(id) == -1)
                    board.Tap(id);
            var page = journal.pages[0];
            page.entered = page.extraSpaces = journal.hideOffers = true;
            page.moves = board.Save();
            var resumed = Journal.Decode(island, JsonUtility.ToJson(journal));
            Verify(resumed.hideOffers && !resumed.pages[1].extraSpaces, "video preference and room scope");
            var loaded = resumed.pages[0];
            var restored = Board.Restore(island.rooms[0], loaded.moves, expanded: loaded.extraSpaces);
            Verify(restored.Full && restored.Expanded && restored.State.Same(board.State), "resume seven items from disk");
            page.found = true;
            Verify(!Journal.Decode(island, JsonUtility.ToJson(journal)).pages[0].extraSpaces, "forget reward on completion");
            page.found = false;
            journal.version--;
            resumed = Journal.Decode(island, JsonUtility.ToJson(journal));
            Verify(resumed.hideOffers && !resumed.pages[0].extraSpaces && resumed.pages[0].moves.Length == 0,
                "changed room layout resets the run and preserves privacy settings");
        }

        static void CheckBasket(Board board)
        {
            foreach (int id in board.DrawOrder)
                if (board.Cover(id) == -1 && !board.IsOpen(id))
                {
                    bool full = board.Full;
                    var packed = board.State;
                    Move result = board.Tap(id);
                    if (full)
                    {
                        Verify(result == Move.Full && board.State == packed, "basket overflow");
                        int slot = board.State.Slot(1);
                        Verify(board.Tap(slot) == Move.Returned && board.Tap(slot) == Move.Stashed, "return and re-stash");
                        break;
                    }
                    Verify(result == Move.Stashed, "stash");
                }
            Verify(board.Full, "reachable full basket");
        }

        static void CheckExtraSpaces(Board original, Scatter layout)
        {
            Verify(original.Full && !original.Expanded && original.Spaces == 5, "free capacity");
            var board = Board.Restore(original.Room, original.Save(), layout);
            board.Expand();
            board.Expand();
            Verify(!board.Full && board.Spaces == 7 && board.State.Same(original.State), "single room upgrade");
            foreach (int id in board.DrawOrder)
            {
                if (board.Full) break;
                if (board.Visible(id) && board.Cover(id) == -1 && !board.IsOpen(id)) board.Tap(id);
            }
            Verify(board.Full && board.State.Slot(6) >= 0, "seven reachable spaces");
            var clone = Board.Restore(board.Room, board.Save(), layout, expanded: true);
            Verify(clone.Full && clone.Expanded && clone.State.Same(board.State), "restore both bonus pockets");
            int last = clone.State.Slot(6);
            Verify(clone.Tap(last) == Move.Returned && clone.Undo() == last && clone.Full, "return seventh spare");
            Solve(clone);
            while (board.CanUndo) board.Undo();
            Verify(board.Expanded && !board.State.HasItems && !original.Expanded, "reward survives undo only in its run");
        }

        static void Solve(Board board)
        {
            int limit = board.Pieces.Length * 3;
            while (!board.Clear && limit-- > 0)
            {
                int id = board.Hint();
                var before = board.State;
                var move = board.Tap(id);
                Verify(move == Move.Packed || move == Move.Stashed || move == Move.Returned, "legal hint");
                if (board.PackedCount > before.PackedCount + 1)
                {
                    Verify(board.Undo() == id && board.State.Same(before), "undo auto-transfer");
                    board.Tap(id);
                }
            }
            Verify(board.Clear && !board.State.HasItems, board.Room.name + " hint loop or deadlock");
        }
    }
}
