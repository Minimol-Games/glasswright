using System.Collections.Generic;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>Resultado do corte de estrutura (HTML: Qs → { info.grade_chumbo, chumbos, pecas }).</summary>
    public sealed class StructureCutResult
    {
        public StructureCutResult(int columns, int rows, IReadOnlyList<LeadPanel> panels, IReadOnlyList<CutPiece> pieces)
        {
            Columns = columns;
            Rows = rows;
            Panels = panels;
            Pieces = pieces;
        }

        /// <summary>Colunas e linhas da grade de painéis (HTML: info.grade_chumbo).</summary>
        public int Columns { get; }
        public int Rows { get; }

        /// <summary>Painéis com chumbo suficiente (≥ 10 px), linha por linha da grade (HTML: chumbos).</summary>
        public IReadOnlyList<LeadPanel> Panels { get; }

        /// <summary>As peças de vidro, as mesmas do corte de chumbo (HTML: Ja).</summary>
        public IReadOnlyList<CutPiece> Pieces { get; }
    }
}
