using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D11 · o mapa da mesa grande (HTML: ftq_mapa): um canvas de 280 × 180 (mostrado a 140 × 90) no canto de baixo à
    /// esquerda, com o mundo da mesa grande, o tabuleiro, as peças soltas e o retângulo da tela; clicar ou arrastar
    /// nele leva a câmera ao ponto. Redesenha a cada 120 ms.
    /// </summary>
    public static class TableMinimap
    {
        /// <summary>Tamanho do canvas, em px dele (HTML: W = 280, H = 180).</summary>
        public const double Width = 280, Height = 180;

        /// <summary>Intervalo entre desenhos, em segundos (HTML: 120 ms).</summary>
        public const double RedrawEvery = .12;

        private const double Pad = 10;

        /// <summary>
        /// À vista? Na mesa grande (<paramref name="bigTableZoom"/>), com as mesas legíveis, no montar e antes da mesa
        /// completa (HTML: mostrar).
        /// </summary>
        public static bool Visible(bool legible, double? bigTableZoom, bool assembling, bool complete) =>
            bigTableZoom != null && legible && assembling && !complete;

        /// <summary>O mundo da mesa grande no canvas, com 10 de folga e centrado (HTML: k, ox, oy).</summary>
        public static MinimapTransform Fit(double bigTableZoom)
        {
            // HTML: ftq_limitesMundo(zl).
            const double hw = TableLayout.ScreenWidth / 2, hh = TableLayout.ScreenHeight / 2;
            double x0 = hw - hw / bigTableZoom, x1 = hw + hw / bigTableZoom, y0 = hh - hh / bigTableZoom,
                y1 = hh + hh / bigTableZoom;
            var k = math.min((Width - Pad * 2) / (x1 - x0), (Height - Pad * 2) / (y1 - y0));
            return new MinimapTransform(k, (Width - (x1 - x0) * k) / 2 - x0 * k, (Height - (y1 - y0) * k) / 2 - y0 * k);
        }

        /// <summary>
        /// A opacidade do âmbar sobre o tabuleiro: ,25 + ,5 · progresso, em centésimos; 0 sem peça encaixada (HTML:
        /// pr2 &gt; 0 e toFixed(2)).
        /// </summary>
        public static double Glow(double progress) =>
            progress > 0 ? math.floor((.25 + .5 * progress) * 100 + .5) / 100 : 0;
    }
}
