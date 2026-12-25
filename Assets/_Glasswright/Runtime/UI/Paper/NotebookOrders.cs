using System.Collections.Generic;

namespace Glasswright.UI.Paper
{
    /// <summary>Tudo o que a aba Encomendas escreve, já na língua do jogador (HTML: SCR.cad pgEnc).</summary>
    public sealed class NotebookOrders
    {
        public string Heading { get; set; }
        public string Count { get; set; }
        public List<NotebookOrderRow> Rows { get; } = new List<NotebookOrderRow>();

        /// <summary>O id da encomenda escolhida; null com a lista vazia.</summary>
        public string Selected { get; set; }

        /// <summary>A linha debaixo da lista: nenhuma ainda, ou as que faltam chegar; null sem ela.</summary>
        public string ListNote { get; set; }

        public string FullGame { get; set; }

        /// <summary>A folha da escolhida; null mostra <see cref="Empty"/>.</summary>
        public NotebookOrderSheet Sheet { get; set; }

        public string Empty { get; set; }
        public string HintChoose { get; set; }
        public string HintStep { get; set; }
    }
}
