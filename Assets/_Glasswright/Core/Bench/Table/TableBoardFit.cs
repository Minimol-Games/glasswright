using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · o vitral no tabuleiro: o desenho cabe em 760 × 760 e fica no meio do tabuleiro (HTML: C7, s, ox, oy).
    /// Uma peça encaixada fica com o centro em <see cref="ToTable"/> do centro dela (HTML: tx, ty).
    /// </summary>
    public readonly struct TableBoardFit
    {
        public TableBoardFit(double scale, double2 origin)
        {
            Scale = scale;
            Origin = origin;
        }

        /// <summary>Px da mesa por px do desenho (HTML: s).</summary>
        public double Scale { get; }

        /// <summary>Onde fica o canto (0, 0) do desenho, em px da mesa (HTML: ox, oy).</summary>
        public double2 Origin { get; }

        /// <summary>HTML: s = min(760/W, 760/H), ox = J.x + (J.w − W·s)/2, oy = J.y + (J.h − H·s)/2.</summary>
        public static TableBoardFit For(StainedGlass glass)
        {
            var s = PieceSpriteLayout.BoardScale(glass);
            var board = TableLayout.Board;
            return new TableBoardFit(s, board.xy + (board.zw - new double2(glass.Width, glass.Height) * s) / 2);
        }

        /// <summary>Um ponto do desenho na mesa: origem + ponto · s.</summary>
        public double2 ToTable(double2 drawing) => Origin + drawing * Scale;
    }
}
