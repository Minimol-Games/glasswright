using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>Um traço de pintura (grisalha) sobre o vidro do desenho. HTML: Z2[id].pintura[i] = { w, pts }.</summary>
    public sealed class PaintStroke
    {
        public PaintStroke(double width, double2[] points)
        {
            Width = width;
            Points = points;
        }

        /// <summary>Espessura do traço, em px do desenho (HTML: w).</summary>
        public double Width { get; }

        /// <summary>Pontos da polilinha, em px do desenho (HTML: pts).</summary>
        public double2[] Points { get; }
    }
}
