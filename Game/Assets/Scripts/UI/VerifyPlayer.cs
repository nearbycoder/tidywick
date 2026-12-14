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
#if UNITY_IOS
            yield return InspectApple();
#else
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tidyScreens") >= 0)
            {
                yield return InspectScreens();
                Debug.Log("TIDYWICK SCREENS PASS");
                Application.Quit(0);
                yield break;
            }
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
#endif
        }

        IEnumerator InspectScreens()
        {
            yield return Proof("cover");
            OpenMenu();
            yield return ScreenProof("settings");
            Show(Sheet.None);
            OpenLibrary();
            yield return ScreenProof("atlas");
            OpenSongs(0);
            yield return ScreenProof("locked-tune");
            PlayKey(4);
            Require(lockedKey && !score.IsRinging, "locked note", save.current);
            CloseSongs();
            Require(sheet == Sheet.Chapters, "return to map", save.current);
            BrowseBook(1);
            yield return ScreenProof("books");
            browseChapter = island.chapters.Length - 1;
            Browse(0);
            yield return ScreenProof("chapters");
            StartChapter(0);
            while (loading) yield return null;
            yield return ScreenProof("intro");
            BeginRoom();
            yield return ScreenProof("game");
            int item = board.Hint();
            var point = ScreenItem(item).center;
            Press(point);
            pressStart -= 1;
            Drag(point);
            Require(inspecting && inspected >= 0, "loupe", save.current);
            yield return ScreenProof("inspect");
            Release(point);
            Require(!board.CanUndo && !inspecting, "inspection leaves the room intact", save.current);
            ChoosePiece(Vector2.right);
            Require(selected >= 0 && targets[selected].item >= 0, "arrow navigation", save.current);
            MoveFocus(1);
            Require(selected >= 0 && targets[selected].item < 0, "tab out of pile", save.current);
            CancelGesture();
            Hint();
            yield return ScreenProof("clue");
            ClearMessage();
            OpenMenu();
            yield return ScreenProof("menu");
            Help();
            yield return ScreenProof("guide");
            Show(Sheet.Restart);
            yield return ScreenProof("restart");
            Show(Sheet.None);
            for (int i = 0; i < 47; ++i) board.Tap(board.Hint());
            ClearMessage();
            yield return ScreenProof("progress");
            ToggleZoom();
            yield return ScreenProof("zoom");
            ResetZoom();
            OpenRooms();
            yield return ScreenProof("saved");
            Show(Sheet.None);
            loadFailed = true;
            dirty = true;
            yield return ScreenProof("error");
            loadFailed = false;
            for (int i = 0; i < Island.ChapterSize; ++i)
            {
                while (loading) yield return null;
                BeginRoom();
                while (!board.Clear) board.Tap(board.Hint());
                dirty = true;
                if (i == 0) yield return ScreenProof("clear");
                FindStar();
                if (i == 0) yield return ScreenProof("found");
                if (i == 5) yield return ScreenProof("complete");
                Advance();
            }
            while (loading) yield return null;
            yield return ScreenProof("finale");
            OpenRooms();
            yield return ScreenProof("finished");
            OpenSongs(0);
            yield return ScreenProof("music");
            PlayKey(3);
            yield return ScreenProof("music-key");
            Require(chime == 3 && !lockedKey, "play a note", save.current);
            BrowseSongs(1);
            SongRooms();
            Require(sheet == Sheet.Rooms && browseChapter == 1, "rooms from music box", save.current);
            Browse(-1);
            memory = 3;
            Show(Sheet.Memory);
            yield return ScreenProof("memory");
            StartChapter(19);
            while (loading) yield return null;
            yield return ScreenProof("letter");
            BeginRoom();
            yield return ScreenProof("last");
        }

        IEnumerator ScreenProof(string key)
        {
            yield return null;
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (target.item >= 0) continue;
                string context = key + " / " + target.description;
                Require(!string.IsNullOrEmpty(target.description), "unlabeled control on " + context, save.current);
                Require(new Rect(0, 0, width, height).Contains(target.rect.center),
                    "unreachable control on " + context, save.current);
                Require(TargetAt(target.rect.center) == i, "overlap on " + context, save.current);
            }
            yield return Proof(key);
        }

        static void Require(bool condition, string test, int i)
        {
            if (!condition) throw new System.InvalidOperationException($"{test} in room {i + 1} failed");
        }

        static void AbortOnError(string message, string trace, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
#if UNITY_IOS
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "fail.txt"), message + "\n" + trace);
#else
            Application.Quit(1);
#endif
        }

        IEnumerator Proof(string name, bool roomOnly = false)
        {
            yield return new WaitForEndOfFrame();
#if UNITY_IOS
            AppleFrame(name);
#else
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
#endif
        }
    }
}
#endif
