namespace Glasswright.Core.Bench.Table
{
    /// <summary>D04 · os efeitos do encaixe na mesa (HTML: fx com tipo encaixe, pisca e acende).</summary>
    public enum SnapEffectKind
    {
        /// <summary>O contorno do alvo que some depois do encaixe (HTML: encaixe).</summary>
        Snap,

        /// <summary>O clarão do contato, no fim do puxão (HTML: pisca).</summary>
        Flash,

        /// <summary>A peça e as vizinhas acendem no contato (HTML: acende).</summary>
        Light,
    }
}
