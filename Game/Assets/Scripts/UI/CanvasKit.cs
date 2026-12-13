using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Tidywick
{
    public enum Mark
    {
        Menu, Close, Back, Next, Play, Pause, Undo, Hint, Zoom, Less, Check, Lock,
        Audio, Mute, Music, Restart, Help, Rooms, Home, Star, Sparkle, Motion, Book, Settings, Basket
    }

    public enum Face { Body, Bold, Title }

    // All coordinates use a top-left origin. Each layer reuses a small set
    // of graphics rather than allocating a new hierarchy after every tap.
    public sealed class CanvasKit
    {
        public readonly RectTransform root;
        readonly List<Paper> papers = new List<Paper>();
        readonly List<RawImage> images = new List<RawImage>();
        readonly List<Text> labels = new List<Text>();
        int nPapers, nImages, nLabels;
        static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        public static Texture2D Sheet { get; private set; }
        static readonly Font[] Fonts = new Font[3];

        public CanvasKit(Transform parent, string name, bool clip = false)
        {
            root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            if (clip) root.gameObject.AddComponent<RectMask2D>();
            Stretch(root);
        }

        public static Texture2D Art(string name)
        {
            if (Textures.TryGetValue(name, out var texture) && texture) return texture;
            texture = Resources.Load<Texture2D>("Art/" + name);
            if (!texture)
            {
                // Keeping photographic-size art as JPEG bytes avoids a full
                // uncompressed RGB texture in the initial Web download.
                var source = Resources.Load<TextAsset>("Art/" + name);
                if (!source) throw new InvalidOperationException("Missing artwork: " + name);
                texture = new Texture2D(2, 2, TextureFormat.RGB24, true)
                {
                    name = name, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp
                };
                if (!texture.LoadImage(source.bytes, true)) throw new InvalidOperationException("Bad image: " + name);
                Resources.UnloadAsset(source);
            }
            Textures[name] = texture;
            return texture;
        }

        public static void Stretch(RectTransform target)
        {
            target.anchorMin = Vector2.zero;
            target.anchorMax = Vector2.one;
            target.offsetMin = Vector2.zero;
            target.offsetMax = Vector2.zero;
        }

        public static void Place(RectTransform target, Rect bounds, float angle = 0)
        {
            target.anchorMin = target.anchorMax = Vector2.up;
            target.pivot = new Vector2(.5f, .5f);
            target.sizeDelta = bounds.size;
            target.anchoredPosition = new Vector2(bounds.center.x, -bounds.center.y);
            target.localEulerAngles = new Vector3(0, 0, -angle);
            target.localScale = Vector3.one;
        }

        T Take<T>(List<T> pool, ref int index, Rect bounds, float angle = 0) where T : Graphic
        {
            if (index == pool.Count)
            {
                var element = new GameObject(typeof(T).Name, typeof(RectTransform), typeof(CanvasRenderer), typeof(T)).GetComponent<T>();
                element.raycastTarget = false;
                element.transform.SetParent(root, false);
                pool.Add(element);
            }
            T result = pool[index++];
            result.gameObject.SetActive(true);
            result.transform.SetAsLastSibling();
            Place(result.rectTransform, bounds, angle);
            return result;
        }

        public void Begin() { nPapers = nImages = nLabels = 0; }

        public void End()
        {
            Retire(papers, nPapers);
            Retire(images, nImages);
            Retire(labels, nLabels);
        }

        static void Retire<T>(List<T> pool, int index) where T : Graphic
        {
            for (int i = index; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
        }

        public Paper Shape(Rect rect, Color color, float radius = 0, Color? bottom = null, float angle = 0)
        {
            var p = Take(papers, ref nPapers, rect, angle);
            p.Set(color, radius, bottom ?? color);
            return p;
        }

        public Text Label(string words, Rect rect, int size, Color color, Face style = Face.Body,
            TextAnchor alignment = TextAnchor.MiddleCenter, bool wrap = false)
        {
            int font = (int)style;
            if (!Fonts[font]) Fonts[font] = Resources.Load<Font>("Fonts/" +
                (style == Face.Title ? "Fraunces-ExtraBold" : style == Face.Bold ? "Nunito-Black" : "Nunito-Bold"));
            var text = Take(labels, ref nLabels, rect);
            text.font = Fonts[font];
            text.fontSize = size;
            text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.alignByGeometry = true;
            text.supportRichText = false;
            text.alignment = alignment;
            text.lineSpacing = 1.02f;
            text.color = color;
            text.text = words;
            return text;
        }

        public RawImage Picture(string name, Rect rect, Color? tint = null, float angle = 0, Rect? uv = null)
        {
            var image = Take(images, ref nImages, rect, angle);
            image.texture = Art(name);
            image.uvRect = uv ?? new Rect(0, 0, 1, 1);
            image.color = tint ?? Color.white;
            return image;
        }

        public RawImage RoomPicture(Texture2D texture, Rect rect)
        {
            var image = Take(images, ref nImages, rect);
            image.texture = texture;
            image.uvRect = new Rect(0, 0, 1, 1);
            image.color = Color.white;
            return image;
        }

        public RawImage Cover(string name, Rect rect, float focusX = .5f, float focusY = .5f)
        {
            return Cover(Art(name), rect, focusX, focusY);
        }

        public RawImage Cover(Texture2D texture, Rect rect, float focusX = .5f, float focusY = .5f)
        {
            float ratio = (rect.width / rect.height) / ((float)texture.width / texture.height);
            float w = Mathf.Min(1, ratio), h = Mathf.Min(1, 1 / ratio);
            var image = RoomPicture(texture, rect);
            image.uvRect = new Rect((1 - w) * focusX, (1 - h) * (1 - focusY), w, h);
            return image;
        }

        static Rect Cell(int icon, int n) => new Rect(icon % n / (float)n, 1f - (icon / n + 1f) / n, 1f / n, 1f / n);

        public RawImage Icon(Mark mark, Rect bounds, Color tint, float angle = 0) =>
            Picture("controls", bounds, tint, angle, Cell((int)mark, 5));

        public static Rect ItemCell(int icon)
        {
            // Each chapter atlas is composed of four 4x4 sheets.
            int quadrant = icon / 16;
            int column = (quadrant % 2) * 4 + icon % 4;
            int row = (quadrant / 2) * 4 + icon % 16 / 4;
            return Cell(row * 8 + column, 8);
        }

        public static void UseSheet(Texture2D texture)
        {
            if (Sheet && Sheet != texture) UnityEngine.Object.Destroy(Sheet);
            Sheet = texture;
        }

        public RawImage Item(int icon, Rect rect, float angle = 0, Color? tint = null)
        {
            var result = Take(images, ref nImages, rect, angle);
            result.texture = Sheet;
            result.uvRect = ItemCell(icon);
            result.color = tint ?? Color.white;
            return result;
        }

        public static int HitPiece(Board board, Vector2 point, float zoom)
        {
            int nearest = -1;
            float distance = 54 / zoom;
            // Resolve alpha-accurate hits front to back, then allow a small
            // finger tolerance only where no actual pixel was touched.
            for (int j = board.DrawOrder.Length - 1; j >= 0; j--)
            {
                int id = board.DrawOrder[j];
                if (!board.Visible(id)) continue;
                Piece p = board.Pieces[id];
                Vector2 offset = point - new Vector2(p.x, p.y);
                if (offset.sqrMagnitude > p.size * p.size * .66f) continue;
                float angle = -p.tilt * Mathf.Deg2Rad;
                float cs = Mathf.Cos(angle), sn = Mathf.Sin(angle);
                Vector2 sample = new Vector2(offset.x * cs - offset.y * sn, offset.x * sn + offset.y * cs);
                // Center taps on a hollow ring or an open handle should lift
                // the exposed object, even if the pixel inside is transparent.
                if (offset.sqrMagnitude < p.size * p.size * .045f && board.Cover(id) < 0) return id;
                if (HitItem(p.icon, sample / p.size + new Vector2(.5f, .5f))) return id;
                if (offset.magnitude < distance && board.Cover(id) < 0)
                {
                    nearest = id;
                    distance = offset.magnitude;
                }
            }
            return nearest;
        }

        // Ignore transparent corners and holes when several sprites overlap.
        public static bool HitItem(int icon, Vector2 uv)
        {
            if (uv.x < 0 || uv.y < 0 || uv.x >= 1 || uv.y >= 1) return false;
            Rect cell = ItemCell(icon);
            var tex = Sheet;
            var sample = tex.GetPixelBilinear(cell.x + cell.width * uv.x, cell.y + cell.height * (1 - uv.y));
            return sample.a > .29f;
        }
    }
}
