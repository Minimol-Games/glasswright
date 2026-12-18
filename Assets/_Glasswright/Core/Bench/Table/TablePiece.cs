using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · uma peça na mesa: onde está, como está girada ou virada, se já encaixou e a ordem de empilhar (HTML: os
    /// campos de estado de cada peça do C7: x, y, rot, ang, verso, enc, fixa, z, g, anim, settle). Só o
    /// <see cref="BenchTable"/> muda o estado.
    /// </summary>
    public sealed class TablePiece
    {
        internal TablePiece(TablePieceShape shape, double2 target)
        {
            Shape = shape;
            Target = target;
            Position = target;
        }

        public TablePieceShape Shape { get; }

        public int Index => Shape.Index;
        public bool IsLead => Shape.IsLead;

        /// <summary>Onde o centro da peça fica quando encaixada, em px da mesa (HTML: tx, ty).</summary>
        public double2 Target { get; }

        /// <summary>
        /// Centro da peça em px da mesa (HTML: x, y). Durante um <see cref="Move"/>, já é o destino: a peça vai por
        /// corte até os tweens da Fase 4.
        /// </summary>
        public double2 Position { get; internal set; }

        /// <summary>Quartos de volta, 0–3 (HTML: rot).</summary>
        public int Rotation { get; internal set; }

        /// <summary>Ângulo desenhado em radianos (HTML: ang); acompanha <see cref="Rotation"/>.</summary>
        public double Angle { get; internal set; }

        /// <summary>Virada de costas, mostrando o verso (HTML: verso).</summary>
        public bool Back { get; internal set; }

        /// <summary>Encaixada no tabuleiro (HTML: enc).</summary>
        public bool Placed { get; internal set; }

        /// <summary>Já veio no lugar no restauro parcial (HTML: fixa).</summary>
        public bool Fixed { get; internal set; }

        /// <summary>Chegou suja e tem a máscara de sujeira, limpa ou não (HTML: suja).</summary>
        public bool Dirty => Dirt != null;

        /// <summary>A sujeira da peça; null na peça que chegou limpa (HTML: suja, D03).</summary>
        public DirtMask Dirt { get; internal set; }

        /// <summary>
        /// D03 · o brilho de quando a peça foi limpa de vez: 1 ao limpar, apagando 1,6 por segundo (HTML: limpaBrilho).
        /// </summary>
        public double CleanGlow { get; internal set; }

        /// <summary>
        /// D03 · quanto falta do gesto de limpar por clique, em segundos desde o clique, ou null fora dele (HTML:
        /// limpandoClique).
        /// </summary>
        public double? ClickCleaning { get; internal set; }

        /// <summary>
        /// D03 · a sujeira que some ao fechar a janela ainda suja: de 1 a 0 em ,8 s, depois a máscara fica limpa; null
        /// fora disso (HTML: sujaFade, dado pelo ns).
        /// </summary>
        public double? DirtFade { get; internal set; }

        /// <summary>D03 · fora da mesa enquanto as sujas são limpas na bandeja: não aparece nem é pega (HTML: oculta).</summary>
        public bool Hidden { get; internal set; }

        /// <summary>D03 · foi para a bandeja de limpeza ao preparar a mesa, e fica nela até montar (HTML: naBandejaLimpeza).</summary>
        public bool InCleaningTray { get; internal set; }

        /// <summary>D08 · o monte do trilho onde a peça está guardada, ou null (HTML: bandeja "monte:id").</summary>
        public TablePile Pile { get; internal set; }

        /// <summary>Fora da mesa: na bandeja de limpeza escondida ou guardada num monte (HTML: oculta ou bandeja).</summary>
        public bool OffTable => Hidden || Pile != null;

        /// <summary>
        /// D03 · a escala da peça solta, que segue <see cref="ScaleTarget"/> (HTML: escalaVis): as sujas aparecem maiores
        /// na bandeja de limpeza. Vale no desenho, no clique e no pano; a encaixada é sempre 1.
        /// </summary>
        public double Scale { get; internal set; } = 1;

        /// <summary>D03 · a escala para onde <see cref="Scale"/> vai (HTML: escalaAlvo).</summary>
        public double ScaleTarget { get; internal set; } = 1;

        /// <summary>A escala em que a peça é desenhada e tocada: 1 encaixada (HTML: enc ? 1 : escalaVis || 1).</summary>
        public double ShownScale => Placed ? 1 : Scale;

        /// <summary>Ordem de empilhar: maior fica por cima (HTML: z).</summary>
        public int Z { get; internal set; }

        /// <summary>Bloco de peças grudadas a que a peça pertence, ou null (HTML: g).</summary>
        public int? Cluster { get; internal set; }

        /// <summary>Na mão do jogador, sendo arrastada (HTML: arrastando).</summary>
        public bool Held { get; internal set; }

        /// <summary>D04 · quanto a peça na mão já subiu, de 0 a 1 em ,09 s (HTML: liftT).</summary>
        public double LiftTime { get; internal set; }

        /// <summary>D04 · a inclinação da peça na mão pela velocidade em x, em radianos (HTML: tilt).</summary>
        public double Tilt { get; internal set; }

        /// <summary>D04 · o x da peça no passo anterior, para a velocidade (HTML: _px).</summary>
        internal double? LastX { get; set; }

        /// <summary>D04 · o pairar da peça solta sob o ponteiro, de 0 a 1 (HTML: pairaT).</summary>
        public double Hover { get; internal set; }

        /// <summary>D04 · o aperto da peça recém-pega, de ,04 a 0 em ,06 s (HTML: _ftqSq).</summary>
        public double Squash { get; internal set; }

        /// <summary>D04 · o puxão da peça na mão para o alvo, de 0 a 1 (HTML: _ftqPux).</summary>
        public double Pull { get; internal set; }

        internal double HeldTime { get; set; }

        internal bool PullStarted { get; set; }

        /// <summary>
        /// D04 · a luz da peça de vidro, de ,4 (fora do tabuleiro) a 1 (no tabuleiro ou no lugar); NaN antes do 1.º
        /// quadro (HTML: luzT).
        /// </summary>
        public double Light { get; internal set; } = double.NaN;

        internal double? PulseAge { get; set; }

        /// <summary>Movimento em curso, ou null (HTML: anim).</summary>
        public PieceMove? Move { get; internal set; }

        /// <summary>Assentar em curso depois do encaixe, ou null (HTML: settle).</summary>
        public PieceSettle? Settle { get; internal set; }

        /// <summary>D04 · segundos desde que a peça foi solta sem encaixar, ou null (HTML: solto.t).</summary>
        internal double? DropTime { get; set; }

        /// <summary>D03 · segundos desde que a peça foi limpa de vez, ou null (HTML: respira.t).</summary>
        internal double? BreathTime { get; set; }

        /// <summary>D04 · segundos do assentar, negativo no atraso da cascata (HTML: settle.t).</summary>
        internal double SettleTime { get; set; }

        /// <summary>D04 · o assentar já chegou ao contato, o fim do puxão (HTML: settle.contato).</summary>
        internal bool SettleContact { get; set; }
    }
}
