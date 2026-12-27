using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · a mesa completa (HTML: desenhar com completo): o vitral inteiro aparece por cima das camadas com
    /// K2(tCompleto / ,6), de uma vez no movimento reduzido, e, com a mesa acesa, o florescer (o vitral desfocado e
    /// saturado) soma em screen com min(,42, ,42·acesa), acesa = tCompleto / ,6.
    /// </summary>
    public static class TableCompletion
    {
        /// <summary>Quanto o vitral leva para aparecer inteiro (HTML: o2(tCompleto / ,6)).</summary>
        public const double Duration = .6;

        /// <summary>Teto do alfa do florescer (HTML: Math.min(,42, ,42·acesa)).</summary>
        public const double MaxBloom = .42;

        /// <summary>Escala do florescer em relação à mesa (HTML: _florescer, a = ,22).</summary>
        public const double BloomScale = .22;

        /// <summary>Margem do florescer em volta do vitral, em px da mesa (HTML: _florescer, o = 60).</summary>
        public const double BloomPad = 60;

        /// <summary>Desfoque do florescer, em px da textura reduzida (HTML: blur(7px)).</summary>
        public const double BloomBlur = 7;

        /// <summary>Saturação do florescer (HTML: saturate(1,4)).</summary>
        public const double BloomSaturation = 1.4;

        /// <summary>
        /// O acender da mesa completa com o relógio <paramref name="time"/> (s desde a última peça; negativo é
        /// incompleta): tCompleto / ,6 entre 0 e 1 (HTML: acesa).
        /// </summary>
        public static double Glow(double time) => time < 0 ? 0 : math.saturate(time / Duration);

        /// <summary>
        /// O alfa do vitral inteiro por cima das camadas (HTML: K2(o2(tCompleto / ,6)), 1 no movimento reduzido); 0 com a
        /// mesa incompleta.
        /// </summary>
        public static double ArtAlpha(double time, bool reducedMotion) =>
            time < 0 ? 0 : reducedMotion ? 1 : GlassBox.Ease(math.saturate(time / Duration));

        /// <summary>
        /// O alfa do florescer com o acender <paramref name="glow"/> (HTML: Math.min(,42, ,42·acesa)), a ,6 no baixo
        /// consumo.
        /// </summary>
        public static double BloomAlpha(double glow, bool lowPower = false) =>
            math.min(MaxBloom, MaxBloom * glow) * (lowPower ? .6 : 1);
    }
}
