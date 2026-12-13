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
        static readonly string[] Atlases = { "shore", "gardenItems", "loftItems", "chartItems" };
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
            if (!texture) throw new InvalidOperationException("Missing artwork: " + name);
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

        public RawImage Cover(string name, Rect rect, float focusX = .5f, float focusY = .5f)
        {
            var texture = Art(name);
            float ratio = (rect.width / rect.height) / ((float)texture.width / texture.height);
            float w = Mathf.Min(1, ratio), h = Mathf.Min(1, 1 / ratio);
            return Picture(name, rect, uv: new Rect((1 - w) * focusX, (1 - h) * (1 - focusY), w, h));
        }

        static Rect Cell(int icon, int n) => new Rect(icon % n / (float)n, 1f - (icon / n + 1f) / n, 1f / n, 1f / n);

        public RawImage Icon(Mark mark, Rect bounds, Color tint, float angle = 0) =>
            Picture("controls", bounds, tint, angle, Cell((int)mark, 5));

        public RawImage Item(int icon, Rect rect, float angle = 0, Color? tint = null) =>
            Picture(Atlases[icon / 16], rect, tint, angle, Cell(icon % 16, 4));

        // Ignore transparent corners and holes when several sprites overlap.
        public static bool HitItem(int icon, Vector2 uv)
        {
            if (uv.x < 0 || uv.y < 0 || uv.x >= 1 || uv.y >= 1) return false;
            Rect cell = Cell(icon % 16, 4);
            var tex = Art(Atlases[icon / 16]);
            var sample = tex.GetPixelBilinear(cell.x + cell.width * uv.x, cell.y + cell.height * (1 - uv.y));
            return sample.a > .29f;
        }
    }
}
