using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// O desenho da moldura do foco: o tracejado claro com um contorno escuro por fora e as quatro cantoneiras, legível
    /// também em escala de cinza. HTML: #gwFocoForma.
    /// </summary>
    internal static class FocusFrameDrawing
    {
        private static readonly Color Paper = new Color(1, 246 / 255f, 223 / 255f, .95f);
        private static readonly Color Inner = new Color(1, 246 / 255f, 223 / 255f, .6f);
        private static readonly Color Dark = new Color(20 / 255f, 18 / 255f, 16 / 255f, .9f);

        private const float Radius = 6;
        private const float Dash = 6;
        private const float Gap = 4;
        private const float Corner = 14;
        private const float CornerWidth = 4;

        // HTML: left/top −5 px a partir de dentro da borda de 2 px.
        private const float CornerOut = 3;

        public static void Draw(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            var p = ctx.painter2D;
            var box = new Rect(Vector2.zero, size);
            // outline: 2px com outline-offset 1px
            Round(p, Grow(box, 2), Radius + 2, 2, Dark);
            // box-shadow: 0 0 0 1px inset, por dentro da borda
            Round(p, Grow(box, -2.5f), Radius - 2.5f, 1, Inner);
            Dashes(p, Grow(box, -1));
            var c = Grow(box, CornerOut);
            foreach (var (grow, color) in new[] { (1.5f, Dark), (0f, new Color(Paper.r, Paper.g, Paper.b, 1)) })
            {
                Bracket(p, new Vector2(c.xMin, c.yMin), 1, 1, grow, color);
                Bracket(p, new Vector2(c.xMax, c.yMin), -1, 1, grow, color);
                Bracket(p, new Vector2(c.xMin, c.yMax), 1, -1, grow, color);
                Bracket(p, new Vector2(c.xMax, c.yMax), -1, -1, grow, color);
            }
        }

        private static Rect Grow(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);

        private static void Round(Painter2D p, Rect r, float radius, float width, Color color)
        {
            p.strokeColor = color;
            p.lineWidth = width;
            p.BeginPath();
            p.MoveTo(new Vector2(r.xMin + radius, r.yMin));
            p.ArcTo(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), radius);
            p.ArcTo(new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax), radius);
            p.ArcTo(new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin), radius);
            p.ArcTo(new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), radius);
            p.ClosePath();
            p.Stroke();
        }

        // O Painter2D não traceja: cada lado leva um número inteiro de traços, sem quebrar no canto (as cantoneiras cobrem).
        private static void Dashes(Painter2D p, Rect r)
        {
            p.strokeColor = Paper;
            p.lineWidth = 2;
            Side(p, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin));
            Side(p, new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax));
            Side(p, new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax));
            Side(p, new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin));
        }

        private static void Side(Painter2D p, Vector2 from, Vector2 to)
        {
            var length = (to - from).magnitude;
            if (length <= 0) return;
            var count = Mathf.Max(1, Mathf.FloorToInt((length + Gap) / (Dash + Gap)));
            var step = (length + Gap) / count;
            var dir = (to - from) / length;
            p.BeginPath();
            for (var i = 0; i < count; i++)
            {
                p.MoveTo(from + dir * (i * step));
                p.LineTo(from + dir * (i * step + step - Gap));
            }
            p.Stroke();
        }

        private static void Bracket(Painter2D p, Vector2 corner, int sx, int sy, float grow, Color color)
        {
            var half = CornerWidth / 2;
            p.strokeColor = color;
            p.lineWidth = CornerWidth + 2 * grow;
            p.BeginPath();
            p.MoveTo(corner + new Vector2(sx * (Corner + grow), sy * half));
            p.LineTo(corner + new Vector2(sx * half, sy * half));
            p.LineTo(corner + new Vector2(sx * half, sy * (Corner + grow)));
            p.Stroke();
        }
    }
}
