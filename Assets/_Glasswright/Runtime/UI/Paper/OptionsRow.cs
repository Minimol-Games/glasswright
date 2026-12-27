using System;

namespace Glasswright.UI.Paper
{
    /// <summary>E11 · uma opção pronta para a tela.</summary>
    public sealed class OptionsRow
    {
        /// <summary>O parágrafo antes do subtítulo, ou null (HTML: "A mesa e a luz na casa do cliente não se desligam…").</summary>
        public string Before;

        /// <summary>O subtítulo que começa nesta linha, ou null.</summary>
        public string Group;

        /// <summary>O parágrafo embaixo do subtítulo, ou null.</summary>
        public string Intro;

        public string Name;
        public string Description;
        public string[] Values = Array.Empty<string>();

        /// <summary>O valor de agora.</summary>
        public int Value;

        /// <summary>O valor que ainda não faz nada, sem a ferramenta da loja; -1 sem nenhum.</summary>
        public int Dimmed = -1;
    }
}
