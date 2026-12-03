namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · cor do canvas, como o <c>rgba(r,g,b,a)</c> do HTML: canais em bytes sRGB (0–255) e alfa de 0 a 1, sem
    /// pré-multiplicação.
    /// </summary>
    public readonly struct ArtColor
    {
        public ArtColor(double r, double g, double b, double a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public double R { get; }

        public double G { get; }

        public double B { get; }

        public double A { get; }

        public static ArtColor Rgba(double r, double g, double b, double a) => new ArtColor(r, g, b, a);

        public override string ToString() => $"rgba({R},{G},{B},{A})";
    }
}
