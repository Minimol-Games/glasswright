using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D10 · um texto que flutua na mesa (HTML: ftx_flutua, .ftx-flutua): preso a um ponto da mesa, que vira ponto da
    /// tela quando ele aparece (HTML: mundoParaTela na hora da chamada; depois o elemento fica parado na tela), centrado
    /// nele, com um atraso, uma duração e a opacidade das chaves do CSS. O texto não sobe nem cresce: a subida
    /// (--ftx-sobe) e a escala de ,92 são Juice; fica a opacidade, nas chaves do movimento reduzido ou do normal.
    /// </summary>
    public sealed class TableMark
    {
        // HTML: ftxA_marco, s10.y − 30 e no mínimo 118; ftxA_isso, s10.y − 40.
        private const double MilestoneRise = 30, MilestoneMinY = 118, NiceRise = 40;

        internal TableMark(TableMarkText text, double2 anchor, double delay, double duration)
        {
            Text = text;
            Anchor = anchor;
            Delay = delay;
            Duration = duration;
        }

        /// <summary>O texto.</summary>
        public TableMarkText Text { get; }

        /// <summary>O ponto da mesa (px) a que o texto se prende quando aparece.</summary>
        public double2 Anchor { get; }

        /// <summary>Segundos até aparecer (HTML: o setTimeout da borda).</summary>
        public double Delay { get; }

        /// <summary>Segundos na tela (HTML: --ftx-dur).</summary>
        public double Duration { get; }

        /// <summary>Segundos desde que entrou.</summary>
        public double Age { get; internal set; }

        /// <summary>Já apareceu.</summary>
        public bool Shown => Age >= Delay;

        /// <summary>Terminou (HTML: el.remove depois de dur + 80 ms; aqui na hora em que a opacidade zera).</summary>
        public bool Over => Age >= Delay + Duration;

        /// <summary>Os marcos usam o .marco (600 30px DM Sans, ouro claro); o "Isso." é o padrão (600 40px Caveat, luz).</summary>
        public bool Milestone => Text != TableMarkText.Nice;

        /// <summary>
        /// O centro na tela da mesa a partir do ponto da âncora na tela (HTML: ftxA_marco, ftxA_isso; translate(−50%, −50%)).
        /// </summary>
        public double2 Center(double2 screenAnchor) => Milestone
            ? new double2(screenAnchor.x, math.max(MilestoneMinY, screenAnchor.y - MilestoneRise))
            : new double2(screenAnchor.x, screenAnchor.y - NiceRise);

        /// <summary>
        /// A opacidade agora (HTML: @keyframes ftx-flutua, de 0 a 1 até 12 % e de 1 a 0 a partir de 70 %; ftx-fade no
        /// movimento reduzido, a partir de 75 %). Linear em cada trecho: o cubic-bezier(.22, .9, .3, 1) é Juice.
        /// </summary>
        public double Opacity(bool reducedMotion)
        {
            if (!Shown || Over) return 0;
            var t = (Age - Delay) / Duration;
            var fadeOut = reducedMotion ? .75 : .7;
            if (t < .12) return t / .12;
            if (t < fadeOut) return 1;
            return (1 - t) / (1 - fadeOut);
        }
    }
}
