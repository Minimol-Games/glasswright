namespace Glasswright.Core.House
{
    /// <summary>
    /// Por que a estação ainda não faz nada e só mostra uma legenda (HTML: q_ e Mw). A apresentação escolhe o texto.
    /// </summary>
    public enum StationBlock
    {
        /// <summary>A estação segue o caminho normal.</summary>
        None = 0,

        /// <summary>Porta da loja e portão: "Nada a buscar lá fora por enquanto." (f21e1fe6).</summary>
        NothingOutside,

        /// <summary>Correspondência lida: "Sem cartas novas hoje. O carteiro volta amanhã às nove." (19d98369, com NV.fds).</summary>
        NoNewMail,

        /// <summary>Mesa sem encomenda aceita: "Nenhuma encomenda aceita ainda. …" (03885f94).</summary>
        NoOrderYet,

        /// <summary>Mesa com a janela por medir: "Falta medir a janela, na {0}. …" (0a193a2f, NV.lugar).</summary>
        MeasureFirst,

        /// <summary>Mesa depois que os painéis saíram: "Mesa livre. Os painéis já saíram daqui." (130f7dc5).</summary>
        TableFree,

        /// <summary>Estante de vidro antes da 1ª janela montada: "Abre depois da primeira janela entregue." (6a7e512f).</summary>
        RackBeforeFirstWindow,

        /// <summary>Caixote na charrete: "O caixote está na carroça. A instalação é na {0}: …" (9a65dfef, NV.lugar).</summary>
        CrateOnCart,

        /// <summary>Caixote depois da entrega: "Caixote vazio. A encomenda foi entregue." (dec5332a).</summary>
        CrateEmptyDelivered,

        /// <summary>Caixote antes dos painéis: "Caixote vazio. Os painéis vêm para cá depois de montados na mesa." (b74bd37b).</summary>
        CrateEmptyBeforeBuilt,

        /// <summary>Mesa medida sem o vidro da encomenda: "Falta {0} na estante. {1}" (e98c0732, NV.vidMesaMsg).</summary>
        GlassMissing,
    }
}
