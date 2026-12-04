namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>D13 · parada de cor de um gradiente do canvas (<c>addColorStop</c>).</summary>
    public readonly struct ArtColorStop
    {
        public ArtColorStop(double offset, ArtColor color)
        {
            Offset = offset;
            Color = color;
        }

        public double Offset { get; }

        public ArtColor Color { get; }
    }
}
