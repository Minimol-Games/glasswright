using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C01 · as seis miniaturas do peitoril do janelão, que viram, uma a uma, os vitrais entregues.
    /// HTML: ge.sillRefresh (CASA-03).
    /// </summary>
    public static class SillMini
    {
        public const int Count = 6;

        // HTML: cw = 140, ch = 180 (0,28 × 0,36 m) e a folga de 12 px que sobra em volta da arte.
        private const double CanvasWidth = 140, CanvasHeight = 180, Margin = 12;

        /// <summary>As encomendas entregues, na ordem da história, até encher o peitoril.</summary>
        public static List<string> Delivered(GameState s, IGameContent c)
        {
            var delivered = new List<string>(Count);
            foreach (var id in c.OrderSequence)
                if (delivered.Count < Count && s.Orders[id] == OrderStage.Delivered) delivered.Add(id);
            return delivered;
        }

        /// <summary>A parte da miniatura que a arte ocupa, centrada, sem mudar a proporção (de 0 a 1 em cada eixo).</summary>
        public static double2 Fit(double artWidth, double artHeight)
        {
            var scale = math.min((CanvasWidth - Margin) / artWidth, (CanvasHeight - Margin) / artHeight);
            return new double2(artWidth * scale / CanvasWidth, artHeight * scale / CanvasHeight);
        }
    }
}
