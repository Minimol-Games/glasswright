namespace Glasswright.Core.House
{
    /// <summary>C12 · o postal de um cliente de fora, preso no alto do mapa depois da entrega (HTML: NV.mapaOvDraw).</summary>
    public readonly struct MapPostcard
    {
        public MapPostcard(string orderId, int slot, bool bySea)
        {
            OrderId = orderId;
            Slot = slot;
            BySea = bySea;
        }

        public string OrderId { get; }

        /// <summary>O lugar no alto do mapa, de 0 a 2 (HTML: slots[k % 3]).</summary>
        public int Slot { get; }

        /// <summary>O vitral saiu de barco: a linha pontilhada vem do cais, e não da estação.</summary>
        public bool BySea { get; }
    }
}
