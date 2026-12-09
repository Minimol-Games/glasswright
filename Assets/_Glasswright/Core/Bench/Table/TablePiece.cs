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

        /// <summary>Ordem de empilhar: maior fica por cima (HTML: z).</summary>
        public int Z { get; internal set; }

        /// <summary>Bloco de peças grudadas a que a peça pertence, ou null (HTML: g).</summary>
        public int? Cluster { get; internal set; }

        /// <summary>Na mão do jogador, sendo arrastada (HTML: arrastando).</summary>
        public bool Held { get; internal set; }

        /// <summary>Movimento em curso, ou null (HTML: anim).</summary>
        public PieceMove? Move { get; internal set; }

        /// <summary>Assentar em curso depois do encaixe, ou null (HTML: settle).</summary>
        public PieceSettle? Settle { get; internal set; }
    }
}
