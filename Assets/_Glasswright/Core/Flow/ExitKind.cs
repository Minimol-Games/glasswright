namespace Glasswright.Core.Flow
{
    /// <summary>
    /// Uma saída possível do momento (HTML: NV.saida()[].k). Sem nenhuma, o jogo está travado (soft lock) e o auto-reparo
    /// age. Fora do porte: "pedido" (pedidos da cidade desligados) e "caco" (código morto).
    /// </summary>
    public enum ExitKind
    {
        /// <summary>"fim": a demo terminou.</summary>
        End,

        /// <summary>"cur": encomenda em andamento.</summary>
        CurrentOrder,

        /// <summary>"correio": há carta no correio.</summary>
        Mail,

        /// <summary>"guardada": aceitar a carta guardada (já há vidro).</summary>
        GuardedLetter,

        /// <summary>"galeria": montar, embalar ou despachar a prancha da galeria.</summary>
        Gallery,

        /// <summary>"descarregar": a charrete trouxe o vidro da carta guardada.</summary>
        UnloadCart,

        /// <summary>"dia": fechar o dia (o vidro chega amanhã, ou a virada traz algo).</summary>
        CloseDay,

        /// <summary>"comprar": comprar o vidro que falta.</summary>
        BuyGlass,

        /// <summary>"pasta": ganhar xelins na pasta da galeria.</summary>
        GalleryFolder,
    }
}
