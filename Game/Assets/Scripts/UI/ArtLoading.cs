using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Tidywick
{
    public sealed partial class TidywickGame
    {
        bool loading, loadFailed;
        Texture2D roomImage, endingImage;
        int endingChapter = -1;
        int pendingRoom;
        bool pendingReplay, pendingEnding;
        string sheetKey;

        void Prepare(int index, bool replay)
        {
            if (loading) return;
            pendingRoom = index;
            pendingEnding = false;
            pendingReplay = replay;
            StartCoroutine(LoadRoom());
        }

        IEnumerator LoadEnding(int chapter)
        {
            int last = (chapter + 1) * Island.ChapterSize - 1;
            if (chapter != 0 && (endingChapter != chapter || !endingImage))
            {
                pendingRoom = last;
                pendingEnding = true;
                loadFailed = false;
                loading = true;
                dirty = true;
                Texture2D painting = null;
                yield return Fetch("endings/" + island.chapters[chapter].key + ".jpg", false, t => painting = t);
                if (!painting)
                {
                    loading = false;
                    loadFailed = true;
                    dirty = true;
                    yield break;
                }
                if (endingImage) Destroy(endingImage);
                endingImage = painting;
                endingChapter = chapter;
                loading = false;
            }
            save.current = last;
            save.atEnding = true;
            StartView(View.Finale);
            score.Song(ChapterStart, Island.ChapterSize);
            Persist();
        }

        IEnumerator LoadRoom()
        {
            var room = island.rooms[pendingRoom];
            loading = true;
            loadFailed = false;
            dirty = true;
            bool switchSheet = sheetKey != room.chapter.key;
            Texture2D artwork = null, sheetTexture = null;
            yield return Fetch("rooms/" + room.key + ".jpg", false, t => artwork = t);
            if (artwork && switchSheet)
                yield return Fetch("sheets/" + room.chapter.key + ".png", true, t => sheetTexture = t);
            loading = false;
            if (!artwork || (switchSheet && !sheetTexture))
            {
                if (artwork) Destroy(artwork);
                loadFailed = true;
                dirty = true;
                yield break;
            }
            // Swap both resources together. A failed network request must
            // leave the old puzzle and its matching art intact.
            if (roomImage) Destroy(roomImage);
            roomImage = artwork;
            if (switchSheet)
            {
                CanvasKit.UseSheet(sheetTexture);
                sheetKey = room.chapter.key;
            }
            Enter(pendingRoom, pendingReplay);
        }

        static IEnumerator Fetch(string relative, bool keepPixels, System.Action<Texture2D> complete)
        {
            string path = Application.streamingAssetsPath + "/" + relative;
            byte[] bytes;
            if (path.Contains("://"))
            {
                using (var request = UnityWebRequest.Get(path))
                {
                    request.timeout = 25;
                    yield return request.SendWebRequest();
                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        Debug.LogWarning("Could not load " + relative + " / " + request.error);
                        yield break;
                    }
                    bytes = request.downloadHandler.data;
                }
            }
            else
            {
                try { bytes = File.ReadAllBytes(path); }
                catch (IOException) { yield break; }
            }
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            texture.name = relative;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            if (ImageConversion.LoadImage(texture, bytes, !keepPixels)) complete(texture);
            else Destroy(texture);
        }

        void Retry()
        {
            if (pendingEnding) ShowEnding(pendingRoom / Island.ChapterSize);
            else Prepare(pendingRoom, pendingReplay);
        }

        void DrawLoad()
        {
            targets.Clear();
            modal.Shape(full, C(0x0A303A, .81f));
            var r = SheetRect(811, loadFailed ? 546 : 387);
            var room = island.rooms[pendingRoom];
            string title = pendingEnding ? room.chapter.ending : room.name;
            PaperPage(modal, r, .86f);
            modal.Landmark(pendingRoom / Island.ChapterSize, Box(r.center.x, r.y + 53, 245));
            modal.Label(loadFailed ? "Couldn’t open " + title : title,
                Across(r, 177, 80, 64), 49, Ink, Face.Title);
            modal.Label(loadFailed ? "Check your connection and try again." :
                pendingEnding ? "Opening the last page…" : "Gathering the little things…",
                Across(r, 258, 70, 59), 35, Teal);
            if (!loadFailed) return;
            Button(modal, At(r, 61, 358, 309, 113), "Back", Back, Enamel.Ivory);
            Button(modal, At(r, 396, 358, 353, 113), "Try again", Retry, Enamel.Orange, Pin.Restart);
        }
    }
}
