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

        /// <summary>"Estender num tapete" ou "Pôr no tapete" (HTML: J1).</summary>
        ExtendMat,

        /// <summary>"Ver o tapete": a câmera vai até ele (HTML: f1).</summary>
        FocusMat,

        /// <summary>"Arrumar" as peças do tapete (HTML: H2).</summary>
        TidyMat,

        /// <summary>"Recolher" as peças do tapete (HTML: e2).</summary>
        GatherMat,

        /// <summary>"Guardar no trilho": as peças do tapete voltam ao monte (HTML: C1).</summary>
        StoreMat,

        /// <summary>"Tirar o tapete": as peças ficam na mesa (HTML: E1).</summary>
        RemoveMat,

        /// <summary>"Abrir no trilho" do menu do tapete: o trilho aparece com o monte aberto (HTML: R1(true) e Q2).</summary>
        ShowRail,

        /// <summary>"Sugerir montes…": abre o diálogo com os grupos da forma e da cor (HTML: a1, o0).</summary>
        Suggest,

        /// <summary>"Arrumar a mesa": guarda pela cor de uma vez (HTML: T2 → U2).</summary>
        Tidy,

        /// <summary>"Criar" no diálogo das sugestões: guarda os grupos marcados (HTML: U2 com as marcas do diálogo).</summary>
        CreateSuggested,

        /// <summary>D11 · o link "Desfazer" da lista (HTML: e.desfazer → d1).</summary>
        Undo,
    }
}
