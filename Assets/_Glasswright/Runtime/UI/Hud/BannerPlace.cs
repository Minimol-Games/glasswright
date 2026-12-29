namespace Glasswright.UI.Hud
{
    /// <summary>Onde o banner da casa aparece (HTML: Oe.banner, os dois últimos parâmetros).</summary>
    public enum BannerPlace
    {
        /// <summary>A faixa do correio, com a borda de cima a 66% da tela.</summary>
        Strip,

        /// <summary>A faixa do fim da demo, a 72%.</summary>
        LowStrip,

        /// <summary>O cartão ao lado da janela, na instalação ("sideL").</summary>
        WindowCard,

        /// <summary>O cartão na borda direita, no despacho ("side").</summary>
        YardCard,
    }
}
