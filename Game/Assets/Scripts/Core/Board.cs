using System;
using System.Collections.Generic;

namespace Tidywick
{
    public enum Move { Packed, Stashed, Returned, Covered, Full, Invalid }

    // Snapshots include automatic transfers and the quantity progress for
    // every card. The room geometry is immutable and shared by all snapshots.
    public sealed class Position
    {
        const byte Floor = 0, Packed = 1, Pocket = 2;
        readonly byte[] locations;
        readonly int[] slots, counts;
        public int PackedCount { get; private set; }
        public int Slot(int index) => slots[index];
        public int SlotOf(int id) => locations[id] - Pocket;
        public int Empty => Array.IndexOf(slots, -1);
        public bool HasItems => Array.Exists(slots, item => item >= 0);
        public bool IsPacked(int id) => locations[id] == Packed;
        public bool Visible(int id) => locations[id] == Floor;
        public int Count(int goal) => counts[goal];

        public Position(int items, int goals)
        {
            locations = new byte[items];
            counts = new int[goals];
            slots = new int[Board.Capacity];
            for (int i = 0; i < slots.Length; i++) slots[i] = -1;
        }

        public Position(Position previous)
        {
            locations = (byte[])previous.locations.Clone();
            counts = (int[])previous.counts.Clone();
            slots = (int[])previous.slots.Clone();
            PackedCount = previous.PackedCount;
        }

        public void Return(int id)
        {
            slots[SlotOf(id)] = -1;
            locations[id] = Floor;
        }

        public void Stash(int id)
        {
            int slot = Empty;
            locations[id] = (byte)(Pocket + slot);
            slots[slot] = id;
        }

        public void Pack(int id, int goal)
        {
            if (SlotOf(id) >= 0) Return(id);
            locations[id] = Packed;
            counts[goal]++;
            PackedCount++;
        }

        public bool Same(Position other)
        {
            if (other.PackedCount != PackedCount || other.locations.Length != locations.Length) return false;
            for (int i = 0; i < locations.Length; i++) if (other.locations[i] != locations[i]) return false;
            for (int i = 0; i < counts.Length; i++) if (other.counts[i] != counts[i]) return false;
            return true;
        }
    }

    public sealed class Board
    {
        public const int Capacity = 5;
        public readonly Room Room;
        public readonly Piece[] Pieces;
        public readonly int[] DrawOrder;
        public Position State { get; private set; }
        readonly List<int> actions = new List<int>();
        readonly Stack<Position> history = new Stack<Position>();

        public Board(Room room, Scatter layout = null)
        {
            Room = room;
            var map = layout ?? new Scatter(room);
            Pieces = map.pieces;
            DrawOrder = map.drawOrder;
            State = new Position(Pieces.Length, room.icons.Length);
        }

        public bool Clear => PackedCount == Pieces.Length;
        public bool CanUndo => history.Count != 0;
        public int PackedCount => State.PackedCount;
        public bool IsPacked(int id) => State.IsPacked(id);
        public bool Visible(int id) => State.Visible(id);
        public bool IsOpen(int id) => Pieces[id].Request == RequestAt(0) || Pieces[id].Request == RequestAt(1);
        public bool GoalDone(int goal) => State.Count(goal) == Room.quantities[goal];

        public int Cover(int id)
        {
            foreach (int other in Pieces[id].above) if (Visible(other)) return other;
            return -1;
        }

        public int RequestAt(int index)
        {
            for (int q = 0; q < Room.requests.Length; q++)
            {
                if (GoalDone(q * 3) && GoalDone(q * 3 + 1) && GoalDone(q * 3 + 2)) continue;
                if (index-- == 0) return q;
            }
            return -1;
        }

        public Move Tap(int id)
        {
            if (id < 0 || id >= Pieces.Length || IsPacked(id)) return Move.Invalid;
            bool returning = State.SlotOf(id) >= 0;
            if (!returning && Cover(id) != -1) return Move.Covered;
            bool open = IsOpen(id);
            if (!returning && !open && State.Empty < 0) return Move.Full;
            history.Push(State);
            actions.Add(id);
            State = new Position(State);
            if (returning) { State.Return(id); return Move.Returned; }
            if (!open) { State.Stash(id); return Move.Stashed; }

            State.Pack(id, Pieces[id].goal);
            // A transfer can itself reveal another order.
            bool again;
            do
            {
                again = false;
                for (int i = 0; i < Capacity; i++)
                {
                    int stored = State.Slot(i);
                    if (stored < 0 || !IsOpen(stored)) continue;
                    State.Pack(stored, Pieces[stored].goal);
                    again = true;
                }
            } while (again);
            return Move.Packed;
        }

        public int Undo()
        {
            if (!CanUndo) return -1;
            int id = actions[actions.Count - 1];
            actions.RemoveAt(actions.Count - 1);
            State = history.Pop();
            return id;
        }

        public int Locate(int goal)
        {
            int candidate = -1;
            for (int i = DrawOrder.Length - 1; i >= 0; i--)
            {
                int id = DrawOrder[i];
                if (!Visible(id) || Pieces[id].goal != goal) continue;
                if (Cover(id) < 0) return id;
                if (candidate < 0) candidate = id;
            }
            return candidate;
        }

        // Every blocker of an object in depth band q is in band q or
        // earlier. At most four objects from future lists can cross this
        // boundary, so returning unrelated items always frees enough space.
        public int Hint()
        {
            if (Clear) return -1;
            int first = RequestAt(0), second = RequestAt(1), next = -1, other = -1;
            for (int i = DrawOrder.Length - 1; i >= 0; i--)
            {
                int id = DrawOrder[i];
                if (!Visible(id)) continue;
                int q = Pieces[id].Request;
                if (q == first)
                {
                    if (Cover(id) < 0) return id;
                    if (next < 0) next = id;
                }
                else if (q == second && other < 0 && Cover(id) < 0) other = id;
            }
            if (other >= 0) return other;
            if (State.Empty < 0)
                for (int s = Capacity - 1; s >= 0; s--)
                    if (Pieces[State.Slot(s)].band > first) return State.Slot(s);
            while (Cover(next) >= 0) next = Cover(next);
            return next;
        }

        public int[] Save() => actions.ToArray();

        public static Board Completed(Room room)
        {
            var board = new Board(room);
            for (int id = 0; id < board.Pieces.Length; id++) board.State.Pack(id, board.Pieces[id].goal);
            return board;
        }

        public static Board Restore(Room room, int[] moves, Scatter layout = null)
        {
            var board = new Board(room, layout);
            if (moves == null || moves.Length > 8192) return board;
            foreach (int id in moves)
            {
                Move result = board.Tap(id);
                if (result == Move.Covered || result == Move.Full || result == Move.Invalid)
                    return new Board(room, layout);
            }
            return board;
        }
    }
}
