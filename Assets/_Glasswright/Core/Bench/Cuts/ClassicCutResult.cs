using System.Collections.Generic;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>Resultado do corte clássico: a grade escolhida e as peças (HTML: qs → { info.grade, pecas }).</summary>
    public sealed class ClassicCutResult
    {
        public ClassicCutResult(int columns, int rows, IReadOnlyList<CutPiece> pieces)
        {
            Columns = columns;
            Rows = rows;
            Pieces = pieces;
        }

        public int Columns { get; }
        public int Rows { get; }
        public IReadOnlyList<CutPiece> Pieces { get; }
    }
}
