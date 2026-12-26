using Glasswright.Core.Bench.Table;

namespace Glasswright.Core.State
{
    /// <summary>D08 · um monte do trilho guardado, com a base do nome aberta em campos (HTML: serializar, montes[i]).</summary>
    public sealed class SavedPile
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Swatch { get; set; }
        public int Pattern { get; set; }
        public bool Auto { get; set; }

        /// <summary>O tapete na mesa, ou null (HTML: tapete).</summary>
        public SavedRect Mat { get; set; }

        public PileBaseKind Kind { get; set; }
        public int Number { get; set; }
        public string Color { get; set; }
        public string Tag { get; set; }
        public string Size { get; set; }
        public PileShade Shade { get; set; }
        public bool WithColor { get; set; }
    }
}
