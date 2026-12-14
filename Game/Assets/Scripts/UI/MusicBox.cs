using UnityEngine;

namespace Tidywick
{
    public sealed partial class TidywickGame
    {
        readonly Rect[] noteSpots = new Rect[Island.ChapterSize];
        int notesFirst = -1, chime = -1, songChapter, tuneKey = -1;
        float chimeTime;
        Sheet beforeSongs;
        bool lockedKey;

        void NotePlayed(int index)
        {
            chime = index;
            chimeTime = Time.unscaledTime;
        }

        void ShowChime(float time)
        {
            if (notesFirst < 0 || loading || loadFailed || chime < notesFirst ||
                chime >= notesFirst + Island.ChapterSize || !save.pages[chime].found) return;
            float u = (time - chimeTime) / .41f;
            if (u < 0 || u >= 1) return;
            Rect r = noteSpots[chime - notesFirst];
            float lift = save.still ? 0 : Mathf.Sin(u * Mathf.PI);
            var star = Shift(Pad(r, 9 * lift), 0, -18 * lift);
            effects.Shape(Pad(star, 5), C(0xFFCC43, (1 - u) * .58f), 100);
            effects.Picture("star", star, angle: lift * 13);
            if (save.still) return;
            effects.Badge(Pin.Music, Box(star.xMax - 6, star.y - u * 71, 53), 9, C(0xFFFFFF, 1 - u));
        }

        void OpenSongs(int chapter)
        {
            beforeSongs = sheet;
            songChapter = chapter;
            BrowseSongs(0);
        }

        void BrowseSongs(int step)
        {
            score.StopSong();
            songChapter = (songChapter + step + island.chapters.Length) % island.chapters.Length;
            lockedKey = false;
            tuneKey = chime = -1;
            Show(Sheet.Songs);
        }

        void CloseSongs()
        {
            if (beforeSongs == Sheet.Chapters) book = songChapter / ChaptersPerBook;
            Show(beforeSongs);
        }

        void SongRooms()
        {
            browseChapter = songChapter;
            book = browseChapter / ChaptersPerBook;
            Browse(0);
        }

        void PlayKey(int index)
        {
            score.StopSong();
            tuneKey = index;
            lockedKey = !save.pages[index].found;
            if (lockedKey) chime = -1;
            else score.Arrive(index);
            dirty = true;
        }

        void PlayTune()
        {
            if (score.IsRinging) score.StopSong();
            else if (save.silent)
            {
                save.silent = false;
                Persist();
            }
            else
            {
                lockedKey = false;
                tuneKey = -1;
                score.Song(songChapter * Island.ChapterSize, save.ChapterStars(songChapter));
            }
            dirty = true;
        }

