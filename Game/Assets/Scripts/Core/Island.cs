using System;
using System.Collections.Generic;

namespace Tidywick
{
    [Serializable]
    public sealed class Island
    {
        public const int ChapterSize = 6;
        public int version;
        public Chapter[] chapters;
        public Room[] rooms;

        public void Compile()
        {
            if (chapters == null || chapters.Length == 0 || rooms.Length != chapters.Length * ChapterSize)
                throw new FormatException("Each chapter needs six rooms.");
            var keys = new HashSet<string>();
            foreach (var chapter in chapters)
                if (chapter.items.Length != 64 || new HashSet<string>(chapter.items).Count != 64)
                    throw new FormatException("Expected an 8 x 8 sheet for " + chapter.name);
            for (int i = 0; i < rooms.Length; i++)
            {
                if (!keys.Add(rooms[i].key)) throw new FormatException("Repeated room " + rooms[i].key);
                rooms[i].Compile(chapters[i / ChapterSize]);
            }
        }
    }

    [Serializable]
    public sealed class Chapter
    {
        public string key, name, ending, caption;
        public string[] items;
    }

    [Serializable]
    public sealed class Request
    {
        public string name;
        public string[] items;
    }

    [Serializable]
    public sealed class Room
    {
        public string key, name, time, introduction, discovery, note;
        public int pitch, seed;
        public Request[] requests;
        // Rectangles of usable surfaces in 1000 by 1250 room space, in
        // groups of four numbers (left, top, width, height). Empty = floor.
        public int[] areas;
        [NonSerialized] public Chapter chapter;
        [NonSerialized] public int[] icons, quantities;

        public void Compile(Chapter owner)
        {
            chapter = owner;
            if (requests.Length < 12 || requests.Length > 16) Fail("Needs 12 to 16 packing lists.");
            if (areas.Length % 4 != 0) Fail("Check floor regions.");
            icons = new int[requests.Length * 3];
            quantities = new int[icons.Length];
            var used = new HashSet<int>();
            var rand = new Shuffle(seed);
            for (int q = 0; q < requests.Length; q++)
            {
                Request request = requests[q];
                if (request.items.Length != 3) Fail("Pack three kinds of objects per list.");
                int offset = rand.Pick(3), spread = rand.Pick(3);
                for (int i = 0; i < 3; i++)
                {
                    string item = request.items[i];
                    int icon = Array.IndexOf(owner.items, item);
                    if (icon < 0 || !used.Add(icon)) Fail("Unknown or repeated item " + item);
                    icons[q * 3 + i] = icon;
                    quantities[q * 3 + i] = 6 + (((i + offset) % 3) - 1) * spread;
                }
            }
        }

        public void Fail(string message) => throw new FormatException(name + " / " + message);
    }

    // Explicit sequence keeps a save made on a phone reproducible in every
    // editor and player. Never use UnityEngine.Random to place game pieces.
    public struct Shuffle
    {
        uint state;
        public Shuffle(int seed) { state = (uint)seed | 1; }
        public int Pick(int count)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (int)(state % (uint)count);
        }
    }
}
