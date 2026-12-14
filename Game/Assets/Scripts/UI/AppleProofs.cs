#if TIDYWICK_VERIFY_PLAYER && UNITY_IOS
using System.Collections;
using System.IO;
using UnityEngine;

namespace Tidywick
{
    // Simulator-only player, isolated from both the distributed app and its journal.
    // For displays no longer offered by Xcode the same canvas can draw directly
    // into a framebuffer sized to the requested viewport, without resampling.
    public sealed partial class TidywickGame
    {
        RenderTexture proofTexture;
        Rect proofSafe;
        string proofFolder;
        int frames;

        void ProofViewport(int w, int h, Rect insets)
        {
            var cam = Camera.main;
            if (proofTexture)
            {
                cam.targetTexture = null;
                proofTexture.Release();
                Destroy(proofTexture);
            }
            proofTexture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            proofTexture.Create();
            proofSafe = insets;
            cam.targetTexture = proofTexture;
            cam.cullingMask = ~0;
            cam.aspect = (float)w / h;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10;
            Layout();
            Canvas.ForceUpdateCanvases();
        }

        IEnumerator InspectApple()
        {
            Require(Application.identifier.EndsWith(".qa"), "QA bundle", 0);
            string root = Application.persistentDataPath;
            proofFolder = Path.Combine(root, "frames");
            Directory.CreateDirectory(proofFolder);
            string settings = Path.Combine(root, "viewport.txt");
            yield return new WaitForSecondsRealtime(.5f);
            if (File.Exists(settings))
            {
                var v = System.Array.ConvertAll(File.ReadAllText(settings).Trim().Split(' '), int.Parse);
                Require(v.Length == 6 && v[0] > 0 && v[1] > 0 && v[0] < 4096 && v[1] < 4096, "viewport", 0);
                ProofViewport(v[0], v[1], new Rect(v[2], v[3], v[0] - v[2] - v[4], v[1] - v[3] - v[5]));
            }
            yield return null;
            string geometry = $"{lastWidth}x{lastHeight} safe {safe} source " + (proofTexture ? "canvas" : "simulator");
            File.WriteAllText(Path.Combine(root, "geometry.txt"), geometry);
            yield return ScreenProof("cover");
            OpenLibrary();
            yield return ScreenProof("map");
            BrowseBook(1);
            yield return ScreenProof("book2");
            StartChapter(0);
            while (loading) yield return null;
            Require(!loadFailed && roomImage && sheet == Sheet.Intro, "lighthouse", 0);
            yield return ScreenProof("letter");
            BeginRoom();
            yield return ScreenProof("hall");
            int first = board.Hint();
            var point = ScreenItem(first).center;
            Press(point);
            pressStart -= 1;
            Drag(point);
            Require(inspecting && inspected >= 0, "item inspection", 0);
            yield return ScreenProof("inspect");
            Release(point);
            Require(!board.CanUndo && !inspecting, "inspection preserves pile", 0);
            Hint();
            yield return ScreenProof("hint");
            ClearMessage();
            for (int i = 0; i < 63; ++i) board.Tap(board.Hint());
            dirty = true;
            yield return ScreenProof("progress");
            ToggleZoom();
            yield return ScreenProof("zoom");
            ResetZoom();
            ClearMessage();
            int moves = board.Save().Length;
            FillSpareSlots();
            yield return ScreenProof("basket");
            OpenMenu();
            yield return ScreenProof("pause");
            OpenPrivacy();
            yield return ScreenProof("privacy");
            ClosePrivacy();
            OfferSpaces();
            Require(sheet == Sheet.Basket, "full basket offer", 0);
            yield return ScreenProof("offer");
            DismissBasket();
            ClearMessage();
            Require(board.Full && !board.Expanded, "free continuation", 0);
            // Exercise the largest tray without ever requesting an ad in this fixture.
            board.Expand();
            FillSpareSlots();
            yield return ScreenProof("seven");
            var state = board.State;
            int before = board.Save().Length;
            int w = lastWidth, h = lastHeight;
            Rect restore = safe;
            bool native = !proofTexture;
            if (w == 1398 && h == 2034)
            {
                ProofViewport(2007, 2853, new Rect(0, 102, 2007, 2505));
                yield return ScreenProof("unfold");
                ProofViewport(w, h, restore);
                yield return ScreenProof("fold");
            }
            ProofViewport(h, w, new Rect(0, 0, h, w));
            yield return ScreenProof("rotate");
            Require(state.Same(board.State) && before == board.Save().Length, "rotation preserves board", 0);
            for (int i = Board.MaxCapacity - 1; i >= 0; --i)
            {
                int spare = board.State.Slot(i);
                Require(board.Tap(spare) == Move.Returned && board.Undo() == spare && state.Same(board.State),
                    "return and undo pocket " + i, 0);
            }
            if (native)
            {
                Camera.main.targetTexture = null;
                Camera.main.ResetAspect();
                Camera.main.cullingMask = 0;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                proofTexture.Release();
                Destroy(proofTexture);
                proofTexture = null;
                Layout();
                yield return null;
            }
            else ProofViewport(w, h, restore);
            while (board.Save().Length > moves) board.Undo();
            board = Board.Restore(Room, board.Save());
            for (int i = 0; i < Island.ChapterSize; i++)
            {
                while (loading) yield return null;
                Require(!loadFailed && roomImage && save.current == i, "chapter room", i);
                BeginRoom();
                if (i == 2) yield return ScreenProof("room3");
                if (i == 4) yield return ScreenProof("room5");
                for (int j = 0; !board.Clear && j < board.Pieces.Length * 3; ++j) board.Tap(board.Hint());
                Require(board.Clear, "complete", i);
                dirty = true;
                if (i == 0) yield return ScreenProof("star");
                FindStar();
                if (i == 0) yield return ScreenProof("note");
                Advance();
            }
            while (loading) yield return null;
            Require(view == View.Finale && save.Stars == Island.ChapterSize, "first melody", 5);
            yield return ScreenProof("finale");
            OpenRooms();
            yield return ScreenProof("rooms");
            OpenSongs(0);
            yield return ScreenProof("song");
            PlayKey(3);
            yield return ScreenProof("music");
            foreach (int index in new[] { 3, 8, 12, 16, 19 })
            {
                StartChapter(index);
                while (loading) yield return null;
                Require(!loadFailed && roomImage && CurrentChapter == index, "chapter art", index);
                BeginRoom();
                yield return ScreenProof("chapter-" + (index + 1));
            }
            File.WriteAllText(Path.Combine(root, "done.txt"), geometry + " " + frames + " frames");
        }

        void FillSpareSlots()
        {
            for (int i = board.Pieces.Length - 1; i >= 0 && !board.Full; --i)
                if (!board.IsOpen(i) && board.Visible(i) && board.Cover(i) == -1) board.Tap(i);
            Require(board.Full, "fill tray", 0);
            dirty = true;
        }

        void AppleFrame(string key)
        {
            var previous = RenderTexture.active;
            if (proofTexture) RenderTexture.active = proofTexture;
            var shot = new Texture2D(lastWidth, lastHeight, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, lastWidth, lastHeight), 0, 0);
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(proofFolder, key + ".jpg"), shot.EncodeToJPG(95));
            Destroy(shot);
            frames++;
        }
    }
}
#endif
