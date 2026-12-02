namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>Forma de uma peça, para os montes por forma. HTML: _7 (pequenas, alongadas, largas).</summary>
    public enum PieceShape
    {
        /// <summary>Área abaixo de 60% da mediana (HTML: pequenas).</summary>
        Small,

        /// <summary>Eixo maior mais de 1,8 vez o menor, pelo espalhamento dos vértices (HTML: alongadas).</summary>
        Elongated,

        /// <summary>As outras (HTML: largas).</summary>
        Wide,
    }
}
