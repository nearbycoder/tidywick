using UnityEngine;
using UnityEngine.UI;

namespace Tidywick
{
    // One atlas and one mesh per room. Hundreds of independent, pickable
    // objects do not need individual GameObjects or per-frame Update calls.
    public sealed class PileSurface : MaskableGraphic
    {
        Board board;
        int highlighted;
        public override Texture mainTexture => CanvasKit.Sheet;
        public void Render(Board current, int hint)
        {
            board = current;
            highlighted = hint;
            gameObject.SetActive(!board.Clear);
            transform.SetAsLastSibling();
            SetAllDirty();
        }

        static readonly Color32 SoftShadow = new Color32(65, 39, 21, 68);
        static readonly Color32 ContactShadow = new Color32(49, 24, 10, 83);
        static readonly Color32 Hidden = new Color32(218, 210, 201, 255);
        static readonly Color32 Normal = new Color32(255, 255, 255, 255);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (board == null || board.Clear) return;
            var rect = rectTransform.rect;
            foreach (int id in board.DrawOrder)
            {
                if (!board.Visible(id) || id == highlighted) continue;
                var p = board.Pieces[id];
                Rect uv = CanvasKit.ItemCell(p.icon);
                Vector2 mid = new Vector2(rect.xMin + p.x, rect.yMax - p.y);
                float phi = -p.tilt * Mathf.Deg2Rad;
                Vector2 x = new Vector2(Mathf.Cos(phi), Mathf.Sin(phi)) * (.5f * p.size);
                Vector2 y = new Vector2(-x.y, x.x);
                Quad(vh, mid + new Vector2(1, -6), x, y, SoftShadow, uv);
                Quad(vh, mid + new Vector2(0, -2.6f), x, y, ContactShadow, uv);
                Quad(vh, mid, x, y, board.Cover(id) < 0 ? Normal : Hidden, uv);
            }
        }

        static void Quad(VertexHelper vh, Vector2 mid, Vector2 x, Vector2 y, Color32 color, Rect uv)
        {
            int n = vh.currentVertCount;
            vh.AddVert(mid - x - y, color, uv.min);
            vh.AddVert(mid - x + y, color, new Vector2(uv.xMin, uv.yMax));
            vh.AddVert(mid + x + y, color, uv.max);
            vh.AddVert(mid + x - y, color, new Vector2(uv.xMax, uv.yMin));
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }
}
