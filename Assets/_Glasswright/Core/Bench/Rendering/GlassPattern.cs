namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>As texturas de padrão do vidro, desenhadas uma vez pelo HTML e repetidas dentro das regiões.</summary>
    public enum GlassPattern
    {
        /// <summary>Nuvens do opalescente (HTML: bi).</summary>
        OpalescentClouds,

        /// <summary>Estrias leitosas do opalescente (HTML: zi).</summary>
        OpalescentStreaks,

        /// <summary>Covinhas do martelado (HTML: xi).</summary>
        Hammered,

        /// <summary>Hachura do pintado (HTML: vi), sem deslocamento.</summary>
        PaintedHatch,

        /// <summary>Ondas e bolhas da catedral (HTML: Ai).</summary>
        Cathedral,

        /// <summary>Ruído da luz suave, aplicado em soft-light em todos os tipos (HTML: yi).</summary>
        SoftLight,
    }
}
