using Glasswright.Core.Windows;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>Uma linha de cota do croqui, em px do canvas (HTML: cota em GWcotasDraw).</summary>
    public readonly struct SketchLine
    {
        public SketchLine(DimensionKind kind, double2 from, double2 to)
        {
            Kind = kind;
            From = from;
            To = to;
        }

        public DimensionKind Kind { get; }
        public double2 From { get; }
        public double2 To { get; }

        /// <summary>Na coluna da direita, com o número girado.</summary>
        public bool Vertical => Kind != DimensionKind.Width && Kind != DimensionKind.Radius;
    }
}
