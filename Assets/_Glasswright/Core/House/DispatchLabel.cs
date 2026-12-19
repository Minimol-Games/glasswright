namespace Glasswright.Core.House
{
    /// <summary>
    /// Uma etiqueta do muro dos despachos (C03; HTML: NV.muroLista): um caixote que saiu da oficina, para uma encomenda
    /// entregue ou para uma venda à galeria de Bath.
    /// </summary>
    public readonly struct DispatchLabel
    {
        public DispatchLabel(string orderId, string stainedGlass, int day)
        {
            OrderId = orderId;
            StainedGlass = stainedGlass;
            Day = day;
        }

        /// <summary>A encomenda entregue; null numa venda a Bath (o lugar é a Galeria Pembroke).</summary>
        public string OrderId { get; }

        /// <summary>O vitral vendido a Bath (a 1ª parte da chave de f.s.galJa); null numa encomenda.</summary>
        public string StainedGlass { get; }

        /// <summary>O dia do despacho; 0 quando não se sabe (a etiqueta fica sem data).</summary>
        public int Day { get; }
    }
}
