namespace Glasswright.Core.Bench.Table
{
    /// <summary>D13 · o que um passo do desenho de uma peça solta pinta (HTML: _desenharPeca).</summary>
    public enum LooseSprite
    {
        /// <summary>A sombra da peça solta (HTML: gwSombraC, em gwRelPeca).</summary>
        Shadow,

        /// <summary>Uma camada da espessura (HTML: gwSilueta, em gwRelPeca).</summary>
        Thickness,

        /// <summary>A peça com o relevo (HTML: Hc, cvSolta).</summary>
        Relief,

        /// <summary>O verso da peça virada (HTML: f9, cvVerso).</summary>
        Back,

        /// <summary>A faixa do brilho, somada (HTML: gwBrilho).</summary>
        Specular,

        /// <summary>O sprite da tira de chumbo do corte de estrutura (HTML: a6 com tipo "chumbo").</summary>
        Lead,

        /// <summary>
        /// D03 · a peça sem relevo, sombra nem espessura, como fica quando está maior na bandeja de limpeza (HTML:
        /// drawImage(l), com escalaVis &gt; 1,01).
        /// </summary>
        Front,
        /// <summary>D04 · a sombra da peça erguida na mão (HTML: ct, cvSombra).</summary>
        LiftShadow,

        /// <summary>
        /// D04 · a luz colorida que a peça erguida joga na mesa, desfocada e saturada (HTML: lt, cvCor), com
        /// <see cref="LooseDraw.Blend"/>.
        /// </summary>
        Glow,

        /// <summary>D03 · a sujeira da peça por cima dela (HTML: e0.desenharOverlay).</summary>
        Dirt,

        /// <summary>D03 · a peça recém-limpa acesa, somada (HTML: limpaBrilho).</summary>
        CleanGlow,
    }
}
