using System;
using System.Collections.Generic;

namespace Tidywick
{
    public sealed class Piece
    {
        public int icon, goal, band, x, y, size, tilt, depth;
        public int[] above;
        public int Request => goal / 3;
    }

    // A field of scattered, overlapping things. Geometry determines which
    // pieces cover others. Each object has its own identity and hit shape.
    public sealed class Scatter
    {
        public const int PerRequest = 18;
        public readonly Piece[] pieces;
        public readonly int[] drawOrder;
        readonly int[] areas;
        int areaTotal;
        Shuffle random;

        public Scatter(Room room)
        {
            random = new Shuffle(room.seed ^ 0x2671394);
            pieces = new Piece[room.requests.Length * PerRequest];
            drawOrder = new int[pieces.Length];
            areas = room.areas.Length == 0 ? new[] { 81, 401, 839, 764 } : room.areas;
            for (int i = 0; i < areas.Length; i += 4)
            {
                if (areas[i + 2] <= 0 || areas[i + 3] <= 0) room.Fail("Invalid surface.");
                areaTotal += areas[i + 2] * areas[i + 3];
            }

            int id = 0;
            for (int goal = 0; goal < room.icons.Length; goal++)
            {
                int request = goal / 3;
                int count = room.quantities[goal];
                for (int copy = 0; copy < count; copy++, id++)
                {
                    // One copy of each kind has slipped forward by two or
                    // three lists. Put it across an earlier item. The player
                    // has to make room in the basket even on a perfect run.
                    int leap = copy == 0 && request >= 2 ? (goal % 3 == 2 && request >= 3 ? 3 : 2) : 0;
                    int band = request - leap;
                    var p = new Piece
                    {
                        icon = room.icons[goal], goal = goal, band = band,
                        depth = band * 1024 + (leap == 0 ? 130 + random.Pick(890) : random.Pick(128)),
                        tilt = random.Pick(67) - 33,
                        size = Size(room.icons[goal], room.requests.Length)
                    };
                    if (random.Pick(9) == 0) p.tilt += random.Pick(2) == 1 ? 43 : -43;
                    pieces[id] = p;
                    drawOrder[id] = id;
                    if (leap > 0)
                    {
                        var target = pieces[band * PerRequest + 2 + (goal % 3) * 5 + random.Pick(3)];
                        p.x = target.x + (random.Pick(2) == 1 ? 1 : -1) * (19 + random.Pick(16));
                        p.y = target.y + 14 + random.Pick(17);
                    }
                    else Place(id, p);
                    int guard = p.size / 2 + 5;
                    p.x = Math.Max(guard, Math.Min(1000 - guard, p.x));
                    p.y = Math.Max(guard + 90, Math.Min(1250 - guard, p.y));
                    if (p.y < 198 && p.x > 809) p.x = 805;
                }
            }
            // Depth ties must also have a deterministic order.
            Array.Sort(drawOrder, (a, b) =>
            {
                int order = pieces[b].depth.CompareTo(pieces[a].depth);
                return order != 0 ? order : b.CompareTo(a);
            });
            var covers = new List<int>(20);
            for (int i = 0; i < drawOrder.Length; i++)
            {
                Piece p = pieces[drawOrder[i]];
                covers.Clear();
                for (int j = drawOrder.Length - 1; j > i; j--)
                {
                    Piece top = pieces[drawOrder[j]];
                    int dx = top.x - p.x, dy = top.y - p.y;
                    int reach = (p.size * 22 + top.size * 30) / 100;
                    if (dx * dx + dy * dy < reach * reach) covers.Add(drawOrder[j]);
                }
                p.above = covers.ToArray();
            }
            for (int q = 0; q < room.requests.Length; q++)
            {
                int spares = 0;
                foreach (var p in pieces)
                    if (p.band <= q && p.Request > q + 1) ++spares;
                if (spares > Board.Capacity) room.Fail("Basket too small for list " + q);
            }
        }

        int Size(int icon, int count)
        {
            // Varied footprints help distinguish the heap from a tile grid.
            int size = 109 + random.Pick(31) - (count - 12) * 3;
            switch (icon)
            {
                case 5: case 7: case 12: case 18: case 21: case 28: return size * 78 / 100;
                case 1: case 3: case 4: case 15: case 30: return size * 113 / 100;
                default: return size;
            }
        }

        void Place(int id, Piece p)
        {
            int best = -1;
            for (int attempt = 0; attempt < 9; attempt++)
            {
                int roll = random.Pick(areaTotal), a = 0;
                for (; a < areas.Length - 4; a += 4)
                {
                    int weight = areas[a + 2] * areas[a + 3];
                    if (roll < weight) break;
                    roll -= weight;
                }
                int x = areas[a] + random.Pick(areas[a + 2]);
                int y = areas[a + 1] + random.Pick(areas[a + 3]);
                int min = int.MaxValue;
                for (int j = 0; j < id; j++)
                {
                    var other = pieces[j];
                    int dx = other.x - x, dy = other.y - y;
                    int d = dx * dx + dy * dy;
                    if (p.icon == other.icon) d /= 6;
                    min = Math.Min(min, d);
                }
                if (min > best) { best = min; p.x = x; p.y = y; }
                if (min >= 45 * 45) break;
            }
        }
    }
}
