using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cutting
{
    /// <summary>D02 · uma aresta do contorno de um molde, em px do desenho (HTML: gw10_bordas, [s, t]).</summary>
    public readonly struct CutEdge
    {
        public CutEdge(double2 from, double2 to)
        {
            From = from;
            To = to;
        }

        public double2 From { get; }
        public double2 To { get; }

        /// <summary>O comprimento da aresta.</summary>
        public double Length => math.distance(From, To);
    }
}
