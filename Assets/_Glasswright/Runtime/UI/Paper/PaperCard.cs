using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// O cartão de papel dos avisos e da legenda (HTML: #caption e #banner.side): var(--gw-papel), fio #C9B386, lateral
    /// #B9A274 de 2px e a sombra 0 10px 24px rgba(20, 12, 6, .45).
    /// </summary>
    internal static class PaperCard
    {
        private static readonly Color Paper = new Color32(0xF1, 0xE6, 0xCC, 255), Edge = new Color32(0xC9, 0xB3, 0x86, 255),
            Side = new Color32(0xB9, 0xA2, 0x74, 255);

        internal static void Draw(MeshGenerationContext ctx, float radius)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            var brush = new CanvasBrush(ctx);
            SoftShadow.Draw(ctx, new Rect(0, 10, size.x, size.y),
                new Color(20 / 255f, 12 / 255f, 6 / 255f, SoftShadow.DarkAlpha(.45f)), 24);
            brush.Rect(0, 2, size.x, size.y, radius);
            brush.Fill(Side);
            brush.Rect(0, 0, size.x, size.y, radius);
            brush.Fill(Edge);
            brush.Rect(1, 1, size.x - 2, size.y - 2, radius - 1);
            brush.Fill(Paper);
        }
    }
}
