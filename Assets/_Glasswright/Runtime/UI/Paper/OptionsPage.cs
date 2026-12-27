using System;

namespace Glasswright.UI.Paper
{
    /// <summary>E11 · tudo o que a tela de Opções mostra, já na língua do jogo.</summary>
    public sealed class OptionsPage
    {
        public string Title;
        public string[] Tabs = Array.Empty<string>();
        public int Tab;
        public OptionsRow[] Rows = Array.Empty<OptionsRow>();
        public int Focused;

        /// <summary>Os atalhos de teclado, ou null fora da aba deles.</summary>
        public ShortcutList Shortcuts;
        public string HelpHeading;
        public string HelpName;

        /// <summary>O que a opção muda.</summary>
        public string Help;

        /// <summary>Falta a ferramenta da loja, ou null (HTML: compradaFalta).</summary>
        public string Missing;

        /// <summary>O valor em cada jeito de jogar, em cada mesa, ou o padrão (HTML: .nos-presets).</summary>
        public string Defaults;

        /// <summary>As teclas no teclado e no gamepad.</summary>
        public string Keys;

        public string PadKeys;
    }
}
