namespace Glasswright.UI.Paper
{
    /// <summary>Uma linha da lista do caderno (sem preço) ou do livro de pedidos (E02; HTML: .ln e #bookp tr).</summary>
    public sealed class GlassCoRow
    {
        public GlassCoRow(string name, string amount, string price = null, bool on = false, bool done = false, int rackIndex = -1)
        {
            Name = name;
            Amount = amount;
            Price = price;
            On = on;
            Done = done;
            RackIndex = rackIndex;
        }

        public string Name { get; }

        public string Amount { get; }

        public string Price { get; }

        /// <summary>A linha em foco, ou a da cor que está na bandeja.</summary>
        public bool On { get; }

        /// <summary>Riscada: já não falta.</summary>
        public bool Done { get; }

        /// <summary>A folha que o clique põe na bandeja; −1 no livro.</summary>
        public int RackIndex { get; }
    }
}
