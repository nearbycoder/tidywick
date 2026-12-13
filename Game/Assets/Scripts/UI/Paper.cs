using UnityEngine;
using UnityEngine.UI;

namespace Tidywick
{
    // Rounded UI geometry in logical pixels. The thin transparent outer ring
    // keeps corners smooth at both phone and large desktop canvas scales.
    public sealed class Paper : MaskableGraphic
    {
        float radius;
        Color bottom;

        public void Set(Color fill, float corners, Color shade)
        {
            color = fill;
            if (radius == corners && bottom == shade) return;
            radius = corners;
            bottom = shade;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float rad = Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2);
            float feather = Mathf.Min(rad, 1.05f / (canvas ? canvas.scaleFactor : 1));
            int steps = rad < 1 ? 0 : rad < 20 ? 5 : 12;
            var mid = r.center;
            vh.AddVert(mid, Color.Lerp(color, bottom, .5f), Vector2.zero);
            for (int corner = 0; corner < 4; ++corner)
            {
                Vector2 pivot = new Vector2(corner == 0 || corner == 3 ? r.xMax - rad : r.xMin + rad,
                    corner <= 1 ? r.yMax - rad : r.yMin + rad);
                for (int i = 0; i <= steps; i++)
                {
                    float angle = (corner + (steps == 0 ? 0 : (float)i / steps)) * Mathf.PI / 2;
                    Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    var pt = pivot + direction * rad;
                    Color c = Color.Lerp(bottom, color, (pt.y - r.yMin) / r.height);
                    vh.AddVert(pt - direction * feather, c, Vector2.zero);
                    c.a = 0;
                    vh.AddVert(pt, c, Vector2.zero);
                }
            }
            for (int i = 1; i < vh.currentVertCount; i += 2)
            {
                int next = i + 2 >= vh.currentVertCount ? 1 : i + 2;
                vh.AddTriangle(0, next, i);
                if (steps == 0) continue;
                vh.AddTriangle(i, next, i + 1);
                vh.AddTriangle(i + 1, next, next + 1);
            }
        }
    }
}
