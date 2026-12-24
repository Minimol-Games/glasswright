using UnityEngine;

namespace Glasswright.Framework.Input
{
    /// <summary>A mão ao longo de uma linha na tela, em pixels (A07; HTML: GWprojP e n.GWnivel).</summary>
    public static class LineDrag
    {
        /// <summary>
        /// Onde <paramref name="point"/> cai na linha: 0 em <paramref name="start"/>, 1 em <paramref name="end"/>, e além
        /// dos extremos. Zero numa linha sem comprimento.
        /// </summary>
        public static double Along(Vector2 start, Vector2 end, Vector2 point)
        {
            var d = end - start;
            var m = d.sqrMagnitude;
            return m > 0 ? Vector2.Dot(point - start, d) / (double)m : 0;
        }

        /// <summary>
        /// A distância da linha, em pixels; positiva à direita de quem vai de <paramref name="start"/> a
        /// <paramref name="end"/> (na horizontal, abaixo dela, como no HTML, com o y da página para baixo).
        /// </summary>
        public static double Offset(Vector2 start, Vector2 end, Vector2 point)
        {
            var d = end - start;
            var length = d.magnitude;
            if (length <= 0) return 0;
            var p = point - start;
            return (p.x * d.y - p.y * d.x) / length;
        }
    }
}
