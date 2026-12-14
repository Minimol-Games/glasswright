namespace Glasswright.Core.Bench.Tools
{
    /// <summary>D08 · uma ferramenta da barra da mesa, na ordem da barra (HTML: R1, data-acao).</summary>
    public enum BenchTool
    {
        /// <summary>Ver só: borda, e no segundo clique os cantos (HTML: borda).</summary>
        Border,

        /// <summary>O desenho de referência (HTML: referencia).</summary>
        Reference,

        /// <summary>Espalhar as soltas (HTML: espalhar).</summary>
        Spread,

        /// <summary>Juntar as soltas (HTML: juntar).</summary>
        Gather,

        /// <summary>Ver só: chumbo (HTML: chumbo).</summary>
        Lead,

        /// <summary>Os montes (HTML: bandejas).</summary>
        Piles,

        /// <summary>O localizador, L03 (HTML: localizador).</summary>
        Locator,

        /// <summary>A lupa, L04 (HTML: lupa).</summary>
        Magnifier,

        /// <summary>O pano da limpeza (HTML: pano).</summary>
        Cloth,
    }
}
