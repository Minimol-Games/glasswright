using System.Collections.Generic;
using Glasswright.Core.Bench.Table;

namespace Glasswright.Framework.Bench
{
    /// <summary>D08 · um monte como o trilho o mostra (HTML: mesa.montes[i] e pecasDoMonte).</summary>
    public sealed class PileRow
    {
        public string Id { get; set; }

        /// <summary>O nome que o jogador deu, ou null: vale o da base, na língua do jogo (HTML: nome || lr(base)).</summary>
        public string Name { get; set; }

        public PileBase Base { get; set; }

        /// <summary>A cor da amostra, em hex (HTML: cor).</summary>
        public string Swatch { get; set; }

        /// <summary>O desenho da amostra, 0 a 6 (HTML: padrao).</summary>
        public int Pattern { get; set; }

        /// <summary>O monte tem tapete na mesa (HTML: tapete).</summary>
        public bool HasMat { get; set; }

        /// <summary>Quantas peças estão no tapete (HTML: pecasNoTapete).</summary>
        public int OnMat { get; set; }

        /// <summary>As peças guardadas, pelo índice na mesa, na ordem da mesa (HTML: pecasDoMonte).</summary>
        public List<int> Pieces { get; } = new List<int>();
    }
}
