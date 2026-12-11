using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D06 · a tinta de uma forma do canvas: uma cor ou um gradiente radial de até 3 paradas (HTML: fillStyle e
    /// strokeStyle com createRadialGradient). Struct, para a lista de formas de cada quadro não alocar.
    /// </summary>
    public readonly struct CanvasPaint
    {
        public const int MaxStops = 3;

        private readonly ArtColorStop _s0, _s1, _s2;

        private CanvasPaint(ArtColor color, bool gradient, double2 c0, double r0, double2 c1, double r1, int count,
            ArtColorStop s0, ArtColorStop s1, ArtColorStop s2)
        {
            Color = color;
            IsGradient = gradient;
            Center0 = c0;
            Radius0 = r0;
            Center1 = c1;
            Radius1 = r1;
            StopCount = count;
            _s0 = s0;
            _s1 = s1;
            _s2 = s2;
        }

        /// <summary>Uma cor só.</summary>
        public static CanvasPaint Solid(ArtColor color) =>
            new CanvasPaint(color, false, default, 0, default, 0, 0, default, default, default);

        /// <summary>Gradiente radial de duas paradas (HTML: createRadialGradient + addColorStop).</summary>
        public static CanvasPaint Radial(double2 c0, double r0, double2 c1, double r1, ArtColorStop s0,
            ArtColorStop s1) =>
            new CanvasPaint(default, true, c0, r0, c1, r1, 2, s0, s1, default);

        /// <summary>Gradiente radial de três paradas.</summary>
        public static CanvasPaint Radial(double2 c0, double r0, double2 c1, double r1, ArtColorStop s0,
            ArtColorStop s1, ArtColorStop s2) =>
            new CanvasPaint(default, true, c0, r0, c1, r1, 3, s0, s1, s2);

        public bool IsGradient { get; }

        /// <summary>A cor, sem gradiente.</summary>
        public ArtColor Color { get; }

        public double2 Center0 { get; }

        public double Radius0 { get; }

        public double2 Center1 { get; }

        public double Radius1 { get; }

        public int StopCount { get; }

        /// <summary>A parada <paramref name="i"/> do gradiente.</summary>
        public ArtColorStop Stop(int i) => i == 0 ? _s0 : i == 1 ? _s1 : _s2;
    }
}
