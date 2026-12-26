namespace Glasswright.Core.House
{
    /// <summary>E05 · onde está uma ferramenta da prateleira (HTML: stt).</summary>
    public enum ToolShelfState
    {
        /// <summary>Na prateleira.</summary>
        Owned,

        /// <summary>Chegou no pacote e ainda não foi olhada.</summary>
        New,

        /// <summary>Paga, ainda no pacote.</summary>
        OnTheWay,
    }
}