        void DrawSongs()
        {
            int first = songChapter * Island.ChapterSize;
            int count = save.ChapterStars(songChapter);
            var chapter = island.chapters[songChapter];
            Rect bookCover = wide ? SheetRect(1470, 1050) : SheetRect(946, 1515);
            Binding(modal, bookCover);
            CloseAt(bookCover, CloseSongs);
            Raised(modal, "Music box", At(bookCover, 83, 48, bookCover.width - 512, 91), 58, Cream,
                Night, Face.Title, TextAnchor.MiddleLeft);
            modal.Picture("star", At(bookCover, bookCover.width - 383, 50, 87, 87), angle: -10);
            modal.Label($"{save.Stars} / {island.rooms.Length}", At(bookCover, bookCover.width - 279, 57, 180, 70),
                38, Brass, Face.Bold, TextAnchor.MiddleLeft);

            Rect instrument, page;
            if (wide)
            {
                instrument = At(bookCover, 88, 229, 601, 514);
                page = At(bookCover, 727, 174, 680, 798);
            }
            else
            {
                instrument = At(bookCover, 122, 142, 703, 459);
                page = At(bookCover, 58, 706, 845, 739);
            }
            float boxWidth = Mathf.Min(instrument.width, instrument.height * 1.39f);
            float boxHeight = boxWidth / 1.49f;
            Rect box = At(instrument, (instrument.width - boxWidth) / 2,
                instrument.height - boxHeight - 53, boxWidth, boxHeight);
            modal.Picture("music-box", box);
            modal.Label(chapter.ending, At(box, box.width * .09f, box.height * .749f,
                box.width * .72f, box.height * .148f), 35, Brass, Face.Title);
            Rect keys = At(instrument, 0, instrument.height - 91, instrument.width, instrument.width / 4.43f);
            DrawKeyboard(keys, first);
            if (wide)
            {
                modal.Label("Play the keys with 1–6", At(instrument, 0, instrument.height + 66, instrument.width, 62),
                    33, Brass, Face.Bold);
            }
            PaperPage(modal, page, 1.04f);
            Pasted(modal, At(page, page.width * .5f - 98, -14, 196, 44), 2, -4);
            PageTurn(Box(page.x + 92, page.y + 125, 99), false, () => BrowseSongs(-1));
            PageTurn(Box(page.xMax - 92, page.y + 125, 99), true, () => BrowseSongs(1));
            modal.Label($"CHAPTER {songChapter + 1}", Across(page, 59, 51, 128), 31, Teal, Face.Bold);
            modal.Label(chapter.name, Across(page, 109, 86, 149), 52, Ink, Face.Title);
            modal.Label($"{count} of 6 notes found", Across(page, 199, 48, 83), 33, Toast, Face.Bold);
            Divide(modal, Across(page, 264, 2, 88), C(0xDAB57A));
            bool story = tuneKey >= first && tuneKey < first + 6 && !lockedKey;
            string clue = lockedKey ? "A missing note" : count == 0 ? "A song in six rooms" : chapter.ending;
            string explanation = lockedKey || count == 0 ?
                $"Tidy {island.rooms[lockedKey ? tuneKey : first].name} and collect its star to add this note." :
                "Tap a star to play its note and read what Fig found in that room.";
            modal.Label(story ? island.rooms[tuneKey].note : clue, Across(page, 282, 73, 63), 43, Ink, Face.Title);
            modal.Label(story ? island.rooms[tuneKey].discovery : explanation,
                Across(page, 354, page.height - 567, 66), 35, Ink, Face.Body, TextAnchor.MiddleCenter, true);
            var buttons = Across(page, page.height - 174, 111, 55);
            float split = buttons.width * .541f;
            string play = count == 0 ? "Play notes" : score.IsRinging ? "Stop" : save.silent ? "Enable sound" : count < 6 ? "Play notes" : "Play song";
            Button(modal, At(buttons, 0, 0, split - 9, 111), play, PlayTune,
                count == 0 ? Enamel.Ivory : Enamel.Teal, Pin.Music, 36, count == 0);
            Button(modal, At(buttons, split + 8, 0, buttons.width - split - 8, 111),
                "Rooms", SongRooms, Enamel.Orange, Pin.Map, 38);
        }

        void DrawKeyboard(Rect keys, int first)
        {
            modal.Picture("music-keys", keys);
            notesFirst = first;
            float step = keys.width * .908f / Island.ChapterSize;
            for (int i = 0; i < Island.ChapterSize; ++i)
            {
                int index = first + i;
                bool found = save.pages[index].found;
                float cx = keys.center.x + step * (i - 2.5f);
                var key = Box(cx, keys.center.y - 4, step * .92f);
                noteSpots[i] = key;
                if (found) modal.Picture("star", key, angle: 4);
                else modal.Badge(Pin.Lock, Inside(key, key.width * .60f), tint: C(0x927754, .60f));
                Register(new Rect(cx - step / 2, keys.y, step, keys.height), () => PlayKey(index),
                    found ? "Play " + island.rooms[index].note : "Find the note in " + island.rooms[index].name);
            }
        }
    }
}
