using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>E05 · os desenhos do painel: os furos, a fachada da Glass Co. e a etiqueta (HTML: #board, #invite e .tag).</summary>
    internal static class ToolShelfArt
    {
        // HTML: background-size 38px 38px, com o furo de 2,5 px no meio.
        private const float HoleStep = 38;
        private const float HoleRadius = 2.5f;

        private static readonly Color Hole = new Color(0, 0, 0, SoftShadow.DarkAlpha(0.35f));
        private static readonly Color Ink = new Color32(58, 42, 28, 255);
        private static readonly Color TagPaper = new Color32(233, 215, 166, 255);
        private static readonly Color Red = new Color32(179, 38, 30, 255);

        internal static void DrawHoles(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!RecordCatalogueArt.IsDrawable(size)) return;
            var p = ctx.painter2D;
            p.fillColor = Hole;
            for (var y = HoleStep / 2; y < size.y; y += HoleStep)
            {
                // Um caminho por linha: o painel inteiro num só passa do limite de vértices.
                p.BeginPath();
                for (var x = HoleStep / 2; x < size.x; x += HoleStep)
                {
                    p.MoveTo(new Vector2(x + HoleRadius, y));
                    p.Arc(new Vector2(x, y), HoleRadius, 0, 360);
                    p.ClosePath();
                }
                p.Fill();
            }
        }

        /// <summary>A fachada, em 96 × 78.</summary>
        internal static void DrawShopFront(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            Shape(p, new Color32(216, 197, 154, 255), 2, new Vector2(2, 26), new Vector2(94, 26), new Vector2(94, 76), new Vector2(2, 76));
            Shape(p, new Color32(76, 91, 102, 255), 2, new Vector2(0, 26), new Vector2(96, 26), new Vector2(88, 10), new Vector2(8, 10));
            Shape(p, Red, 2, new Vector2(2, 36), new Vector2(94, 36), new Vector2(99, 45), new Vector2(-3, 45));
            Pane(p, 8, 50, 11, 22, Red);
            Pane(p, 21, 50, 11, 22, new Color32(240, 162, 26, 255));
            Pane(p, 34, 50, 11, 22, new Color32(47, 138, 79, 255));
            Pane(p, 52, 48, 14, 28, new Color32(107, 69, 38, 255));
            Pane(p, 72, 50, 11, 22, new Color32(42, 85, 201, 255));
        }

        /// <summary>A etiqueta com a ponta à esquerda e o furo.</summary>
        internal static void DrawTag(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!RecordCatalogueArt.IsDrawable(size)) return;
            var p = ctx.painter2D;
            var middle = size.y / 2;
            p.fillColor = TagPaper;
            p.BeginPath();
            p.MoveTo(new Vector2(0, middle));
            p.LineTo(new Vector2(16, 0));
            p.LineTo(new Vector2(size.x, 0));
            p.LineTo(size);
            p.LineTo(new Vector2(16, size.y));
            p.ClosePath();
            p.Fill();
            p.fillColor = Ink;
            p.BeginPath();
            p.Arc(new Vector2(16, middle), 4, 0, 360);
            p.Fill();
        }

        private static void Pane(Painter2D p, float x, float y, float w, float h, Color color) =>
            Shape(p, color, 1.6f, new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h));

        private static void Shape(Painter2D p, Color fill, float line, params Vector2[] points)
        {
            p.fillColor = fill;
            p.strokeColor = Ink;
            p.lineWidth = line;
            p.BeginPath();
            p.MoveTo(points[0]);
            for (var i = 1; i < points.Length; i++) p.LineTo(points[i]);
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }
    }
}
