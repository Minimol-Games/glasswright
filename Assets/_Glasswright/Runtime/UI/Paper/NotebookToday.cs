using System.Collections.Generic;

namespace Glasswright.UI.Paper
{
    /// <summary>Tudo o que a página Hoje escreve, já na língua do jogador (HTML: SCR.cad pgHoje e topo9).</summary>
    public sealed class NotebookToday
    {
        // ---------- barra de cima, aba e dica ----------
        public string Close { get; set; }
        public string Title { get; set; }
        public string Date { get; set; }
        public string Coins { get; set; }
        public string CoinsUnit { get; set; }
        public string InTheTin { get; set; }
        public string TabLine { get; set; }
        public string OrdersTab { get; set; }
        public string OrdersTabLine { get; set; }
        public string LettersTab { get; set; }
        public string LettersTabLine { get; set; }

        /// <summary>Há carta com a marca de nova: o ponto vermelho na aba.</summary>
        public bool AnyNewLetter { get; set; }

        public string CraftTab { get; set; }
        public string CraftTabLine { get; set; }
        public string HintTab { get; set; }
        public string HintChoose { get; set; }
        public string HintStep { get; set; }
        public string HintOpen { get; set; }
        public string HintClose { get; set; }

        // ---------- folha da esquerda ----------
        public string Heading { get; set; }
        public string NowHeading { get; set; }

        /// <summary>"A capela de Merrowby · Irene Pascoe", ou null sem encomenda.</summary>
        public string OrderCaption { get; set; }

        public string Step { get; set; }
        public string Where { get; set; }

        /// <summary>O botão do passo; null mostra <see cref="Detail"/>.</summary>
        public string Button { get; set; }

        public string Detail { get; set; }
        public string GlassHeading { get; set; }

        /// <summary>A lista de vidro; vazia, o papel não aparece.</summary>
        public List<NotebookGlassRow> Glass { get; } = new List<NotebookGlassRow>();

        public string GlassNote { get; set; }
        public string LaterHeading { get; set; }
        public List<NotebookRow> Later { get; } = new List<NotebookRow>();
        public string FootHeading { get; set; }
        public string FootText { get; set; }

        // ---------- folha da direita ----------
        public string ArrivalsHeading { get; set; }
        public string ArrivalsEmpty { get; set; }
        public List<NotebookTag> Arrivals { get; } = new List<NotebookTag>();
        public string OrdersHeading { get; set; }
        public string OrdersEmpty { get; set; }
        public List<NotebookRow> Orders { get; } = new List<NotebookRow>();
        public string TinHeading { get; set; }
        public string TinCoins { get; set; }
        public string TinLine { get; set; }
    }
}
