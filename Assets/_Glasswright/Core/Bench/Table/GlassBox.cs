using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · a caixa de vidros do corte de estrutura (HTML: v5, _desenharCaixaVidros): onde ela fica, quanto tempo o
    /// brilho da rede e a abertura levam, e como a tampa some e sobe enquanto ela abre.
    /// </summary>
    public static class GlassBox
    {
        /// <summary>A caixa: x, y, largura, altura em px da mesa (HTML: v5).</summary>
        public static double4 Rect => TableScatter.GlassBox;

        /// <summary>Duração do brilho que corre a rede de chumbo depois que ela fecha (HTML: redeBrilho += dt / 1,5).</summary>
        public const double ShineDuration = 1.5;

        /// <summary>Duração da abertura da caixa (HTML: caixaAberta = o2(_abrirCaixa / ,6)).</summary>
        public const double OpenDuration = .6;

        /// <summary>Quanto a tampa sobe aberta, em px da mesa (HTML: translate(0, −K2(r)·40)).</summary>
        public const double LidRise = 40;

        /// <summary>HTML: K2, cúbica que acelera e desacelera.</summary>
        public static double Ease(double t) => t < .5 ? 4 * t * t * t : 1 - math.pow(-2 * t + 2, 3) / 2;

        /// <summary>A opacidade da tampa com a caixa aberta em <paramref name="open"/> (HTML: globalAlpha = 1 − K2(r)).</summary>
        public static double LidAlpha(double open) => 1 - Ease(open);

        /// <summary>Quanto a tampa subiu, em px da mesa (HTML: K2(r)·40).</summary>
        public static double LidLift(double open) => Ease(open) * LidRise;
    }
}
