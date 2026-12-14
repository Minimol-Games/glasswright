namespace Glasswright.Core.Bench.Tools
{
    /// <summary>
    /// D08 · uma linha do Estojo (HTML: gw103_estojo, uma por f2.ferramentas): a ficha F01–F12 e de onde ela vem.
    /// </summary>
    public readonly struct KitRow
    {
        public KitRow(string id, string storeId, ToolStoreStatus status, int price)
        {
            Id = id;
            StoreId = storeId;
            Status = status;
            Price = price;
        }

        /// <summary>A ficha, F01–F12 (HTML: f2.ferramentas[].id).</summary>
        public string Id { get; }

        /// <summary>A ferramenta da Glass Co. (L01–L04), ou null se é do estojo da Ada.</summary>
        public string StoreId { get; }

        /// <summary>Só nas da Glass Co.: já é sua, chega amanhã ou falta comprar.</summary>
        public ToolStoreStatus Status { get; }

        /// <summary>Só nas da Glass Co. que faltam: o preço em xelins.</summary>
        public int Price { get; }

        /// <summary>Do estojo da Ada (HTML: "Estojo da Ada").</summary>
        public bool FromKit => StoreId == null;

        /// <summary>Da Glass Co. e ainda não é sua: a linha fica na cor da loja (HTML: tr.loja).</summary>
        public bool InStore => StoreId != null && Status != ToolStoreStatus.Owned;
    }
}
