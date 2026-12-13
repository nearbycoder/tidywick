using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Random = System.Random;

namespace Tidywick.Editor
{
    // Run in the pinned editor without any platform SDK or test-framework dependency.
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
            Verify(Journal.Decode(island, "{broken").Stars == 0, "recover malformed JSON");
            var all = new HashSet<int>();
            var random = new Random(2309);
            foreach (Room room in island.rooms)
            {
                Verify(Resources.Load<Texture2D>("Art/" + room.key) != null, "art for " + room.key);
                foreach (var piece in room.pieces) all.Add(piece.icon);
                var board = new Board(room);
                Verify(board.Undo() == -1 && board.Tap(-1) == Move.Invalid, "empty board");
                for (int id = 0; id < room.pieces.Length; id++)
                    if (board.Blockers(id) != 0) Verify(board.Tap(id) == Move.Covered && !board.CanUndo, "covered item");
                Solve(board);
                Verify(board.PackedCount == room.pieces.Length && board.Hint() == -1, "clear");
                Verify(Board.Restore(room, board.Save()).Clear, "restore cleared board");
                Verify(!Board.Restore(room, new[] { int.MaxValue }).CanUndo, "corrupt moves");
                while (board.CanUndo) board.Undo();
                Verify(board.PackedCount == 0 && board.State.Pocket == 0 && board.Remaining == room.All, "reversible");
                for (int trial = 0; trial < 500; trial++)
                {
                    board = new Board(room);
                    int length = random.Next(1, 60);
                    for (int i = 0; i < length && !board.Clear; i++)
                    {
                        if (random.Next(8) == 0) board.Undo();
                        else if (random.Next(4) == 0) board.Tap(board.Hint());
                        else board.Tap(random.Next(room.pieces.Length));
                        Verify((board.State.Pocket & board.State.packed) == 0, "no duplicated items");
                    }
                    var clone = Board.Restore(room, board.Save());
                    Verify(clone.State.Equals(board.State), "save and undo history round trip");
                    Solve(clone);
                }
                Debug.Log($"Checked {room.name} / {room.pieces.Length} items and 500 randomized games");
            }
            ForFirstRoom(island);
            Verify(all.Count == island.items.Length, "unused art: " + string.Join(", ", Enumerable.Range(0, island.items.Length).Except(all).Select(i => island.items[i])));
            for (int i = 0; i < island.rooms.Length; i++)
            {
                journal.current = i;
                journal.pages[i].found = true;
                journal.pages[i].entered = true;
                var roundTrip = Journal.Decode(island, JsonUtility.ToJson(journal));
                Verify(roundTrip.current == i && roundTrip.Stars == i + 1, "unlock progress");
            }
            foreach (var sheet in new[] { "shore", "gardenItems", "loftItems", "chartItems" })
            {
                var tex = Resources.Load<Texture2D>("Art/" + sheet);
                Verify(tex && tex.isReadable && tex.width == 1024 && tex.height == 1024, "readable atlas " + sheet);
            }
            Debug.Log($"TIDYWICK PASS / {checks} checks, {island.rooms.Length} rooms, {all.Count} unique items.");
        }

        static void ForFirstRoom(Island island)
        {
            var b = new Board(island.rooms[0]);
            foreach (int id in new[] { 6, 8, 11 }) Verify(b.Tap(id) == Move.Stashed, "stash");
            Verify(b.Tap(10) == Move.Full && b.State.Empty < 0, "full basket cannot lose");
            Verify(b.Tap(6) == Move.Returned && b.Tap(6) == Move.Stashed, "put back and re-stash");
            Verify(b.Tap(3) == Move.Packed && b.Tap(4) == Move.Packed, "pack into full basket");
            var before = b.State;
            Verify(b.Tap(5) == Move.Packed && b.IsPacked(6) && b.IsPacked(8), "automatic transfer");
            Verify(b.Undo() == 5 && before.Equals(b.State), "undo transfer");
            Solve(b);
        }

        static void Solve(Board board)
        {
            int limit = board.Room.pieces.Length * 4;
            while (!board.Clear && limit-- > 0)
            {
                int id = board.Hint();
                var move = board.Tap(id);
                Verify(move == Move.Packed || move == Move.Stashed || move == Move.Returned, "legal hint");
            }
            Verify(board.Clear && board.State.Pocket == 0, board.Room.name + " hint loop or deadlock");
        }
    }
}
