using System.Collections.Generic;

namespace Glasswright.UI.Paper
{
    /// <summary>E05 · tudo que a tela das ferramentas da Ada mostra, com os textos prontos. Null esconde.</summary>
    public sealed class ToolShelfPage
    {
        public string Close;
        public string Title;
        public string Subtitle;
        public string Coins;
        public string CoinsUnit;
        public string InTheTin;

        /// <summary>Quantas estão na prateleira.</summary>
        public string Count;

        public readonly List<ToolShelfItem> Tools = new List<ToolShelfItem>();

        public string LessonsHeading;

        /// <summary>As lições da bancada: o id do cartão e o nome.</summary>
        public readonly List<KeyValuePair<string, string>> Lessons = new List<KeyValuePair<string, string>>();

        /// <summary>O cartão da Glass Co., ou null com a loja fechada.</summary>
        public string InviteHeading;
        public string InviteName;
        public string InviteText;
        public string InviteButton;

        /// <summary>A figura da ficha, no ToolShelf.All.</summary>
        public int Picture;
        public string PictureLabel;

        /// <summary>O que a figura diz, da esquerda para a direita.</summary>
        public string[] PictureCaptions = new string[0];

        /// <summary>A demonstração em movimento (ToolDemo.OfTool) e o que ela diz em cada passo; vazio quando é sempre o mesmo.</summary>
        public string Demo;
        public string[] DemoCaptions = new string[0];

        /// <summary>A figura fica parada (A10).</summary>
        public bool ReducedMotion;

        public string Name;
        public string Does;
        public string WhereHeading;
        public string Where;
        public string CallHeading;

        /// <summary>Como se chama: "Tecla", a tecla e "(segurar)", ou só um texto.</summary>
        public string Call;
        public string CallKey;
        public string CallAfter;
        public string SourceHeading;
        public string Source;
        public string AdaNote;

        /// <summary>Paga e a caminho: o título e quando chega.</summary>
        public string ComingHeading;
        public string Coming;

        /// <summary>A chave de usar e guardar, ou null quando ela não se guarda.</summary>
        public string Switch;
        public string SwitchHelp;
        public bool InUse;

        public string FootNote;

        /// <summary>A linha das teclas: os glifos e o que fazem.</summary>
        public readonly List<KeyValuePair<string[], string>> Hints = new List<KeyValuePair<string[], string>>();
    }
}
