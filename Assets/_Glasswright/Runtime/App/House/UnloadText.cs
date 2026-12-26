namespace Glasswright.App.House
{
    /// <summary>Os textos da descarga do vidro e do vidro que falta na mesa, na ordem do campo do Inspector (C14, B06).</summary>
    internal enum UnloadText
    {
        /// <summary>A ação da charrete vista de perto (HTML: patio.descarregar).</summary>
        Unload,

        /// <summary>O título da pergunta.</summary>
        Unloaded,

        /// <summary>A legenda da descarga; {0} é a lista do vidro (HTML: patio.descarregado).</summary>
        OnTheRack,

        /// <summary>Vai à estante de vidro.</summary>
        SeeTheRack,

        /// <summary>Vai à mesa, com o vitral por montar.</summary>
        GoToTheTable,

        /// <summary>Fica no pátio, quando não há vitral por montar.</summary>
        Close,

        /// <summary>Onde está o vidro que falta: na charrete (HTML: NV.vidEstado).</summary>
        CartInTheYard,

        /// <summary>O vidro que falta chega amanhã.</summary>
        CartTomorrow,

        /// <summary>O vidro que falta está à venda.</summary>
        ForSale,

        /// <summary>A Glass Co. ainda não abriu.</summary>
        ShopClosed,
    }
}
