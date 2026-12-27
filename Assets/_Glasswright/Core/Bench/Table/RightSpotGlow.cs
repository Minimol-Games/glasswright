using System;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · o brilho de acerto: o contorno do lugar certo acende quando a única peça na mão já pode encaixar e está a
    /// menos de 1,6 vez a distância do encaixe, girada ou não (HTML: brilhoAlvo e _ftxAlvo).
    /// </summary>
    public sealed class RightSpotGlow
    {
        /// <summary>Até onde a peça acende o lugar, em distâncias do encaixe (HTML: v.perto(l2, 1.6)).</summary>
        public const double Reach = 1.6;

        /// <summary>Quanto o contorno leva para acender, em segundos (HTML: / 150).</summary>
        public const double RiseSeconds = .15;

        /// <summary>A largura do traço, em px do mundo (HTML: d6(…, 2.4)).</summary>
        public const double Width = 2.4;

        /// <summary>A cor do preenchimento e a do traço (HTML: rgba(214,170,90) e "184,128,44").</summary>
        public static readonly int3 FillRgb = new int3(214, 170, 90), StrokeRgb = new int3(184, 128, 44);

        private double _since;

        /// <summary>A peça cujo lugar brilha, ou null.</summary>
        public TablePiece Piece { get; private set; }

        /// <summary>Quanto já acendeu, de 0 a 1.</summary>
        public double Strength { get; private set; }

        public double FillAlpha => .12 * Strength;

        public double StrokeAlpha => .5 * Strength;

        /// <summary>Confere a peça na mão no instante <paramref name="time"/>, em segundos; desligado, apaga.</summary>
        public void Update(BenchTable table, bool on, double time, bool reducedMotion)
        {
            var piece = on ? Single(table) : null;
            if (piece != null && !(table.CanPlace(piece) && table.IsNear(piece, Reach))) piece = null;
            if (piece != Piece) _since = time;
            Piece = piece;
            Strength = piece == null ? 0 : reducedMotion ? 1 : Math.Min(1, (time - _since) / RiseSeconds);
        }

        // HTML: q && q.pecas.length === 1, a peça na mão sem bloco nem seleção junto.
        private static TablePiece Single(BenchTable table)
        {
            if (table?.Held == null) return null;
            foreach (var p in table.Pieces)
                if (p.Held && p != table.Held)
                    return null;
            return table.Held;
        }
    }
}
