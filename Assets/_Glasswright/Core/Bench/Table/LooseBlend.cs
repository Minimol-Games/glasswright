namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · como a luz colorida da peça erguida se mistura com a mesa (HTML: globalCompositeOperation "multiply" dentro
    /// do tabuleiro, "screen" fora). Os outros passos usam <see cref="LooseDraw.Additive"/>.
    /// </summary>
    public enum LooseBlend
    {
        /// <summary>Source-over, ou somado com <see cref="LooseDraw.Additive"/>.</summary>
        Normal,

        /// <summary>Multiplica o que está embaixo (HTML: multiply).</summary>
        Multiply,

        /// <summary>Clareia o que está embaixo (HTML: screen).</summary>
        Screen,
    }
}
