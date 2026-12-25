namespace Glasswright.UI.Paper
{
    /// <summary>Uma cor na lista de vidro do caderno (HTML: tr de vidro()).</summary>
    public readonly struct NotebookGlassRow
    {
        public NotebookGlassRow(bool settled, string name, string amount, string status)
        {
            Settled = settled;
            Name = name;
            Amount = amount;
            Status = status;
        }

        /// <summary>Não falta comprar: leva o visto verde.</summary>
        public bool Settled { get; }

        public string Name { get; }
        public string Amount { get; }
        public string Status { get; }
    }
}
