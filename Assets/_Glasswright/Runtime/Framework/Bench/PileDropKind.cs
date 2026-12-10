namespace Glasswright.Framework.Bench
{
    /// <summary>D08 · o que está sob o ponteiro no trilho de montes (HTML: alvoSob, tipo).</summary>
    public enum PileDropKind
    {
        /// <summary>Fora do trilho.</summary>
        None,

        /// <summary>Uma linha da lista, ou a grade do monte aberto (HTML: tipo "monte").</summary>
        Pile,

        /// <summary>O botão "+ Novo monte" (HTML: tipo "novo").</summary>
        New,

        /// <summary>O resto do trilho (HTML: tipo "trilho").</summary>
        Rail,
    }
}
