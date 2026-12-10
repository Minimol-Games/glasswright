namespace Glasswright.Framework.Bench
{
    /// <summary>D08 · um botão da barra da seleção (HTML: .t06-selbar).</summary>
    public enum SelectionCommand
    {
        /// <summary>"Espalhar aqui" (HTML: t06-sel-espalhar).</summary>
        SpreadHere,

        /// <summary>"Juntar aqui" (HTML: t06-sel-juntar).</summary>
        GatherHere,

        /// <summary>O ✕, "Soltar a seleção" (HTML: selecao.clear()).</summary>
        Clear,

        /// <summary>"Novo monte" com a seleção (HTML: t06-sel-novo, tecla N).</summary>
        NewPile,
    }
}
