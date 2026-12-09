using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D06 · um rótulo de texto da solda, em px da mesa: a pílula (fundo, borda, raio, altura e a margem do texto) e o
    /// que ela diz. A largura vem do texto medido na fonte (HTML: measureText) mais <see cref="Padding"/> dos dois lados;
    /// o texto vem da Localization, por <see cref="Kind"/>, <see cref="Count"/>/<see cref="Total"/>,
    /// <see cref="MeterText"/> e <see cref="ChipText"/>.
    /// </summary>
    public readonly struct SolderLabel
    {
        // HTML: desenhar, "Pontos k de n": bold 22px, caixa de 34 com raio 17 em (J.x + 4, J.y − 44), texto a 12 da
        // borda e a linha de base a 24 do topo.
        private static readonly ArtColor PillFill = ArtColor.Rgba(43, 28, 17, .94);
        private static readonly ArtColor PillEdge = ArtColor.Rgba(201, 161, 74, 1);
        private static readonly ArtColor PillInk = ArtColor.Rgba(251, 244, 224, 1);

        // HTML: a pílula dourada (o medidor dentro da faixa, e o topo do gradiente do chip limpo).
        private static readonly ArtColor Gold = ArtColor.Rgba(240, 213, 138, 1);
        private static readonly ArtColor GoldEdge = ArtColor.Rgba(122, 90, 34, 1);
        private static readonly ArtColor DarkInk = ArtColor.Rgba(42, 28, 11, 1);

        // HTML: _gwChips, o chip limpo com o gradiente até #c99d4f, o bom claro, e os outros escuros com a borda de latão
        // (aviso) ou laranja (falha).
        private static readonly ArtColor GoldBottom = ArtColor.Rgba(201, 157, 79, 1);
        private static readonly ArtColor GoodFill = ArtColor.Rgba(244, 236, 217, 1);
        private static readonly ArtColor GoodEdge = ArtColor.Rgba(185, 154, 98, 1);
        private static readonly ArtColor ChipFill = ArtColor.Rgba(43, 28, 17, .95);
        private static readonly ArtColor FailEdge = ArtColor.Rgba(224, 138, 82, 1);

        // HTML: _gwChips, o chip fica a até 40 px de fora do tabuleiro.
        private const double ChipReach = 40;

        private SolderLabel(SolderLabelKind kind, double2 position, int count, int total, SolderMeterText meterText,
            bool inside, SolderChipText chipText, double alpha)
        {
            Kind = kind;
            Position = position;
            Count = count;
            Total = total;
            MeterText = meterText;
            Inside = inside;
            ChipText = chipText;
            Alpha = alpha;
        }

        /// <summary>A contagem das chaves fechadas (HTML: "Pontos " + kk + " de " + nn).</summary>
        public static SolderLabel Points(int count, int total) =>
            new SolderLabel(SolderLabelKind.Points, TableLayout.Board.xy + new double2(4, -44), count, total, default,
                false, default, 1);

        /// <summary>A dica do medidor centrada em <paramref name="center"/>; dentro da faixa, a pílula dourada.</summary>
        public static SolderLabel Meter(double2 center, SolderMeterText text) =>
            new SolderLabel(SolderLabelKind.Meter, center, 0, 0, text, text == SolderMeterText.ReleaseNow, default, 1);

        /// <summary>
        /// O chip no quadro (HTML: _gwChips): aparece em ,12 s, sobe 22 px e mais 10 no primeiro ,5 s, e some de 1,5 a
        /// 1,9 s.
        /// </summary>
        public static SolderLabel Chip(SolderChip chip)
        {
            var t = chip.Age;
            var alpha = t < .12 ? t / .12 : t > 1.5 ? math.max(0, 1 - (t - 1.5) / .4) : 1;
            var y = chip.Position.y - 22 - math.min(1, t / .5) * 10;
            return new SolderLabel(SolderLabelKind.Chip, new double2(chip.Position.x, y), 0, 0, default,
                chip.Text == SolderChipText.Clean, chip.Text, alpha);
        }

        public SolderLabelKind Kind { get; }

        /// <summary>
        /// Na contagem, o canto de cima à esquerda da pílula; na dica do medidor e no chip, o centro dela (HTML:
        /// textAlign center, textBaseline middle). No chip, o x antes de segurar a pílula no tabuleiro
        /// (<see cref="CenterX"/>).
        /// </summary>
        public double2 Position { get; }

        /// <summary>As chaves fechadas (só na contagem).</summary>
        public int Count { get; }

        /// <summary>As chaves do plano (só na contagem).</summary>
        public int Total { get; }

        /// <summary>A dica (só no medidor).</summary>
        public SolderMeterText MeterText { get; }

        /// <summary>O que diz o chip (só no chip).</summary>
        public SolderChipText ChipText { get; }

        /// <summary>A opacidade do rótulo (HTML: globalAlpha; só o chip aparece e some).</summary>
        public double Alpha { get; }

        /// <summary>A pílula dourada: o ferro dentro da faixa no medidor, a gota limpa no chip.</summary>
        public bool Inside { get; }

        /// <summary>A altura da pílula (HTML: 34 na contagem, 30 no medidor e no chip).</summary>
        public double Height => Kind == SolderLabelKind.Points ? 34 : 30;

        /// <summary>O raio dos cantos (HTML: 17 e 15, meia altura; 6 no chip).</summary>
        public double Radius => Kind == SolderLabelKind.Chip ? 6 : Height / 2;

        /// <summary>A margem do texto de cada lado (HTML: tw + 24, tw + 20 e tw + 22).</summary>
        public double Padding => Kind switch
        {
            SolderLabelKind.Points => 12,
            SolderLabelKind.Meter => 10,
            _ => 11,
        };

        /// <summary>
        /// O corpo da fonte DM Sans negrito, em px da mesa (HTML: bold 22px e 700 19px; no chip, 19 nas notas limpa e
        /// boa e 17 nos outros).
        /// </summary>
        public double FontSize => Kind switch
        {
            SolderLabelKind.Points => 22,
            SolderLabelKind.Meter => 19,
            _ => Graded ? 19 : 17,
        };

        /// <summary>A largura da borda (HTML: 2, 1,5 no medidor).</summary>
        public double BorderWidth => Kind == SolderLabelKind.Meter ? 1.5 : 2;

        /// <summary>O fundo; no chip limpo, o topo do gradiente vertical até <see cref="FillBottom"/>.</summary>
        public ArtColor Fill => Inside ? Gold
            : Kind != SolderLabelKind.Chip ? PillFill
            : ChipText == SolderChipText.Good ? GoodFill
            : ChipFill;

        /// <summary>O pé do gradiente do fundo; igual ao <see cref="Fill"/> quando o fundo é liso.</summary>
        public ArtColor FillBottom => Kind == SolderLabelKind.Chip && Inside ? GoldBottom : Fill;

        public ArtColor Border => Inside ? GoldEdge
            : Kind != SolderLabelKind.Chip ? PillEdge
            : ChipText == SolderChipText.Good ? GoodEdge
            : ChipText == SolderChipText.Joints || ChipText == SolderChipText.Hold ? PillEdge
            : FailEdge;

        public ArtColor Ink => Inside || Graded ? DarkInk : PillInk;

        /// <summary>
        /// O x do centro da pílula de <paramref name="width"/> px: no chip, segura a pílula a até 40 px de fora do
        /// tabuleiro (HTML: cl(c.x, J.x − 40 + tw/2, J.x + J.w + 40 − tw/2)); nos outros, o x da posição.
        /// </summary>
        public double CenterX(double width)
        {
            if (Kind != SolderLabelKind.Chip) return Position.x;
            var board = TableLayout.Board;
            double lo = board.x - ChipReach + width / 2, hi = board.x + board.z + ChipReach - width / 2;
            var x = Position.x;
            return x < lo ? lo : x > hi ? hi : x;
        }

        // As notas que assentaram: o chip claro com a tinta escura.
        private bool Graded => Kind == SolderLabelKind.Chip &&
                               (ChipText == SolderChipText.Clean || ChipText == SolderChipText.Good);
    }
}
