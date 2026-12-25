using System.Collections.Generic;
using Glasswright.Core.State;

namespace Glasswright.Core.Counter
{
    /// <summary>O recibo do pedido que acabou de ser pago (HTML: SCR.loja S.pago).</summary>
    public sealed class CounterReceipt
    {
        public CounterReceipt(int total, IReadOnlyList<OrderBookLine> lines)
        {
            Total = total;
            Lines = lines;
            foreach (var l in lines)
                if (l.IsGlass) HasGlass = true;
                else HasTools = true;
        }

        public int Total { get; }

        /// <summary>As linhas pagas, na ordem do livro.</summary>
        public IReadOnlyList<OrderBookLine> Lines { get; }

        /// <summary>Há vidro: vem na charrete.</summary>
        public bool HasGlass { get; }

        /// <summary>Há ferramenta: vem no pacote do correio.</summary>
        public bool HasTools { get; }
    }
}
