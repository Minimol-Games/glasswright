using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D10 · o que a mão do gesto aponta neste quadro (HTML: o.peca(), o.pts()): a peça (o centro em px da mesa, a caixa
    /// no desenho, a escala vista e a escala da mesa) no limpar e no girar, ou os pontos do caminho no soldar. O varrer
    /// usa a área fixa da bandeja (<see cref="TableGestureHand.SweepArea"/>).
    /// </summary>
    public readonly struct GestureTarget
    {
        private GestureTarget(bool hasPiece, double2 position, double4 box, double scale, double boardScale,
            IReadOnlyList<double2> points)
        {
            HasPiece = hasPiece;
            Position = position;
            Box = box;
            Scale = scale;
            BoardScale = boardScale;
            Points = points;
        }

        /// <summary>A peça em <paramref name="position"/>, com a caixa <paramref name="box"/> (x, y, largura, altura em px
        /// do desenho; HTML: bb), a escala vista <paramref name="scale"/> (escalaVis) e a da mesa (s).</summary>
        public static GestureTarget Piece(double2 position, double4 box, double scale, double boardScale) =>
            new GestureTarget(true, position, box, scale, boardScale, null);

        /// <summary>Os pontos do caminho do soldar, em px da mesa (HTML: r2.pts).</summary>
        public static GestureTarget Path(IReadOnlyList<double2> points) =>
            new GestureTarget(false, default, default, 1, 1, points);

        public bool HasPiece { get; }
        public double2 Position { get; }
        public double4 Box { get; }
        public double Scale { get; }
        public double BoardScale { get; }
        public IReadOnlyList<double2> Points { get; }
    }
}
