using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · a peça contra a luz (F12, do kit da Ada; HTML: contra_luz, P e I, ys e ws): segurar Espaço (R3 no
    /// gamepad) ergue a peça solta sob o ponteiro, ou a encaixada sob ele, e a mesa escurece com a peça acesa, maior,
    /// por cima; soltar a tecla desce. Com "alternar em vez de segurar" (acesso.alternar) o segundo toque desce.
    /// </summary>
    public sealed class TableCloseUp
    {
        /// <summary>O lado maior da peça erguida tem pelo menos 220 px (HTML: ws, 220 / O).</summary>
        public const double MinSide = 220;

        /// <summary>A peça erguida tem pelo menos o dobro do zoom da mesa (HTML: ws, 2 · cam.z).</summary>
        public const double MinZoomFactor = 2;

        /// <summary>O véu escuro sobre a mesa (HTML: rgba(12,9,14,.58)).</summary>
        public static readonly double4 Veil = new double4(12, 9, 14, .58);

        /// <summary>
        /// O brilho atrás da peça: gradiente radial de raio max(w, h) · ,8 com as paradas (posição, r, g, b, alfa) do
        /// HTML (ws, createRadialGradient), num quadrado de 2,4 vezes a peça.
        /// </summary>
        public static readonly (double at, double4 rgba)[] Glow =
        {
            (0, new double4(255, 246, 224, .98)), (.55, new double4(255, 238, 204, .55)), (1, new double4(255, 238, 204, 0)),
        };

        /// <summary>O raio do brilho em lados da peça e o tamanho do quadrado dele (HTML: ws, ,8 e 2,4).</summary>
        public const double GlowRadius = .8, GlowBox = 2.4;

        /// <summary>A tecla está apertada (HTML: P).</summary>
        public bool Holding { get; private set; }

        /// <summary>A peça erguida, ou null (HTML: I).</summary>
        public TablePiece Piece { get; private set; }

        /// <summary>
        /// A tecla desce (HTML: case "contra_luz"): com <paramref name="toggle"/> e já apertada, desce a peça; a tecla
        /// repetida não muda nada; senão ergue <paramref name="hover"/> se está solta, ou a peça de vidro encaixada sob
        /// <paramref name="world"/>; só na montagem (<paramref name="assembling"/>).
        /// </summary>
        public void Press(BenchTable table, TablePiece hover, double2? world, bool assembling, bool toggle)
        {
            if (Holding && toggle)
            {
                Clear();
                return;
            }
            if (Holding) return;
            Holding = true;
            var piece = hover != null && !hover.Placed ? hover : null;
            if (piece == null && world != null) piece = PlacedAt(table, world.Value);
            if (piece != null && assembling) Piece = piece;
        }

        /// <summary>A tecla sobe (HTML: ys): desce a peça, salvo com <paramref name="toggle"/>.</summary>
        public void Release(bool toggle)
        {
            if (!toggle) Clear();
        }

        /// <summary>Desce a peça e solta a tecla (fora da montagem, ao fechar a mesa).</summary>
        public void Clear()
        {
            Holding = false;
            Piece = null;
        }

        /// <summary>
        /// A escala da peça erguida, em px de tela por px da mesa: o dobro do zoom, ou o que leva o lado maior
        /// (<paramref name="side"/>, px da mesa) a 220 px (HTML: ws, Z = max(2 · cam.z, 220 / O)).
        /// </summary>
        public static double Scale(double side, double zoom) => math.max(MinZoomFactor * zoom, MinSide / side);

        /// <summary>
        /// O centro da peça erguida de <paramref name="w"/> × <paramref name="h"/> px: o ponteiro, preso para a peça
        /// ficar na tela (HTML: ws, o2(mouse, w · ,6, 1920 − w · ,6)).
        /// </summary>
        public static double2 Center(double2 pointer, double w, double h) =>
            new double2(math.clamp(pointer.x, w * .6, TableLayout.ScreenWidth - w * .6),
                math.clamp(pointer.y, h * .6, TableLayout.ScreenHeight - h * .6));

        /// <summary>
        /// O centro da etiqueta do vidro abaixo da peça erguida, para um texto de <paramref name="textWidth"/> px
        /// (HTML: ftq_etiquetaClose, y + max(w, h) · ,62 + 34, e ftq_etiqueta).
        /// </summary>
        public static double2 LabelCenter(double2 center, double w, double h, double textWidth) =>
            TableMagnifier.ClampLabel(new double2(center.x, center.y + math.max(w, h) * .62 + 34), textWidth);

        // HTML: pecaEm(x, y, Z => Z.enc && Z.tipo !== "chumbo"), a de cima.
        private static TablePiece PlacedAt(BenchTable table, double2 world)
        {
            TablePiece best = null;
            foreach (var p in table.Pieces)
                if (p.Placed && !p.IsLead && (best == null || p.Z > best.Z) && table.Contains(p, world))
                    best = p;
            return best;
        }
    }
}
