namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>D13 · os efeitos desenhados a partir do sprite de uma peça de vidro (<see cref="PieceEffectLayout"/>).</summary>
    public enum PieceEffect
    {
        /// <summary>Sombra da peça erguida, desfocada e tingida (HTML: ct, cvSombra).</summary>
        LiftShadow,

        /// <summary>Sombra da peça solta na mesa, em meia resolução (HTML: gwSombraC).</summary>
        LooseShadow,

        /// <summary>Silhueta escura da peça solta, empilhada para dar espessura (HTML: gwSilueta).</summary>
        Thickness,

        /// <summary>Luz colorida que a peça erguida joga na mesa, desfocada e saturada (HTML: lt, cvCor).</summary>
        Glow,

        /// <summary>Relevo da peça solta: gradiente de luz e fio claro na borda de cima (HTML: Hc, cvSolta).</summary>
        Relief,
    }
}
