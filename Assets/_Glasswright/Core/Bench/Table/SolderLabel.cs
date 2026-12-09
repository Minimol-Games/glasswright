using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D06 · um rótulo de texto da solda, em px da mesa: a pílula (fundo, borda, raio, altura e a margem do texto) e o
    /// que ela diz. A largura vem do texto medido na fonte (HTML: measureText) mais <see cref="Padding"/> dos dois lados;
    /// o texto vem da Localization, por <see cref="Kind"/>, <see cref="Count"/>/<see cref="Total"/> e
    /// <see cref="MeterText"/>.
    /// </summary>
    public readonly struct SolderLabel
    {
        // HTML: desenhar, "Pontos k de n": bold 22px, caixa de 34 com raio 17 em (J.x + 4, J.y − 44), texto a 12 da
        // borda e a linha de base a 24 do topo.
        private static readonly ArtColor PillFill = ArtColor.Rgba(43, 28, 17, .94);
        private static readonly ArtColor PillEdge = ArtColor.Rgba(201, 161, 74, 1);
        private static readonly ArtColor PillInk = ArtColor.Rgba(251, 244, 224, 1);

        private SolderLabel(SolderLabelKind kind, double2 position, int count, int total, SolderMeterText meterText,
            bool inside)
        {
            Kind = kind;
            Position = position;
            Count = count;
            Total = total;
            MeterText = meterText;
            Inside = inside;
        }

        /// <summary>A contagem das chaves fechadas (HTML: "Pontos " + kk + " de " + nn).</summary>
        public static SolderLabel Points(int count, int total) =>
            new SolderLabel(SolderLabelKind.Points, TableLayout.Board.xy + new double2(4, -44), count, total, default,
                false);

        /// <summary>A dica do medidor centrada em <paramref name="center"/>; dentro da faixa, a pílula dourada.</summary>
        public static SolderLabel Meter(double2 center, SolderMeterText text) =>
            new SolderLabel(SolderLabelKind.Meter, center, 0, 0, text, text == SolderMeterText.ReleaseNow);

        public SolderLabelKind Kind { get; }

        /// <summary>
        /// Na contagem, o canto de cima à esquerda da pílula; na dica do medidor, o centro dela (HTML: textAlign center,
        /// textBaseline middle).
        /// </summary>
        public double2 Position { get; }

        /// <summary>As chaves fechadas (só na contagem).</summary>
        public int Count { get; }

        /// <summary>As chaves do plano (só na contagem).</summary>
        public int Total { get; }

        /// <summary>A dica (só no medidor).</summary>
        public SolderMeterText MeterText { get; }

        /// <summary>O ferro dentro da faixa dourada: a pílula clara (HTML: dentro).</summary>
        public bool Inside { get; }

        /// <summary>A altura da pílula (HTML: 34 na contagem, 30 no medidor).</summary>
        public double Height => Kind == SolderLabelKind.Points ? 34 : 30;

        /// <summary>O raio dos cantos (HTML: 17 e 15, meia altura).</summary>
        public double Radius => Height / 2;

        /// <summary>A margem do texto de cada lado (HTML: tw + 24 e tw + 20).</summary>
        public double Padding => Kind == SolderLabelKind.Points ? 12 : 10;

        /// <summary>O corpo da fonte DM Sans negrito, em px da mesa (HTML: bold 22px e 700 19px).</summary>
        public double FontSize => Kind == SolderLabelKind.Points ? 22 : 19;

        /// <summary>A largura da borda (HTML: 2 e 1,5).</summary>
        public double BorderWidth => Kind == SolderLabelKind.Points ? 2 : 1.5;

        public ArtColor Fill => Inside ? ArtColor.Rgba(240, 213, 138, 1) : PillFill;

        public ArtColor Border => Inside ? ArtColor.Rgba(122, 90, 34, 1) : PillEdge;

        public ArtColor Ink => Inside ? ArtColor.Rgba(42, 28, 11, 1) : PillInk;
    }
}
