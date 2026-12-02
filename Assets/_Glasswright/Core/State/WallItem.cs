namespace Glasswright.Core.State
{
    /// <summary>Item da parede de memórias (HTML: de.wall: { t: "foto" | "carta", eid }).</summary>
    public sealed class WallItem
    {
        /// <summary>Foto (encomenda presencial) ou carta (encomenda por carta).</summary>
        public bool IsPhoto { get; set; }

        public string OrderId { get; set; }
    }
}
