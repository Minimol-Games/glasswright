using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E04 · os desenhos do catálogo de discos que o USS não faz: os discos, os tracejados, a tesoura do cupom, a dobra do
    /// meio e a etiqueta de despacho (HTML: .k-discos .disc, .lb, .cupom, .tag).
    /// </summary>
    internal static class RecordCatalogueArt
    {
        private static readonly Color Hole = new Color32(43, 28, 17, 255);
        private static readonly Color Vinyl = new Color32(22, 17, 13, 255);
        private static readonly Color Groove = new Color32(36, 28, 22, 255);
        private static readonly Color SmallVinyl = new Color32(29, 23, 18, 255);
        private static readonly Color Brown = new Color32(90, 70, 48, 255);
        private static readonly Color Brass = new Color32(184, 138, 58, 255);
        private static readonly Color TagPaper = new Color32(233, 215, 166, 255);
        private static readonly Color Fold = new Color(90 / 255f, 60 / 255f, 20 / 255f, 0.3f);
        private static readonly Color NoFold = new Color(90 / 255f, 60 / 255f, 20 / 255f, 0);

        /// <summary>.disc: o disco grande, com os sulcos e o brilho.</summary>
        internal static void DrawRecord(MeshGenerationContext ctx, Color label)
        {
            var size = ctx.visualElement.layout.size;
            if (!IsDrawable(size)) return;
            var p = ctx.painter2D;
            var c = size / 2;
            var k = size.x / 190;
            Disc(p, c, 95 * k, Groove);
            Disc(p, c, 84.5f * k, Vinyl);
            Disc(p, c, 74.5f * k, Groove);
            Disc(p, c, 66.5f * k, Vinyl);
            Disc(p, c, 58.5f * k, Groove);
            Disc(p, c, 52.5f * k, Vinyl);
            Disc(p, c, 48.5f * k, label);
            // HTML: o conic-gradient, claro no meio de cada fatia (a volta começa no alto).
            Shine(p, c, 95 * k, -15, 0.14f);
            Shine(p, c, 95 * k, 145, 0.1f);
            Disc(p, c, 5.5f * k, Hole);
        }

        /// <summary>.lb e .sl i: o disco pequeno.</summary>
        internal static void DrawSmallRecord(MeshGenerationContext ctx, Color label)
        {
            var size = ctx.visualElement.layout.size;
            if (!IsDrawable(size)) return;
            var p = ctx.painter2D;
            var c = size / 2;
            var r = size.x / 2;
            Disc(p, c, r, SmallVinyl);
            Disc(p, c, r * 0.5f, label);
            Disc(p, c, r * 0.15f, Hole);
        }

        /// <summary>border: dashed, por dentro do elemento.</summary>
        internal static void DrawDashes(MeshGenerationContext ctx, Color color, float width, float dash, float gap)
        {
            var size = ctx.visualElement.layout.size;
            if (!IsDrawable(size)) return;
            var p = ctx.painter2D;
            p.strokeColor = color;
            p.lineWidth = width;
            p.BeginPath();
            var h = width / 2;
            Dashes(p, new Vector2(0, h), new Vector2(size.x, h), dash, gap);
            Dashes(p, new Vector2(size.x - h, 0), new Vector2(size.x - h, size.y), dash, gap);
            Dashes(p, new Vector2(size.x, size.y - h), new Vector2(0, size.y - h), dash, gap);
            Dashes(p, new Vector2(h, size.y), new Vector2(h, 0), dash, gap);
            p.Stroke();
        }

        /// <summary>.dr: o fio tracejado embaixo da linha.</summary>
        internal static void DrawRowLine(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!IsDrawable(size)) return;
            var p = ctx.painter2D;
            p.strokeColor = new Color32(205, 187, 146, 255);
            p.lineWidth = 1;
            p.BeginPath();
            Dashes(p, new Vector2(0, size.y - 0.5f), new Vector2(size.x, size.y - 0.5f), 4, 3);
            p.Stroke();
        }

        /// <summary>.cupom:before: a tesoura no picote.</summary>
        internal static void DrawScissors(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!IsDrawable(size)) return;
            var p = ctx.painter2D;
            p.strokeColor = Brown;
            p.lineWidth = 1.8f;
            var y = size.y / 2;
            foreach (var side in new[] { -1f, 1f })
            {
                p.BeginPath();
                p.Arc(new Vector2(4.5f, y + side * 4.5f), 3, 0, 360);
                p.Stroke();
                p.BeginPath();
                p.MoveTo(new Vector2(7, y + side * 3));
                p.LineTo(new Vector2(size.x - 1, y - side * 4.5f));
                p.Stroke();
            }
        }

        /// <summary>A sombra da dobra entre as duas páginas (HTML: box-shadow inset de .cl e .cr).</summary>
        internal static void DrawFold(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!IsDrawable(size)) return;
            var half = size.x / 2;
            Shade(ctx, 0, half, size.y, NoFold, Fold);
            Shade(ctx, half, size.x, size.y, Fold, NoFold);
        }

        /// <summary>.tag: a etiqueta de despacho, com o bico e o ilhós.</summary>
        internal static void DrawTag(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!IsDrawable(size)) return;
            var p = ctx.painter2D;
            p.fillColor = TagPaper;
            p.BeginPath();
            p.MoveTo(new Vector2(16, 0));
            p.LineTo(new Vector2(size.x, 0));
            p.LineTo(size);
            p.LineTo(new Vector2(16, size.y));
            p.LineTo(new Vector2(0, size.y / 2));
            p.ClosePath();
            p.Fill();
            Disc(p, new Vector2(16.5f, size.y / 2), 6.5f, Brass);
            Disc(p, new Vector2(16.5f, size.y / 2), 4.5f, Hole);
        }

        internal static void Dashes(Painter2D p, Vector2 from, Vector2 to, float dash, float gap)
        {
            var length = Vector2.Distance(from, to);
            // O ritmo é esticado para o traço começar e acabar nos cantos.
            var count = Mathf.Max(1, Mathf.Round((length + gap) / (dash + gap)));
            var step = (length + gap) / count;
            var on = step - gap;
            for (var i = 0; i < count; i++)
            {
                p.MoveTo(Vector2.Lerp(from, to, i * step / length));
                p.LineTo(Vector2.Lerp(from, to, (i * step + on) / length));
            }
        }

        private static void Disc(Painter2D p, Vector2 center, float radius, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(center, radius, 0, 360);
            p.Fill();
        }

        private static void Shine(Painter2D p, Vector2 center, float radius, float middle, float alpha)
        {
            const int layers = 5;
            p.fillColor = new Color(1, 1, 1, alpha / layers);
            for (var i = 1; i <= layers; i++)
            {
                var half = 15f * i / layers;
                p.BeginPath();
                p.MoveTo(center);
                p.Arc(center, radius, middle - half, middle + half);
                p.ClosePath();
                p.Fill();
            }
        }

        private static void Shade(MeshGenerationContext ctx, float left, float right, float height, Color from, Color to)
        {
            var mesh = ctx.Allocate(4, 6);
            void Corner(float x, float y, Color tint) =>
                mesh.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = tint });
            Corner(left, 0, from);
            Corner(right, 0, to);
            Corner(right, height, to);
            Corner(left, height, from);
            foreach (var i in new ushort[] { 0, 1, 2, 2, 3, 0 }) mesh.SetNextIndex(i);
        }

        internal static bool IsDrawable(Vector2 size) => size.x > 0 && size.y > 0;
    }
}
