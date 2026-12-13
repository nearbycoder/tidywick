using System;
using System.Collections.Generic;

namespace Tidywick
{
    public enum Move { Packed, Stashed, Returned, Covered, Full, Invalid }

    // The entire mutable puzzle fits in four integers. Empty slots use zero.
    // A snapshot also includes the effects of automatic transfers between sets.
    public struct Position
    {
        public int packed;
        int left, middle, right;

        public int Slot(int index) => (index == 0 ? left : index == 1 ? middle : right) - 1;
        public int Pocket => Bit(left) | Bit(middle) | Bit(right);
        public int Empty => left == 0 ? 0 : middle == 0 ? 1 : right == 0 ? 2 : -1;
        static int Bit(int slot) => slot == 0 ? 0 : 1 << (slot - 1);

        public int SlotOf(int id) => left == id + 1 ? 0 : middle == id + 1 ? 1 : right == id + 1 ? 2 : -1;
        public void Store(int index, int id)
        {
            if (index == 0) left = id + 1;
            else if (index == 1) middle = id + 1;
            else right = id + 1;
        }
    }

    public sealed class Board
    {
        public const int Capacity = 3;
        public readonly Room Room;
        public Position State { get; private set; }
        readonly List<int> actions = new List<int>();
        readonly Stack<Position> history = new Stack<Position>();

        public Board(Room room) { Room = room; }

        public bool Clear => State.packed == Room.All;
        public bool CanUndo => history.Count != 0;
        public int Remaining => Room.All & ~(State.packed | State.Pocket);
        public int PackedCount => Count(State.packed);
        public bool IsPacked(int id) => (State.packed & (1 << id)) != 0;
        public bool IsOpen(int id) => (OpenMask(State) & (1 << id)) != 0;
        public int Blockers(int id) => Room.pieces[id].above & Remaining;

        public static int Count(int mask)
        {
            int count = 0;
            while (mask != 0) { mask &= mask - 1; count++; }
            return count;
        }

        public static int SetMask(int q) => 7 << (3 * q);

        public int RequestAt(int index) => RequestAt(State, index);

        int RequestAt(Position position, int index)
        {
            for (int q = 0; q < Room.requests.Length; q++)
            {
                int mask = SetMask(q);
                if ((position.packed & mask) != mask && index-- == 0) return q;
            }
            return -1;
        }

        int OpenMask(Position position)
        {
            int a = RequestAt(position, 0), b = RequestAt(position, 1);
            return (a < 0 ? 0 : SetMask(a)) | (b < 0 ? 0 : SetMask(b));
        }

        // A tap on a basket item returns it to its exact place in the room.
        // Blocked taps and full-basket mistakes never enter the undo history.
        public Move Tap(int id)
        {
            if (id < 0 || id >= Room.pieces.Length || IsPacked(id)) return Move.Invalid;
            var next = State;
            int slot = next.SlotOf(id);
            Move result;
            if (slot >= 0)
            {
                next.Store(slot, -1);
                result = Move.Returned;
            }
            else if (Blockers(id) != 0) return Move.Covered;
            else if (IsOpen(id))
            {
                next.packed |= 1 << id;
                // Completing a request may open another that is already in
                // the basket. Repeat for that case as well.
                while (true)
                {
                    int transfer = OpenMask(next) & next.Pocket;
                    if (transfer == 0) break;
                    next.packed |= transfer;
                    for (int i = 0; i < Capacity; i++)
                    {
                        int item = next.Slot(i);
                        if (item >= 0 && (transfer & (1 << item)) != 0) next.Store(i, -1);
                    }
                }
                result = Move.Packed;
            }
            else
            {
                if (next.Empty < 0) return Move.Full;
                next.Store(next.Empty, id);
                result = Move.Stashed;
            }
            history.Push(State);
            actions.Add(id);
            State = next;
            return result;
        }

        public int Undo()
        {
            if (!CanUndo) return -1;
            int id = actions[actions.Count - 1];
            actions.RemoveAt(actions.Count - 1);
            State = history.Pop();
            return id;
        }

        // First claim a free match. If none remain, dedicate the basket
        // to the oldest open set. Only return items that cannot help it.
        public int Hint()
        {
            if (Clear) return -1;
            int targets = OpenMask(State) & Remaining;
            int needed = 0, oldest = SetMask(RequestAt(0));
            for (int i = 0; i < Room.pieces.Length; i++)
            {
                if ((targets & (1 << i)) == 0) continue;
                if (Blockers(i) == 0) return i;
                if ((oldest & (1 << i)) != 0) needed |= Room.pieces[i].above;
            }
            if (State.Empty < 0)
            {
                for (int s = Capacity - 1; s >= 0; s--)
                    if ((needed & (1 << State.Slot(s))) == 0) return State.Slot(s);
            }
            for (int i = 0; i < Room.pieces.Length; i++)
                if ((needed & Remaining & (1 << i)) != 0 && Blockers(i) == 0) return i;

            throw new InvalidOperationException("Check the blocker budget in " + Room.name);
        }

        public int[] Save() => actions.ToArray();

        public static Board Restore(Room room, int[] moves)
        {
            var board = new Board(room);
            if (moves == null || moves.Length > 32768) return board;
            foreach (int id in moves)
            {
                Move result = board.Tap(id);
                if (result == Move.Covered || result == Move.Full || result == Move.Invalid)
                    return new Board(room);
            }
            return board;
        }
    }
}
