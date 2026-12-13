using System;
using System.Collections.Generic;

namespace Tidywick
{
    // Only these serializable fields are authored. Compile resolves names once and
    // checks that a room can always be cleared with the available basket space.
    [Serializable]
    public sealed class Island
    {
        public int version;
        public string[] items;
        public Room[] rooms;

        public void Compile()
        {
            if (items == null || items.Length != 64 || new HashSet<string>(items).Count != items.Length)
                throw new FormatException("Expected four unique 4 x 4 item sheets.");
            if (rooms == null || rooms.Length == 0 || rooms.Length > 30)
                throw new FormatException("Invalid room count.");
            var keys = new HashSet<string>();
            foreach (Room room in rooms)
            {
                if (!keys.Add(room.key)) throw new FormatException("Duplicate room " + room.key);
                room.Compile(items);
            }
        }
    }

    [Serializable]
    public sealed class Request
    {
        public string name;
        public string[] items;
    }

    [Serializable]
    public sealed class Pile
    {
        public int x, y, dx, dy, size;
        public string[] stack; // bottom to top
    }

    public readonly struct Piece
    {
        public readonly int icon, above, pile, layer, x, y, size, tilt;

        public Piece(int icon, int above, int pile, int layer, Pile layout)
        {
            this.icon = icon;
            this.above = above;
            this.pile = pile;
            this.layer = layer;
            x = layout.x + layer * layout.dx;
            y = layout.y + layer * layout.dy;
            size = layout.size;
            tilt = ((icon * 13 + pile * 7 + layer * 11) % 29) - 14;
        }
    }

    [Serializable]
    public sealed class Room
    {
        public string key, name, time, introduction, discovery, note;
        public int pitch;
        public Request[] requests;
        public Pile[] piles;
        [NonSerialized] public Piece[] pieces;
        [NonSerialized] public int[] drawOrder;

        public int All => (1 << pieces.Length) - 1;

        public void Compile(string[] icons)
        {
            if (requests.Length < 2 || requests.Length > 10) Fail("Needs 2 to 10 requests.");
            var ids = new Dictionary<string, int>();
            foreach (Request request in requests)
            {
                if (request.items.Length != 3) Fail("Pack exactly three items per request.");
                foreach (string item in request.items)
                {
                    if (ids.ContainsKey(item) || Array.IndexOf(icons, item) < 0) Fail("Unknown or repeated item " + item);
                    ids.Add(item, ids.Count);
                }
            }

            pieces = new Piece[ids.Count];
            drawOrder = new int[ids.Count];
            int placed = 0, cursor = 0;
            for (int p = 0; p < piles.Length; p++)
            {
                var layout = piles[p];
                int above = 0;
                if (layout.stack.Length == 0) Fail("Empty pile.");
                for (int i = layout.stack.Length - 1; i >= 0; i--)
                {
                    string item = layout.stack[i];
                    if (!ids.TryGetValue(item, out int id) || (placed & (1 << id)) != 0) Fail("Check placement of " + item);
                    var piece = new Piece(Array.IndexOf(icons, item), above, p, i, layout);
                    if (piece.x < piece.size / 2 || piece.x > 1000 - piece.size / 2 ||
                        piece.y < piece.size / 2 || piece.y > 1250 - piece.size / 2) Fail("Outside the room: " + item);
                    pieces[id] = piece;
                    drawOrder[cursor + i] = id;
                    above |= 1 << id;
                    placed |= 1 << id;
                }
                cursor += layout.stack.Length;
            }
            if (placed != All) Fail("Not every item has a place.");

            // A request can have at most three distinct later blockers. This
            // gives even a player who filled the basket a route forward by
            // putting back unrelated finds and freeing the earliest request.
            for (int q = 0; q < requests.Length; q++)
            {
                int later = 0;
                for (int i = q * 3; i < q * 3 + 3; i++) later |= pieces[i].above;
                later &= ~((1 << ((q + 1) * 3)) - 1);
                if (Board.Count(later) > Board.Capacity) Fail("Too many blockers above " + requests[q].name);
            }
        }

        void Fail(string message) => throw new FormatException(name + " / " + message);
    }
}
