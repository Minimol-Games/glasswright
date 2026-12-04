using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>D04 · onde o empacotador pôs uma peça (HTML: _empacotar, { p, x, y }).</summary>
    public readonly struct PackedPiece
    {
        public PackedPiece(TablePiece piece, double2 position)
        {
            Piece = piece;
            Position = position;
        }

        public TablePiece Piece { get; }

        /// <summary>Centro da peça em px da mesa.</summary>
        public double2 Position { get; }
    }
}
