using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// Uma peça pronta para a bancada: id, geometria, dados e contorno principal. HTML: B6().pecas[i] com id e pts.
    /// </summary>
    public sealed class BenchPiece
    {
        public BenchPiece(string id, CutPiece piece, PieceTraits traits, double2[] outline)
        {
            Id = id;
            Piece = piece;
            Traits = traits;
            Outline = outline;
        }

        /// <summary>"&lt;vitral&gt;-&lt;letra do corte&gt;&lt;tamanho&gt;-&lt;índice&gt;", ex.: V01-c48-3 (HTML: id).</summary>
        public string Id { get; }

        /// <summary>Polígonos e o que o gerador sabe da peça.</summary>
        public CutPiece Piece { get; }

        /// <summary>Família, borda, vizinhas, área, forma… (HTML: qa ou Ws, e _7).</summary>
        public PieceTraits Traits { get; }

        /// <summary>O maior polígono da peça, o que a bancada desenha e testa (HTML: pts = Ya(polys)).</summary>
        public double2[] Outline { get; }
    }
}
