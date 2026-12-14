using System;
using UnityEngine;

namespace Tidywick
{
    [Serializable]
    public sealed class Page
    {
        public string key;
        public bool found;
        public bool entered, replaying, extraSpaces;
        public bool Solved => found && !replaying;
        public int[] moves;
    }

    // Keep separate histories for each room so revisiting a favorite never
    // discards the player's current puzzle or removes an earned star.
    [Serializable]
    public sealed class Journal
    {
        const string SaveKey = "tidywick.journal.v1";
        public int version;
        public int current;
        public bool quiet, silent, still, atEnding, hideOffers;
        public Page[] pages;

        public int Stars
        {
            get
            {
                int count = 0;
                foreach (Page page in pages) if (page.found) count++;
                return count;
            }
        }

        public int ChapterStars(int chapter)
        {
            int count = 0;
            int start = chapter * Island.ChapterSize;
            for (int i = start; i < start + Island.ChapterSize; ++i)
                if (pages[i].found) count++;
            return count;
        }

        // Chapters are independent. Within a chapter, lead the player to
        // unfinished work, including a replay started on a previous visit.
        public int ResumeIndex(int chapter)
        {
            int start = chapter * Island.ChapterSize;
            int last = start + Island.ChapterSize - 1;
            if (current >= start && current <= last && !pages[current].Solved) return current;
            for (int i = start; i < last; ++i) if (!pages[i].Solved) return i;
            return last;
        }

        public int NextChapter(int after)
        {
            int count = pages.Length / Island.ChapterSize;
            for (int i = 1; i <= count; i++)
            {
                int chapter = (after + i) % count;
                if (ChapterStars(chapter) < Island.ChapterSize) return chapter;
            }
            return -1;
        }

        public bool CanVisit(int index) =>
            index >= 0 && index < pages.Length && (index % Island.ChapterSize == 0 || pages[index - 1].found);

        public static Journal Read(Island island)
        {
            try { return Decode(island, PlayerPrefs.GetString(SaveKey, "")); }
            catch (Exception e)
            {
                Debug.LogWarning("Could not open local progress. " + e.Message);
                return Decode(island, "");
            }
        }

        public static Journal Decode(Island island, string json)
        {
            Journal saved = null;
            if (!string.IsNullOrEmpty(json))
            {
                try { saved = JsonUtility.FromJson<Journal>(json); }
                catch (ArgumentException) { /* Discard incomplete local data. */ }
            }
            var journal = new Journal
            {
                version = island.version,
                pages = new Page[island.rooms.Length],
                quiet = saved?.quiet ?? false,
                silent = saved?.silent ?? false,
                still = saved?.still ?? false,
                hideOffers = saved?.hideOffers ?? false
            };
            for (int i = 0; i < journal.pages.Length; i++)
            {
                var room = island.rooms[i];
                var previous = saved?.pages == null ? null : Array.Find(saved.pages, page => page?.key == room.key);
                journal.pages[i] = new Page
                {
                    key = room.key,
                    found = previous?.found == true && journal.CanVisit(i),
                    entered = previous?.entered == true || previous?.found == true,
                    replaying = previous?.replaying == true && saved.version == island.version,
                    extraSpaces = previous?.extraSpaces == true && !previous.Solved && saved.version == island.version,
                    moves = saved?.version == island.version && previous?.moves != null ? previous.moves : Array.Empty<int>()
                };
            }
            journal.current = journal.CanVisit(saved?.current ?? 0) ? saved?.current ?? 0 : 0;
            journal.atEnding = saved?.atEnding == true &&
                journal.ChapterStars(journal.current / Island.ChapterSize) == Island.ChapterSize;
            return journal;
        }

        public bool Write()
        {
            try
            {
                PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Local save unavailable. " + e.Message);
                return false;
            }
        }
    }
}
