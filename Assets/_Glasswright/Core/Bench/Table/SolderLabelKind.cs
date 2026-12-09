namespace Glasswright.Core.Bench.Table
{
    /// <summary>D06 · qual rótulo de texto da solda (HTML: desenhar e _gwMedidor do GWSoldaInstall).</summary>
    public enum SolderLabelKind
    {
        /// <summary>A contagem das chaves fechadas, acima do tabuleiro (HTML: "Pontos k de n").</summary>
        Points,

        /// <summary>A dica do medidor, abaixo (ou acima) da junta (HTML: "segure", "solte agora"…).</summary>
        Meter,

        /// <summary>O chip de uma nota ou de um aviso, que sobe da junta (HTML: _gwChips).</summary>
        Chip,
    }
}
