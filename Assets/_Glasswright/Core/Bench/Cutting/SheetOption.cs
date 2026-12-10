namespace Glasswright.Core.Bench.Cutting
{
    /// <summary>
    /// D02 · uma folha da estante da mesa de corte (HTML: GW10_OPC): o vidro que ela dá às regiões e o desvio de matiz,
    /// saturação e luz que ela aplica à cor do desenho.
    /// </summary>
    public sealed class SheetOption
    {
        public SheetOption(string id, string glass, double hueShift, double saturationScale, double lightnessShift)
        {
            Id = id;
            Glass = glass;
            HueShift = hueShift;
            SaturationScale = saturationScale;
            LightnessShift = lightnessShift;
        }

        /// <summary>Id do HTML: catedral, opalescente, martelado.</summary>
        public string Id { get; }

        /// <summary>O tipo de vidro que a folha dá às regiões (HTML: vidro); null mantém o do desenho.</summary>
        public string Glass { get; }

        /// <summary>Desvio do matiz, em graus (HTML: dh).</summary>
        public double HueShift { get; }

        /// <summary>Fator da saturação (HTML: ds).</summary>
        public double SaturationScale { get; }

        /// <summary>Desvio da luz, de 0 a 1 (HTML: dl).</summary>
        public double LightnessShift { get; }
    }
}
