#if TIDYWICK_VERIFY_PLAYER
using System.Collections;
using System.IO;
using UnityEngine;

namespace Tidywick
{
    // Only compiled into the player under .work. Exercise the native
    // resource loader, actual canvas and chapter transitions in one run.
    public sealed partial class TidywickGame
    {
        IEnumerator Start()
        {
            Application.logMessageReceived += AbortOnError;
            yield return null;
            OpenRooms();
            OpenChapters();
            yield return null;
            BrowseBook(1);
            yield return null;
            yield return Proof("books");
            StartChapter(0);
            int taps = 0;
            for (int i = 0; i < island.rooms.Length; i++)
            {
                while (loading) yield return null;
                Require(!loadFailed && roomImage && sheetKey == island.rooms[i].chapter.key, "art", i);
                Require(save.current == i && sheet == Sheet.Intro, "visit", i);
                BeginRoom();
                yield return null;
                if (i % Island.ChapterSize == 0) yield return Proof(Room.key);
                // Export the playable pile for the website comparison. Hide
                // only the HUD so the zoom button stays out of the picture.
                panel.root.gameObject.SetActive(false);
                yield return Proof("pile-" + Room.key, true);
                panel.root.gameObject.SetActive(true);
                Hint();
                int first = board.Hint();
                Activate(TargetAt(ScreenItem(first).center));
                Require(board.CanUndo, "pick", i);
                Undo();
                Require(!board.CanUndo, "undo", i);
                for (int step = 0; !board.Clear && step < board.Pieces.Length * 3; step++)
                {
                    board.Tap(board.Hint());
                    taps++;
                }
                Require(board.Clear, "clear", i);
                dirty = true;
                yield return null;
                FindStar();
                Require(Current.Solved && save.Stars == i + 1, "star", i);
                yield return null;
                Advance();
                if ((i + 1) % Island.ChapterSize != 0) continue;
                while (loading) yield return null;
                Require(view == View.Finale && (CurrentChapter == 0 || endingImage), "ending", i);
                yield return null;
                yield return Proof("ending-" + island.chapters[CurrentChapter].key);
                PlayNextChapter();
            }
            Require(sheet == Sheet.Chapters, "return to journal", save.current);
            Debug.Log($"TIDYWICK PLAYER PASS / {save.Stars} rooms, {taps} moves.");
            Application.Quit(0);
        }

        static void Require(bool condition, string test, int i)
        {
            if (!condition) throw new System.InvalidOperationException($"{test} in room {i + 1} failed");
        }

        static void AbortOnError(string message, string trace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) Application.Quit(1);
        }

        IEnumerator Proof(string name, bool roomOnly = false)
        {
            yield return new WaitForEndOfFrame();
            Rect area = new Rect(0, 0, Screen.width, Screen.height);
            if (roomOnly)
            {
                float s = canvas.scaleFactor;
                area = new Rect(Mathf.Round(safe.xMin + roomRect.x * s), Mathf.Round(safe.yMax - roomRect.yMax * s),
                    Mathf.Round(roomRect.width * s), Mathf.Round(roomRect.height * s));
            }
            var screen = new Texture2D((int)area.width, (int)area.height, TextureFormat.RGB24, false);
            screen.ReadPixels(area, 0, 0);
            string output = Path.Combine(Application.temporaryCachePath, "TidywickQA");
            Directory.CreateDirectory(output);
            File.WriteAllBytes(Path.Combine(output, name + ".png"), screen.EncodeToPNG());
            if (name == "books") Debug.Log("TIDYWICK FRAMES / " + output);
            Destroy(screen);
        }
    }
}
#endif
