using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// A moeda do saldo, no canto da tela e na pausa (HTML: .coin, #gwHud .coin): o miolo de latão com a borda e o aro de
    /// dentro, .14em cada, em latão escuro.
    /// </summary>
    internal static class CoinArt
    {
        private static readonly Color Brass = new Color32(0xE2, 0xB8, 0x66, 255), Ring = new Color32(0x8A, 0x64, 0x20, 255);

        /// <summary>
        /// A grossura do escuro em relação ao tamanho, medida no HTML a 1920 × 1080: 4,7 px em 16,3 (o navegador arredonda a
        /// borda para 2 px).
        /// </summary>
        internal const float RingShare = 0.288f;

        internal static void Draw(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.width;
            if (!(size > 0)) return;
            var centre = new Vector2(size / 2, size / 2);
            Disc(ctx.painter2D, centre, size / 2, Ring);
            Disc(ctx.painter2D, centre, size * (0.5f - RingShare), Brass);
        }

        private static void Disc(Painter2D p, Vector2 centre, float radius, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(centre, radius, Angle.Degrees(0), Angle.Degrees(360));
            p.Fill();
        }
    }
}
