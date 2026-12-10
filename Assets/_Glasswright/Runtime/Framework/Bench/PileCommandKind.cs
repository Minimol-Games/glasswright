namespace Glasswright.Framework.Bench
{
    /// <summary>D08 · um pedido do trilho de montes (HTML: os botões e o menu de dr).</summary>
    public enum PileCommandKind
    {
        /// <summary>"+ Novo monte" com a seleção (HTML: p3).</summary>
        New,

        /// <summary>"Devolver tudo": as peças do monte voltam à mesa (HTML: h1).</summary>
        Return,

        /// <summary>"Devolver todas à mesa" (HTML: F1).</summary>
        ReturnAll,

        /// <summary>"Espalhar aqui" (HTML: o1).</summary>
        Spread,

        /// <summary>"Desfazer o monte" (HTML: $3).</summary>
        Delete,

        /// <summary>Renomear, com o texto novo (HTML: r2).</summary>
        Rename,

        /// <summary>A cor da amostra, com o hex (HTML: pintar).</summary>
        Paint,

        /// <summary>"Subir no trilho" (HTML: mover1(−1)).</summary>
        MoveUp,

        /// <summary>"Descer no trilho" (HTML: mover1(1)).</summary>
        MoveDown,

        /// <summary>Um monte arrastado sobre outro (HTML: fundir).</summary>
        Merge,

        /// <summary>
        /// Uma peça da grade apertada pelo teclado: volta à mesa, com o índice dela na mesa no texto (HTML: s1, o
        /// clique sem ponteiro).
        /// </summary>
        ReturnPiece,
    }
}
