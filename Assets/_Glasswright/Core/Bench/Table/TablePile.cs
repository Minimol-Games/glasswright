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
    }
}
