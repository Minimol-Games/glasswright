namespace Glasswright.Core.House
{
    /// <summary>
    /// Uma coisa a caminho que ainda não chegou (HTML: NV.aCaminho, só o que não tem chegou). <see cref="Day"/> é o dia
    /// de chegada do disco, ou do vale quando o dia seguinte é pulado (0 = amanhã).
    /// </summary>
    public readonly struct ArrivingItem
    {
        public ArrivingItem(ArrivingKind kind, int day = 0, string orderId = null, bool gallery = false)
        {
            Kind = kind;
            Day = day;
            OrderId = orderId;
            Gallery = gallery;
        }

        public ArrivingKind Kind { get; }
        public int Day { get; }

        /// <summary>A encomenda do vale (o nome do cliente).</summary>
        public string OrderId { get; }

        /// <summary>O vale é da Galeria Pembroke (venda em Bath).</summary>
        public bool Gallery { get; }
    }
}
