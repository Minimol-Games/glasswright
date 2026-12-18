using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D11 · os ícones de contorno do HTML (le, desenhados pelo g2 no viewBox 32 × 32 com traço 2 e pontas redondas)
    /// que mais de uma tela da mesa usa: o selo de latão e a estrela.
    /// </summary>
    internal static class BenchIcons
    {
        // HTML: le.selo, M16 3l3 3.5 4.5-.8 … z, em coordenadas absolutas.
        private static readonly Vector2[] Seal =
        {
            new Vector2(16, 3), new Vector2(19, 6.5f), new Vector2(23.5f, 5.7f), new Vector2(24.3f, 10.2f),
            new Vector2(28, 13), new Vector2(25.8f, 16.4f), new Vector2(28, 20), new Vector2(24.3f, 22.8f),
            new Vector2(23.5f, 27.3f), new Vector2(19, 26.5f), new Vector2(16, 30), new Vector2(13, 26.5f),
            new Vector2(8.5f, 27.3f), new Vector2(7.7f, 22.8f), new Vector2(4, 20), new Vector2(6.2f, 16.4f),
            new Vector2(4, 13), new Vector2(7.7f, 10.2f), new Vector2(8.5f, 5.7f), new Vector2(13, 6.5f),
        };

        // HTML: le.estrela, M16 4l3.6 7.6 8.2 1-6 5.8 1.5 8.2L16 22.6 8.7 26.6l1.5-8.2-6-5.8 8.2-1z.
        private static readonly Vector2[] Star =
        {
            new Vector2(16, 4), new Vector2(19.6f, 11.6f), new Vector2(27.8f, 12.6f), new Vector2(21.8f, 18.4f),
            new Vector2(23.3f, 26.6f), new Vector2(16, 22.6f), new Vector2(8.7f, 26.6f), new Vector2(10.2f, 18.4f),
            new Vector2(4.2f, 12.6f), new Vector2(12.4f, 11.6f),
        };

        /// <summary>Desenha o ícone "selo" ou "estrela" em <paramref name="size"/> px; false se não é um deles.</summary>
        public static bool Draw(MeshGenerationContext ctx, string kind, float size, Color color)
        {
            var points = kind == "selo" ? Seal : kind == "estrela" ? Star : null;
            if (points == null) return false;
            var p = ctx.painter2D;
            var k = size / 32f;
            p.strokeColor = color;
            p.lineWidth = 2 * k;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(points[0] * k);
            for (var i = 1; i < points.Length; i++) p.LineTo(points[i] * k);
            p.ClosePath();
            p.Stroke();
            return true;
        }
    }
}
