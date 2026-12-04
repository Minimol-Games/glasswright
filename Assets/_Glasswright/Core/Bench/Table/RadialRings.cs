using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · os anéis do corte radial na mesa: no fundo, o contorno das peças de cada anel que não é o ativo (HTML:
    /// _desenharFundo, rgba(90,70,50,,28), 1 px); depois das camadas, o anel ativo preenchido e contornado em dourado,
    /// pulsando (HTML: desenhar, rgba(255,214,120,,1 + ,08·m) e rgba(214,150,40,,55 + ,25·m), 2,5 px).
    /// </summary>
    public static class RadialRings
    {
        /// <summary>Largura do contorno dos anéis fora do ativo, em px da mesa.</summary>
        public const double OutlineWidth = 1;

        /// <summary>Alfa do contorno dos anéis fora do ativo.</summary>
        public const double OutlineAlpha = .28;

        /// <summary>Largura do contorno do anel ativo, em px da mesa.</summary>
        public const double ActiveWidth = 2.5;

        private const double PulseSpeed = 2.2;

        /// <summary>O pulso m do anel ativo no tempo <paramref name="time"/> (s): ,5 no movimento reduzido, senão ,5 + ,5·sen(2,2 t).</summary>
        public static double Pulse(double time, bool reducedMotion) =>
            reducedMotion ? .5 : .5 + .5 * math.sin(time * PulseSpeed);

        /// <summary>Alfa do preenchimento do anel ativo com o pulso <paramref name="pulse"/>.</summary>
        public static double FillAlpha(double pulse) => .1 + .08 * pulse;

        /// <summary>Alfa do contorno do anel ativo com o pulso <paramref name="pulse"/>.</summary>
        public static double StrokeAlpha(double pulse) => .55 + .25 * pulse;
    }
}
