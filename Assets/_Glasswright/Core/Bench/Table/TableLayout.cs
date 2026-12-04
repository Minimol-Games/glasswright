using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>D13 · o espaço lógico da mesa: tela de 1920 × 1080 e o tabuleiro onde o vitral é montado.</summary>
    public static class TableLayout
    {
        /// <summary>Tela lógica da bancada, em px (HTML: canvas 1920 × 1080).</summary>
        public const double ScreenWidth = 1920, ScreenHeight = 1080;

        /// <summary>O tabuleiro: x, y, largura e altura em px da mesa (HTML: J).</summary>
        public static readonly double4 Board = new double4(560, 140, 800, 800);
    }
}
