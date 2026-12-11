namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · um monte do trilho (HTML: mesa.montes[i]): o id, o nome dado pelo jogador (ou nenhum, e vale o da
    /// <see cref="Base"/>), a cor e o desenho da amostra. As peças guardadas apontam para ele
    /// (<see cref="TablePiece.Pile"/>).
    /// </summary>
    public sealed class TablePile
    {
        internal TablePile(string id, PileBase @base, string swatch, int pattern)
        {
            Id = id;
            Base = @base;
            Swatch = swatch;
            Pattern = pattern;
        }

        /// <summary>"m1", "m2"… (HTML: "m" + ++_nMonte).</summary>
        public string Id { get; }

        /// <summary>O nome que o jogador deu, até 28 letras, ou null (HTML: nome).</summary>
        public string Name { get; internal set; }

        public PileBase Base { get; }

        /// <summary>A cor da amostra, em hex (HTML: cor, da paleta b5).</summary>
        public string Swatch { get; internal set; }

        /// <summary>O desenho da amostra, 0 a 6, o menos usado quando o monte nasce (HTML: padrao).</summary>
        public int Pattern { get; }

        /// <summary>
        /// Monte criado pelas sugestões ("Sugerir montes", "Arrumar a mesa"): as sugestões seguintes o reaproveitam pela
        /// base, e ele some quando fica sem peças; renomear o torna do jogador (HTML: auto).
        /// </summary>
        public bool Auto { get; internal set; }

        /// <summary>
        /// O tapete de feltro na mesa, x, y, largura e altura no mundo da mesa, ou null (HTML: tapete). As peças em cima
        /// dele são as soltas com o centro dentro (<see cref="TablePiles.PiecesOnMat"/>).
        /// </summary>
        public Unity.Mathematics.double4? Mat { get; internal set; }

        /// <summary>
        /// A largura do nome na aba do tapete, em px de tela, medida por quem desenha; 0 enquanto não foi medida (vale
        /// 110, como o HTML: _largAlca).
        /// </summary>
        public double HandleLabelWidth { get; set; }
    }
}
