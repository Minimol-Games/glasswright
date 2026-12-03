using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · onde o motivo escondido fica no vitral (HTML: L0): centro e raio em px do desenho, e se é pintado claro
    /// (sobre vidro escuro) ou escuro.
    /// </summary>
    public sealed class HiddenMotifPlacement
    {
        public HiddenMotifPlacement(HiddenMotifKind kind, double2 center, double radius, bool light)
        {
            Kind = kind;
            Center = center;
            Radius = radius;
            Light = light;
        }

        public HiddenMotifKind Kind { get; }

        public double2 Center { get; }

        public double Radius { get; }

        public bool Light { get; }
    }
}
