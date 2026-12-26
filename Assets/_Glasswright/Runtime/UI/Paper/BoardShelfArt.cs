using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>E06 · os desenhos da estante de pranchas: a fita, o tracejado e o "+" da vaga (HTML: .fita, .nova e .mais).</summary>
    internal static class BoardShelfArt
    {
        private static readonly Color OrderRed = new Color32(162, 59, 42, 255);
        private static readonly Color GalleryGreen = new Color32(63, 90, 69, 255);
        private static readonly Color Empty = new Color32(140, 115, 80, 255);

        internal static void DrawOrderRibbon(MeshGenerationContext ctx) => DrawRibbon(ctx, OrderRed);

        internal static void DrawGalleryRibbon(MeshGenerationContext ctx) => DrawRibbon(ctx, GalleryGreen);

        internal static void DrawDashes(MeshGenerationContext ctx) => RecordCatalogueArt.DrawDashes(ctx, Empty, 2.5f, 8, 5);

        internal static void DrawPlus(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!RecordCatalogueArt.IsDrawable(size)) return;
            var p = ctx.painter2D;
            p.strokeColor = Empty;
            p.lineWidth = 3;
            p.BeginPath();
            p.MoveTo(new Vector2(0, size.y / 2));
            p.LineTo(new Vector2(size.x, size.y / 2));
            p.MoveTo(new Vector2(size.x / 2, 0));
            p.LineTo(new Vector2(size.x / 2, size.y));
            p.Stroke();
        }

        // HTML: clip-path polygon(0 0, 100% 0, 100% 100%, 50% 82%, 0 100%).
        private static void DrawRibbon(MeshGenerationContext ctx, Color color)
        {
            var size = ctx.visualElement.layout.size;
            if (!RecordCatalogueArt.IsDrawable(size)) return;
            var p = ctx.painter2D;
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(Vector2.zero);
            p.LineTo(new Vector2(size.x, 0));
            p.LineTo(size);
            p.LineTo(new Vector2(size.x / 2, size.y * 0.82f));
            p.LineTo(new Vector2(0, size.y));
            p.ClosePath();
            p.Fill();
        }
    }
}
