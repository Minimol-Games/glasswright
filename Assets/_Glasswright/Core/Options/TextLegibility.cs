using System;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Options
{
    /// <summary>H · como o texto aparece, pelas opções. HTML: as classes gw102-forma, gw102-amplo e gw102-opaco.</summary>
    public readonly struct TextLegibility : IEquatable<TextLegibility>
    {
        public TextLegibility(bool printLettering, bool wideSpacing, bool solidBackground)
        {
            PrintLettering = printLettering;
            WideSpacing = wideSpacing;
            SolidBackground = solidBackground;
        }

        /// <summary>A letra de mão vira letra de forma.</summary>
        public bool PrintLettering { get; }

        /// <summary>Mais espaço entre as letras e as palavras.</summary>
        public bool WideSpacing { get; }

        /// <summary>Fundo chapado atrás das legendas, falas e dicas.</summary>
        public bool SolidBackground { get; }

        public static TextLegibility From(GameState s, IGameContent c) => new TextLegibility(
            OptionsFlow.Value(s, c, OptionsCatalog.PrintLettering) == "ligada",
            OptionsFlow.Value(s, c, OptionsCatalog.TextSpacing) == "amplo",
            OptionsFlow.Value(s, c, OptionsCatalog.TextBackground) == "opaco");

        /// <summary>O tamanho do cursor das opções.</summary>
        public static CursorSize CursorOf(GameState s, IGameContent c) => OptionsFlow.Value(s, c, OptionsCatalog.Cursor) switch
        {
            "grande" => CursorSize.Large,
            "enorme" => CursorSize.Huge,
            _ => CursorSize.Normal,
        };

        public bool Equals(TextLegibility other) => PrintLettering == other.PrintLettering &&
            WideSpacing == other.WideSpacing && SolidBackground == other.SolidBackground;

        public override bool Equals(object obj) => obj is TextLegibility other && Equals(other);

        public override int GetHashCode() =>
            (PrintLettering ? 1 : 0) | (WideSpacing ? 2 : 0) | (SolidBackground ? 4 : 0);
    }
}
