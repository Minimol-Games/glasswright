using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · a lupa da mesa (F11, loja L04; HTML: w, Cs, ftq_etiquetaLupa, ftq_nomeVidro, ftq_etiqueta): com ela ligada,
    /// na montagem, um círculo de 130 px em volta do ponteiro mostra a mesa 2,5 vezes maior, com o aro de madeira, e
    /// embaixo uma etiqueta com o vidro e a cor da peça sob o ponteiro. As medidas estão em px do canvas lógico.
    /// </summary>
    public static class TableMagnifier
    {
        /// <summary>O raio do círculo da lupa (HTML: arc(x, y, 130)).</summary>
        public const double Radius = 130;

        /// <summary>O aumento (HTML: l2 = 130 / 2,5 · 2, o pedaço do canvas desenhado no círculo).</summary>
        public const double Zoom = 2.5;

        /// <summary>O aro escuro: largura 6 no raio do círculo (HTML: #3A2A20).</summary>
        public const double RimWidth = 6;

        /// <summary>O aro claro por dentro: largura 2 no raio 126 (HTML: rgba(255,236,200,.7)).</summary>
        public const double InnerRimWidth = 2, InnerRimRadius = 126;

        /// <summary>A etiqueta fica 130 + 30 px abaixo do ponteiro (HTML: ftq_etiquetaLupa, y + 130 + 30).</summary>
        public const double LabelOffset = Radius + 30;

        /// <summary>A altura da etiqueta e a folga do texto na largura (HTML: ftq_etiqueta, h = 40, w = texto + 34).</summary>
        public const double LabelHeight = 40, LabelPadding = 34;

        /// <summary>O giro da etiqueta, em radianos (HTML: rotate(−,03)).</summary>
        public const double LabelTilt = -.03;

        /// <summary>
        /// O centro da etiqueta para um texto de <paramref name="textWidth"/> px sob o ponteiro em
        /// <paramref name="pointer"/>: preso entre 12 px das bordas da tela e y entre 120 e 1040 (HTML: ftq_etiqueta).
        /// </summary>
        public static double2 LabelCenter(double2 pointer, double textWidth) =>
            ClampLabel(new double2(pointer.x, pointer.y + LabelOffset), textWidth);

        /// <summary>
        /// A etiqueta de papel com centro pedido em <paramref name="at"/>, presa a 12 px das bordas da tela pela
        /// largura (<paramref name="textWidth"/> + 34) e com y entre 120 e 1040 (HTML: ftq_etiqueta).
        /// </summary>
        public static double2 ClampLabel(double2 at, double textWidth)
        {
            var w = textWidth + LabelPadding;
            return new double2(math.clamp(at.x, w / 2 + 12, TableLayout.ScreenWidth - w / 2 - 12),
                math.clamp(at.y, 120, 1040));
        }

        /// <summary>
        /// A peça de vidro mais de cima sob o ponto <paramref name="world"/>, encaixada ou solta, fora as tiras de
        /// chumbo, as escondidas e as guardadas nos montes (HTML: pecaEm com o filtro da ftq_etiquetaLupa).
        /// </summary>
        public static TablePiece PieceUnder(BenchTable table, double2 world)
        {
            TablePiece best = null;
            foreach (var p in table.Pieces)
                if (!p.IsLead && !p.OffTable && (best == null || p.Z > best.Z) && table.Contains(p, world))
                    best = p;
            return best;
        }

        /// <summary>O tipo de vidro da etiqueta da peça, ou null no chumbo (HTML: ftq_nomeVidro, tv).</summary>
        public static string GlassOf(TablePiece piece) => piece == null || piece.IsLead ? null : piece.Shape.GlassKind;

        /// <summary>A cor da etiqueta da peça, ou null (HTML: FTQ_CORES[fam]).</summary>
        public static ColorFamily? FamilyOf(TablePiece piece) => piece == null || piece.IsLead ? null : piece.Shape.Family;
    }
}
