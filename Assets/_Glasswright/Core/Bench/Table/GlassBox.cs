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

        /// <summary>A margem da linha de base do rótulo "VIDROS" até o pé da caixa (HTML: t.y + t.h − 12).</summary>
        public const double LabelBottom = 12;

        /// <summary>O corpo do rótulo (HTML: 600 22px DM Sans).</summary>
        public const double LabelFontSize = 22;

        /// <summary>A opacidade da tinta do rótulo (HTML: rgba(255, 236, 200, ,75)).</summary>
        public const double LabelInk = .75;

        /// <summary>
        /// A linha de base do rótulo da tampa, no meio da caixa, em px da mesa, já com a tampa subindo (HTML:
        /// fillText("VIDROS", t.x + t.w/2, t.y + t.h − 12) depois do translate).
        /// </summary>
        public static double2 LabelBaseline(double open)
        {
            var r = Rect;
            return new double2(r.x + r.z / 2, r.y + r.w - LabelBottom - LidLift(open));
        }

        /// <summary>A opacidade final do rótulo: a da tinta vezes a da tampa.</summary>
        public static double LabelAlpha(double open) => LabelInk * LidAlpha(open);
    }
}
