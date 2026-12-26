using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E02 · os desenhos do balcão da Glass Co. que o USS não faz: a parede listrada, o tampo com veios, o latão, o laço
    /// das folhas, a lista rasgada, os riscos à tinta e a sineta (HTML: .k-loja, .brassplate e o SVG de #bell).
    /// </summary>
    internal static class GlassCoArt
    {
        internal static readonly Color BlueInk = new Color32(53, 80, 124, 255);
        internal static readonly Color RedInk = new Color32(162, 59, 42, 255);
        private static readonly Color Ink = new Color32(58, 42, 28, 255);

        /// <summary>#wall: listras de 80 px, sombra no alto e o rodapé de 26 px.</summary>
        internal static void DrawWall(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!IsDrawable(size)) return;
            var p = ctx.painter2D;
            for (var x = 0f; x < size.x; x += 80) Box(p, x, 0, 2, size.y, new Color(0, 0, 0, 0.08f));
            Gradient(ctx, 0, size.y * 0.4f, size.x, new Color(0, 0, 0, 0.35f), new Color(0, 0, 0, 0));
            Box(ctx.painter2D, 0, size.y - 26, size.x, 26, Ink);
        }

        /// <summary>#counter: a borda clara, a fresta e os veios quase deitados.</summary>
        internal static void DrawCounter(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!IsDrawable(size)) return;
            var p = ctx.painter2D;
            const float slope = 0.0175f;
            p.strokeColor = new Color(0, 0, 0, 0.12f);
            p.lineWidth = 2;
            p.BeginPath();
            for (var y = 0f; y < size.y + size.x * slope; y += 30)
            {
                p.MoveTo(new Vector2(0, y - size.x * slope));
                p.LineTo(new Vector2(size.x, y));
            }
            p.Stroke();
            Box(p, 0, 0, size.x, 14, new Color32(154, 106, 58, 255));
            Box(p, 0, 14, size.x, 4, new Color32(74, 47, 28, 255));
        }

        /// <summary>.brassplate: o latão claro em cima.</summary>
        internal static void DrawBrass(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!IsDrawable(size)) return;
            var light = new Color32(231, 196, 119, 255);
            var middle = new Color32(184, 138, 58, 255);
            Gradient(ctx, 0, size.y * 0.55f, size.x, light, middle);
            Gradient(ctx, size.y * 0.55f, size.y - 2, size.x, middle, new Color32(138, 100, 32, 255));
        }

        /// <summary>.laco: a fita e o nó.</summary>
        internal static void DrawBow(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!IsDrawable(size)) return;
            var p = ctx.painter2D;
            Box(p, 0, 3, size.x, 10, new Color(60 / 255f, 40 / 255f, 20 / 255f, 0.25f));
            Box(p, 0, 3, size.x, 3, new Color32(217, 181, 122, 255));
            Box(p, 0, 10, size.x, 3, new Color32(169, 130, 74, 255));
            Oval(p, size / 2, 5, 6.5f);
            p.fillColor = new Color32(201, 165, 106, 255);
            p.Fill();
            p.strokeColor = new Color32(138, 100, 54, 255);
            p.lineWidth = 2;
            p.Stroke();
        }

        /// <summary>#cola: a folha pautada, com a margem, o rasgo embaixo e a tachinha.</summary>
        internal static void DrawTornList(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!IsDrawable(size)) return;
            var p = ctx.painter2D;
            const int teeth = 14;
            p.fillColor = new Color32(246, 239, 216, 255);
            p.BeginPath();
            p.MoveTo(Vector2.zero);
            p.LineTo(new Vector2(size.x, 0));
            for (var i = teeth; i >= 0; i--) p.LineTo(new Vector2(size.x * i / teeth, size.y - (i % 2 == 0 ? 0 : 7)));
            p.ClosePath();
            p.Fill();
            for (var y = 25f; y < size.y - 8; y += 26) Box(p, 0, y, size.x, 1, new Color(90 / 255f, 120 / 255f, 170 / 255f, 0.22f));
            Box(p, 21, 0, 1, size.y - 8, new Color(190 / 255f, 90 / 255f, 80 / 255f, 0.35f));
            Disc(p, new Vector2(size.x / 2, 12), 7, new Color32(184, 138, 58, 255));
            Disc(p, new Vector2(size.x / 2 - 2, 10), 3, new Color32(243, 217, 138, 255));
        }

        /// <summary>#cola .ln i: a caixinha e o visto verde.</summary>
        internal static void DrawTick(MeshGenerationContext ctx, bool done)
        {
            var p = ctx.painter2D;
            p.strokeColor = new Color32(44, 61, 92, 255);
            p.lineWidth = 1.5f;
            p.BeginPath();
            p.MoveTo(new Vector2(1, 4));
            p.LineTo(new Vector2(12, 3.5f));
            p.LineTo(new Vector2(12.5f, 14.5f));
            p.LineTo(new Vector2(1.5f, 15));
            p.ClosePath();
            p.Stroke();
            if (!done) return;
            p.strokeColor = new Color32(63, 106, 69, 255);
            p.lineWidth = 2.5f;
            p.BeginPath();
            p.MoveTo(new Vector2(3, 8));
            p.LineTo(new Vector2(6, 12));
            p.LineTo(new Vector2(13, 1));
            p.Stroke();
        }

        /// <summary>Um "×" à mão no meio do elemento.</summary>
        internal static void DrawCross(MeshGenerationContext ctx, Color ink)
        {
            var c = ctx.visualElement.layout.size / 2;
            const float r = 4.5f;
            var p = ctx.painter2D;
            p.strokeColor = ink;
            p.lineWidth = 2;
            p.BeginPath();
            p.MoveTo(c + new Vector2(-r, -r));
            p.LineTo(c + new Vector2(r, r));
            p.MoveTo(c + new Vector2(r, -r));
            p.LineTo(c + new Vector2(-r, r));
            p.Stroke();
        }

        /// <summary>O "−" ou o "+" dos botões da quantidade.</summary>
        internal static void DrawSign(MeshGenerationContext ctx, bool plus)
        {
            var c = ctx.visualElement.layout.size / 2;
            Box(ctx.painter2D, c.x - 5, c.y - 0.75f, 10, 1.5f, Ink);
            if (plus) Box(ctx.painter2D, c.x - 0.75f, c.y - 5, 1.5f, 10, Ink);
        }

        /// <summary>O SVG da sineta, em 110 × 80.</summary>
        internal static void DrawBell(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            var edge = new Color32(42, 28, 14, 255);
            p.lineWidth = 3;
            p.strokeColor = edge;
            // HTML: M15 66 q0-50 40-50 t40 50 z
            p.fillColor = new Color32(217, 164, 65, 255);
            p.BeginPath();
            p.MoveTo(new Vector2(15, 66));
            p.BezierCurveTo(new Vector2(15, 32.7f), new Vector2(28.3f, 16), new Vector2(55, 16));
            p.BezierCurveTo(new Vector2(81.7f, 16), new Vector2(95, 32.7f), new Vector2(95, 66));
            p.ClosePath();
            p.Fill();
            p.Stroke();
            p.strokeColor = new Color(1, 233 / 255f, 176 / 255f, 0.7f);
            p.lineWidth = 4;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(30, 58));
            p.QuadraticCurveTo(new Vector2(32, 30), new Vector2(50, 24));
            p.Stroke();
            p.lineCap = LineCap.Butt;
            Box(p, 6, 64, 98, 12, new Color32(138, 100, 32, 255));
            p.strokeColor = edge;
            p.lineWidth = 3;
            p.Stroke();
            Oval(p, new Vector2(55, 10), 8, 8);
            p.fillColor = new Color32(255, 233, 176, 255);
            p.Fill();
            p.Stroke();
        }

        private static bool IsDrawable(Vector2 size) => size.x > 0 && size.y > 0;

        private static void Disc(Painter2D p, Vector2 centre, float radius, Color color)
        {
            Oval(p, centre, radius, radius);
            p.fillColor = color;
            p.Fill();
        }

        private static void Oval(Painter2D p, Vector2 c, float rx, float ry)
        {
            const float k = 0.5523f;
            p.BeginPath();
            p.MoveTo(c + new Vector2(rx, 0));
            p.BezierCurveTo(c + new Vector2(rx, ry * k), c + new Vector2(rx * k, ry), c + new Vector2(0, ry));
            p.BezierCurveTo(c + new Vector2(-rx * k, ry), c + new Vector2(-rx, ry * k), c + new Vector2(-rx, 0));
            p.BezierCurveTo(c + new Vector2(-rx, -ry * k), c + new Vector2(-rx * k, -ry), c + new Vector2(0, -ry));
            p.BezierCurveTo(c + new Vector2(rx * k, -ry), c + new Vector2(rx, -ry * k), c + new Vector2(rx, 0));
            p.ClosePath();
        }

        private static void Box(Painter2D p, float x, float y, float width, float height, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(new Vector2(x, y));
            p.LineTo(new Vector2(x + width, y));
            p.LineTo(new Vector2(x + width, y + height));
            p.LineTo(new Vector2(x, y + height));
            p.ClosePath();
            p.Fill();
        }

        private static void Gradient(MeshGenerationContext ctx, float top, float bottom, float width, Color from, Color to)
        {
            var mesh = ctx.Allocate(4, 6);
            mesh.SetNextVertex(new Vertex { position = new Vector3(0, top, Vertex.nearZ), tint = from });
            mesh.SetNextVertex(new Vertex { position = new Vector3(width, top, Vertex.nearZ), tint = from });
            mesh.SetNextVertex(new Vertex { position = new Vector3(width, bottom, Vertex.nearZ), tint = to });
            mesh.SetNextVertex(new Vertex { position = new Vector3(0, bottom, Vertex.nearZ), tint = to });
            foreach (var i in new ushort[] { 0, 1, 2, 0, 2, 3 }) mesh.SetNextIndex(i);
        }
    }
}
