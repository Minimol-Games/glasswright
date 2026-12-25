namespace Glasswright.Core.Counter
{
    /// <summary>As falas do Sr. Hale no balcão (HTML: TX.loja.hale; o texto é da localização).</summary>
    public enum HaleLine
    {
        /// <summary>abertura: as três falas da primeira visita.</summary>
        Welcome1,
        Welcome2,
        Welcome3,

        /// <summary>volta[0]: a lista está como ela deixou.</summary>
        BackToTheList,

        /// <summary>volta[1] e volta[2], conforme o dia.</summary>
        BackOnEvenDay,
        BackOnOddDay,

        /// <summary>ver_ferramenta: o comentário de cada uma.</summary>
        ToolCloth,
        ToolMagnifier,
        ToolShapeTrays,
        ToolColorTrays,
        ToolLocator,

        /// <summary>ver_ferramenta.ja_tem.</summary>
        ToolOwned,

        /// <summary>ver_ferramenta.no_pacote.</summary>
        ToolInPackage,

        /// <summary>ver_vidro[0] e [1].</summary>
        Glass1,
        Glass2,

        /// <summary>anotar: a ferramenta foi para o livro.</summary>
        NotedTool,

        /// <summary>anotar_vidro: a folha foi para o livro, com o total dela.</summary>
        NotedGlass,

        /// <summary>riscar.</summary>
        CrossedOut,

        /// <summary>encomenda_coberta: o livro já cobre o que falta à encomenda.</summary>
        OrderCovered,

        /// <summary>pagar_so_vidro.</summary>
        PaidGlass,

        /// <summary>pagar_so_ferramenta.</summary>
        PaidTools,

        /// <summary>pagar_os_dois.</summary>
        PaidBoth,

        /// <summary>sem_dinheiro[0] e [1]: aponta para a galeria de Bath.</summary>
        ShortTryGallery1,
        ShortTryGallery2,

        /// <summary>ac330507: sem a galeria para apontar.</summary>
        Short,
    }
}
