using System.Collections.Generic;

namespace Glasswright.Core.Windows
{
    /// <summary>
    /// A forma do vão de um vitral, em px do desenho (1 px = 1,5 mm) (HTML: Z2[v].W, H, forma e NV.geo).
    /// </summary>
    public readonly struct WindowShape
    {
        public WindowShape(int width, int height, string shape, double springY)
        {
            Width = width;
            Height = height;
            Shape = shape;
            SpringY = springY;
        }

        /// <summary>Largura do desenho (Z2.W).</summary>
        public int Width { get; }

        /// <summary>Altura do desenho (Z2.H).</summary>
        public int Height { get; }

        /// <summary>A forma (Z2.forma: retangular, arco, lanceta, oculo, rosacea, meia_lua…).</summary>
        public string Shape { get; }

        /// <summary>Onde a pedra deixa de ser reta, a nascente, contada de cima (NV.geo ys); 0 fora dos arcos.</summary>
        public double SpringY { get; }

        /// <summary>
        /// Monta a forma a partir da silhueta (pontos x, y do desenho): a nascente é o menor y dos pontos na borda
        /// esquerda (x &lt; 0,01), só nas formas de arco (HTML: NV.geo).
        /// </summary>
        public static WindowShape FromSilhouette(int width, int height, string shape, IEnumerable<(double X, double Y)> silhouette)
        {
            double ys = 0;
            if (IsArchShape(shape))
            {
                var m = 1e9;
                foreach (var (x, y) in silhouette)
                    if (x < 0.01 && y < m) m = y;
                ys = m < 1e9 ? m : 0;
            }
            return new WindowShape(width, height, shape, ys);
        }

        private static bool IsArchShape(string shape) =>
            shape != null && (shape.Contains("arco") || shape.Contains("lanceta"));
    }
}
