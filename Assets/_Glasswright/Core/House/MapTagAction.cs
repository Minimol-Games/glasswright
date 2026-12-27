namespace Glasswright.Core.House
{
    /// <summary>C12 · o que há para fazer num alfinete do mapa, na etiqueta em foco (HTML: GWmv.acao).</summary>
    public enum MapTagAction
    {
        /// <summary>"voltar para casa".</summary>
        GoHome,

        /// <summary>"comprar vidro".</summary>
        BuyGlass,

        /// <summary>"fechada · abre depois da 1ª entrega".</summary>
        Closed,

        /// <summary>"ver a lembrança".</summary>
        SeeKeepsake,

        /// <summary>"medir a janela".</summary>
        MeasureWindow,

        /// <summary>"instalar o vitral".</summary>
        InstallWindow,

        /// <summary>"nada por aqui hoje".</summary>
        NothingToday,
    }
}
