using System;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Options
{
    /// <summary>H · como o texto aparece, pelas opções. HTML: as classes gw102-forma, gw102-amplo e gw102-opaco.</summary>
    public readonly struct TextLegibility : IEquatable<TextLegibility>
    {
        private readonly int _extraPercent;

        public TextLegibility(bool printLettering, bool wideSpacing, bool solidBackground, int textPercent = 100,
            bool highContrast = false)
        {
            _extraPercent = textPercent - 100;
            PrintLettering = printLettering;
            WideSpacing = wideSpacing;
            SolidBackground = solidBackground;
            HighContrast = highContrast;
        }

        /// <summary>O tamanho do texto, em % (HTML: --ts e GW102.ts() × 100).</summary>
        public int TextPercent => 100 + _extraPercent;

        /// <summary>
        /// Quanto crescem os papéis, em %, para um tamanho de texto: menos que o resto, porque o leiaute deles é fixo
        /// (HTML: zL8 = 1 + (ts − 1) · 0,75).
        /// </summary>
        public static double PaperPercentOf(int textPercent) => 100 + (textPercent - 100) * 0.75;

        /// <summary>A letra de mão vira letra de forma.</summary>
        public bool PrintLettering { get; }

        /// <summary>Mais espaço entre as letras e as palavras.</summary>
        public bool WideSpacing { get; }

        /// <summary>Fundo chapado atrás das legendas, falas e dicas.</summary>
        public bool SolidBackground { get; }

        /// <summary>Bordas grossas e chapas lisas na bancada, na pausa e nas Opções.</summary>
        public bool HighContrast { get; }

        public static TextLegibility From(GameState s, IGameContent c) => new TextLegibility(
            OptionsFlow.Value(s, c, OptionsCatalog.PrintLettering) == "ligada",
            OptionsFlow.Value(s, c, OptionsCatalog.TextSpacing) == "amplo",
            OptionsFlow.Value(s, c, OptionsCatalog.TextBackground) == "opaco",
            int.TryParse(OptionsFlow.Value(s, c, OptionsCatalog.TextSize), out var percent) ? percent : 100,
            OptionsCatalog.IsHighContrast(s, c));

        /// <summary>O tamanho do cursor das opções.</summary>
        public static CursorSize CursorOf(GameState s, IGameContent c) => OptionsFlow.Value(s, c, OptionsCatalog.Cursor) switch
        {
            "grande" => CursorSize.Large,
            "enorme" => CursorSize.Huge,
            _ => CursorSize.Normal,
        };

        public bool Equals(TextLegibility other) => PrintLettering == other.PrintLettering &&
            WideSpacing == other.WideSpacing && SolidBackground == other.SolidBackground && _extraPercent == other._extraPercent &&
            HighContrast == other.HighContrast;

        public override bool Equals(object obj) => obj is TextLegibility other && Equals(other);

        public override int GetHashCode() =>
            (PrintLettering ? 1 : 0) | (WideSpacing ? 2 : 0) | (SolidBackground ? 4 : 0) | (HighContrast ? 8 : 0) |
            (_extraPercent << 4);
    }
}
