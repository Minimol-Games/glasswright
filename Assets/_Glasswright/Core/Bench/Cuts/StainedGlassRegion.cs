using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>Uma região de cor do desenho (HTML: Z2[id].regioes[i]).</summary>
    public sealed class StainedGlassRegion
    {
        public StainedGlassRegion(double2[] points, string color, string glass, string tag)
        {
            Points = points;
            Color = color;
            Glass = glass;
            Tag = tag;
        }

        public double2[] Points { get; }

        /// <summary>Cor em hex, como no HTML (#RRGGBB).</summary>
        public string Color { get; }

        /// <summary>Tipo de vidro: catedral, opalescente, martelado, pintado, joia…</summary>
        public string Glass { get; }

        /// <summary>Etiqueta do desenho (borda, raio, folha, fundo…).</summary>
        public string Tag { get; }
    }
}
