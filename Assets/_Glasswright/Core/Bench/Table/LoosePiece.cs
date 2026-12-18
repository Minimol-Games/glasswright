using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · uma peça solta na mesa: o índice no corte, o centro em px da mesa, o ângulo em radianos e se está virada
    /// (HTML: peca.x, peca.y, peca.ang, peca.verso). Uma tira de chumbo do corte de estrutura tem o índice do painel
    /// (HTML: tipo "chumbo"). A peça na mão é desenhada por cima da tampa da caixa de vidros (HTML: arrastando). Esmaecida, todos os passos levam
    /// o alfa <see cref="Fade"/>. Suja, leva a máscara da sujeira e o brilho de quando foi limpa (D03).
    /// </summary>
    public readonly struct LoosePiece
    {
        public LoosePiece(int index, double2 position, double angle, bool back, bool lead = false, bool held = false,
            double fade = 1, DirtMask dirt = null, double cleanGlow = 0, double scale = 1, bool placed = false,
            double dirtFade = 1, double lift = 0, double tilt = 0, double hover = 0, double2 offset = default,
            double squash = 0, double? light = null, double pulse = 0,
            double tableLight = 0, double bounce = 1, double lightUp = 0)
        {
            LightUp = lightUp;
            Bounce = bounce;
            TableLight = tableLight;
            Light = light;
            Pulse = pulse;
            Hover = hover;
            Offset = offset;
            Squash = squash;
            Lift = lift;
            Tilt = tilt;
            DirtFade = dirtFade;
            Placed = placed;
            Scale = scale;
            Dirt = dirt;
            CleanGlow = cleanGlow;
            Fade = fade;
            IsLead = lead;
            Held = held;
            Index = index;
            Position = position;
            Angle = angle;
            Back = back;
        }

        public int Index { get; }

        /// <summary>D03 · o alfa da sujeira, que some ao fechar a janela ainda suja (HTML: sujaFade ?? 1).</summary>
        public double DirtFade { get; }

        public double2 Position { get; }

        public double Angle { get; }

        public bool Back { get; }

        /// <summary>É uma tira de chumbo: <see cref="Index"/> é o painel do corte, não a peça de vidro.</summary>
        public bool IsLead { get; }

        /// <summary>Está na mão, sendo arrastada (HTML: arrastando).</summary>
        public bool Held { get; }

        /// <summary>
        /// O alfa de todos os passos do desenho da peça (HTML: _desenharPeca, b; ver <see cref="BenchTable.PieceFade(TablePiece)"/>).
        /// </summary>
        public double Fade { get; }

        /// <summary>D03 · a sujeira da peça, ou null se ela nunca esteve suja (HTML: peca.suja).</summary>
        public DirtMask Dirt { get; }

        /// <summary>
        /// D03 · encaixada mas ainda suja (ou úmida): fora da camada do vidro, desenhada sozinha no alvo, lisa, com a
        /// sujeira por cima (HTML: desenhar, as enc com suja não limpa ou ativa). <see cref="Position"/> é o alvo.
        /// </summary>
        public bool Placed { get; }

        /// <summary>D03 · a escala da peça (HTML: escalaVis): maior na bandeja de limpeza.</summary>
        public double Scale { get; }

        /// <summary>D04 · quanto a peça na mão está erguida, de 0 a 1 (HTML: ftxK; ver <see cref="BenchTable.LiftOf"/>).</summary>
        public double Lift { get; }

        /// <summary>D04 · a inclinação da peça na mão, em radianos (HTML: ftxTl).</summary>
        public double Tilt { get; }

        /// <summary>D04 · o pairar sob o ponteiro, de 0 a 1 (HTML: pairaT; o brilho somado ,07 · pairaT).</summary>
        public double Hover { get; }

        /// <summary>D04 · o deslocamento do desenho, em px da mesa (HTML: ftq_desloc; ver <see cref="BenchTable.DrawOffset"/>).</summary>
        public double2 Offset { get; }

        /// <summary>
        /// D04 · a luz da peça, de ,4 a 1 (HTML: luzT; ver <see cref="TablePiece.Light"/>); null, a arte sai da posição
        /// (<see cref="LoosePieceDraws.ArtFor(bool, double2)"/>).
        /// </summary>
        public double? Light { get; }

        /// <summary>D04 · o pulso de quando a peça acende, de 0 a 1 (HTML: sin(π · ac2); ver <see cref="BenchTable.PulseOf"/>).</summary>
        public double Pulse { get; }

        /// <summary>D04 · a luz da mesa, de 0 a 1, que dá a força da luz colorida da peça na mão (HTML: luzMesa).</summary>
        public double TableLight { get; }

        /// <summary>
        /// D04 · a escala g da arte (HTML: _desenharPeca, scale(g, g)): o quique da encaixada que assenta, o afundar da
        /// solta e o respirar da limpa; não vale para a sombra nem para a espessura.
        /// </summary>
        public double Bounce { get; }

        /// <summary>
        /// D04 · o acender do encaixe (HTML: fx acende, a · (1 − r)²): com alfa acima de 0, a peça é só a arte acesa
        /// somada no alvo, por cima.
        /// </summary>
        public double LightUp { get; }

        /// <summary>D04 · o aperto da peça recém-pega (HTML: _ftqSq).</summary>
        public double Squash { get; }

        /// <summary>D03 · o brilho da peça recém-limpa, de 1 a 0 (HTML: peca.limpaBrilho).</summary>
        public double CleanGlow { get; }
    }
}
