using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// O papel das pílulas do canto do HUD (HTML: #gwHud .hp): degradê da cor de fundo do USS até #EDE0C2, fio #C9B386,
    /// lateral #B9A274 de 2px e a sombra 0 6px 14px rgba(20, 12, 6, .35). Os raios vêm do USS, um por lado.
    /// </summary>
    internal static class PillPaper
    {
        private static readonly Color Bottom = new Color32(0xED, 0xE0, 0xC2, 255), Edge = new Color32(0xC9, 0xB3, 0x86, 255),
            Side = new Color32(0xB9, 0xA2, 0x74, 255);

        internal static void Draw(MeshGenerationContext ctx)
        {
            var e = ctx.visualElement;
            var size = e.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            var style = e.resolvedStyle;
            float left = Radius(style.borderTopLeftRadius, size.y), right = Radius(style.borderTopRightRadius, size.y);
            SoftShadow.Draw(ctx, new Rect(0, 6, size.x, size.y),
                new Color(20 / 255f, 12 / 255f, 6 / 255f, SoftShadow.DarkAlpha(.35f)), 14);
            var brush = new CanvasBrush(ctx);
            brush.Polygon(RoundedGradient.Outline(new Rect(0, 2, size.x, size.y), left, right));
            brush.Fill(Side);
            brush.Polygon(RoundedGradient.Outline(new Rect(0, 0, size.x, size.y), left, right));
            brush.Fill(Edge);
            // Sem fio no lado reto, onde a pílula da lata encosta na da data.
            float l = left > 0 ? 1 : 0, r = right > 0 ? 1 : 0;
            RoundedGradient.Fill(ctx, RoundedGradient.Outline(new Rect(l, 1, size.x - l - r, size.y - 2), left - l, right - r), 1, size.y - 1,
                style.backgroundColor, Bottom);
        }

        private static float Radius(float radius, float height) => Mathf.Min(radius, height / 2);
    }
}
