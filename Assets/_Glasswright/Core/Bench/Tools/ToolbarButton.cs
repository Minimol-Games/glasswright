namespace Glasswright.Core.Bench.Tools
{
    /// <summary>
    /// D08 · um botão da barra da mesa: a ferramenta e, se ela ainda é da loja, a tranca com o preço ou a chegada
    /// amanhã (HTML: R1 e gw103_barraExtra, .gw103-tranc).
    /// </summary>
    public readonly struct ToolbarButton
    {
        public ToolbarButton(BenchTool tool, bool locked = false, ToolStoreStatus status = ToolStoreStatus.Owned,
            int price = 0)
        {
            Tool = tool;
            Locked = locked;
            Status = status;
            Price = price;
        }

        public BenchTool Tool { get; }

        /// <summary>Trancado: fica à vista, esmaecido, e o clique só mostra a dica da loja.</summary>
        public bool Locked { get; }

        /// <summary>Na tranca: falta comprar ou chega amanhã.</summary>
        public ToolStoreStatus Status { get; }

        /// <summary>Na tranca: o preço na Glass Co., em xelins.</summary>
        public int Price { get; }

        public override string ToString() => Locked ? $"{Tool} (trancada, {Status}, {Price})" : Tool.ToString();
    }
}
