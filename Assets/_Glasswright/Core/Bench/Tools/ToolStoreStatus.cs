namespace Glasswright.Core.Bench.Tools
{
    /// <summary>D08 · a ferramenta da Glass Co. para o jogador (HTML: ferrSt).</summary>
    public enum ToolStoreStatus
    {
        /// <summary>Ainda não comprada (HTML: "miss").</summary>
        Missing,

        /// <summary>Paga, no pacote do correio de amanhã (HTML: "way").</summary>
        Arriving,

        /// <summary>Já é sua (HTML: "tem").</summary>
        Owned,
    }
}
