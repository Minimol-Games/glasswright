namespace Glasswright.Core.House
{
    /// <summary>O bloco de vidro da ficha da carta de encomenda (C11, B06). HTML: NV.vidLetter.</summary>
    public enum OrderCardGlass
    {
        /// <summary>Vidro desligado: a ficha não fala de vidro.</summary>
        None,

        /// <summary>Tem tudo na estante (carta.temTudo).</summary>
        HasEverything,

        /// <summary>Vidro necessário por família, com o que falta e o preço (carta.vidroTitulo, carta.faltaPreco).</summary>
        Needs,

        /// <summary>Modo tranquilo: o cliente manda o vidro (carta.relax).</summary>
        Relaxed,
    }
}
