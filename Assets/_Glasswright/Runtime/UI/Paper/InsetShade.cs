using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>A sombra para dentro de uma moldura (HTML: box-shadow inset, sem deslocamento), por cima da cor do USS.</summary>
    internal static class InsetShade
    {
        private const int Columns = 40, Rows = 32;

        /// <summary>
        /// Quanto da sombra cai num ponto de uma caixa de <paramref name="size"/>: metade na borda, nada no meio.
        /// </summary>
        internal static float At(Vector2 point, Vector2 size, float blur)
        {
            var sigma = blur / 2;
            return 1 - Lit(point.x, size.x, sigma) * Lit(point.y, size.y, sigma);
        }

        /// <summary>
        /// Escurece as beiradas; <paramref name="frame"/> é a largura da moldura, que no HTML também é sombra e fica dentro da
        /// caixa.
        /// </summary>
        internal static void Draw(MeshGenerationContext ctx, float frame, float blur, float alpha)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            var inset = new Vector2(frame, frame);
            var box = size + inset * 2;
            PaperGrid.Fill(ctx, size, Columns, Rows, 0,
                p => new Color(0, 0, 0, SoftShadow.DarkAlpha(alpha * At(p + inset, box, blur))));
        }

        private static float Lit(float x, float length, float sigma) =>
            Mathf.Clamp01(SoftShadow.Normal(x / sigma) - SoftShadow.Normal((x - length) / sigma));
    }
}
