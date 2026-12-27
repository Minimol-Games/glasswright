namespace Glasswright.App.House
{
    /// <summary>B18 · os textos do fim da demo, na ordem do campo do Inspector.</summary>
    internal enum EndingText
    {
        /// <summary>O alto do cartão.</summary>
        PostcardHeader,

        /// <summary>De onde a Ada escreve.</summary>
        PostcardPlace,

        /// <summary>O que ela escreve.</summary>
        PostcardBody,

        /// <summary>A assinatura.</summary>
        PostcardSignature,

        /// <summary>O carimbo do correio.</summary>
        Postmark,

        /// <summary>O endereço da oficina.</summary>
        PostcardAddress,

        /// <summary>O botão do postal.</summary>
        PostcardButton,

        /// <summary>A faixa antes da cena.</summary>
        BannerTitle,

        /// <summary>O texto da faixa.</summary>
        BannerBody,

        /// <summary>O botão da faixa.</summary>
        BannerButton,

        /// <summary>O alto da cena.</summary>
        FinaleHeading,

        /// <summary>A frase da cena.</summary>
        FinalePhrase,

        /// <summary>{0} é a tecla.</summary>
        FinaleSkip,

        /// <summary>O obrigado (bancada: d01.obrigado).</summary>
        Thanks,

        /// <summary>A lista do jogo completo (GWD: completoTit).</summary>
        FullGameHeading,

        /// <summary>Um item por linha (GWD: completo).</summary>
        FullGameItems,

        /// <summary>Abre a pasta da galeria (GWD: livre).</summary>
        FreeMode,

        /// <summary>Fecha o fim (só no porte).</summary>
        Workshop,
    }
}
