namespace Glasswright.Core.House
{
    /// <summary>A legenda depois de guardar o item da mesa do correio. HTML: o msg do tap de "Ler e guardar" (n.done1).</summary>
    public enum MailKeptMessage
    {
        /// <summary>Sem mensagem (o maço, por enquanto).</summary>
        None,

        /// <summary>"A carta da Ada foi para o caderno." (GWt fd05aef8).</summary>
        AdaInTheNotebook,

        /// <summary>Encomenda da cidade aceita: o primeiro passo é medir a janela (GWf 7a13a12f, o primeiro nome).</summary>
        OrderAccepted,

        /// <summary>Encomenda por carta aceita: a planta traz as medidas (GWf 25f50fdc, a cidade).</summary>
        OrderAcceptedByPost,

        /// <summary>Guardada no quadro, há vidro: espera a vez (GWt 9829b172).</summary>
        OrderGuarded,

        /// <summary>Guardada no quadro sem vidro: falta a lista, e a Glass Co. fica no mapa (b84873f1 + fe19a097).</summary>
        OrderGuardedShortOfGlass,

        /// <summary>"A carta foi para o caderno." (GWt 46b8a02f, a falta de NV.cartaLida).</summary>
        LetterInTheNotebook,

        /// <summary>Agradecimento preso na parede de memórias (GWf dfe162bf, a cidade).</summary>
        ThanksOnTheWall,

        /// <summary>"Postal da Ada guardado no caderno, aba Cartas lidas." (GWt f15494a7).</summary>
        PostcardInTheNotebook,
    }
}
