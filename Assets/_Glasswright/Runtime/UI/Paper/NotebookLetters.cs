using System.Collections.Generic;

namespace Glasswright.UI.Paper
{
    /// <summary>Tudo o que a aba Cartas lidas escreve, já na língua do jogador (HTML: SCR.cad pgCar).</summary>
    public sealed class NotebookLetters
    {
        public string Heading { get; set; }
        public string Count { get; set; }

        /// <summary>As linhas à vista, da mais nova à mais antiga.</summary>
        public List<NotebookLetterRow> Rows { get; } = new List<NotebookLetterRow>();

        /// <summary>Quantas cartas há ao todo.</summary>
        public int Total { get; set; }

        /// <summary>A posição da carta aberta.</summary>
        public int Selected { get; set; }

        /// <summary>A linha debaixo da lista: quantas ficam abaixo e acima, ou o que se guarda aqui; null sem ela.</summary>
        public string ListNote { get; set; }

        /// <summary>A carta aberta; null mostra <see cref="Empty"/>.</summary>
        public NotebookLetterSheet Sheet { get; set; }

        public string Empty { get; set; }
        public string Newer { get; set; }
        public string Older { get; set; }

        /// <summary>A linha de baixo da aba, já sem a marca da carta aberta.</summary>
        public string TabLine { get; set; }

        /// <summary>Ainda há carta nova: a aba leva o ponto vermelho quando não está aberta.</summary>
        public bool AnyNew { get; set; }

        public string HintLetter { get; set; }
        public string HintList { get; set; }
        public string HintOrder { get; set; }
    }
}
