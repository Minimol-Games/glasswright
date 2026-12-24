namespace Glasswright.Core.Windows
{
    /// <summary>Uma cota do vão da janela (HTML: NV.cotas, k).</summary>
    public enum DimensionKind
    {
        /// <summary>Largura, corda ou diâmetro deitado (w).</summary>
        Width,

        /// <summary>Altura ou diâmetro em pé (h).</summary>
        Height,

        /// <summary>Altura até a nascente do arco (n).</summary>
        Spring,

        /// <summary>Flecha: da nascente ao vértice (f).</summary>
        Rise,

        /// <summary>Raio do arco da ogiva (r).</summary>
        Radius,
    }
}
