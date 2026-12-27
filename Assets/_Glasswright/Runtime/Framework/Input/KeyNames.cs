using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Glasswright.Framework.Input
{
    /// <summary>H · o nome de uma tecla na tela, pelo nome dela no Input System (HTML: s0).</summary>
    public static class KeyNames
    {
        private static readonly Dictionary<string, string> Symbols = new Dictionary<string, string>
        {
            ["escape"] = "Esc", ["equals"] = "+", ["minus"] = "\u2212", ["numpadPlus"] = "+ (num)",
            ["numpadMinus"] = "\u2212 (num)", ["upArrow"] = "\u2191", ["downArrow"] = "\u2193", ["leftArrow"] = "\u2190",
            ["rightArrow"] = "\u2192",
        };

        /// <summary>O nome da tecla; a letra segue o teclado ligado. <paramref name="space"/> é "Espaço" na língua do jogo.</summary>
        public static string Of(string key, string space)
        {
            if (key == "space") return space;
            if (Symbols.TryGetValue(key, out var symbol)) return symbol;
            if (key.StartsWith("numpad")) return "Num " + key.Substring("numpad".Length);
            var shown = Keyboard.current?.TryGetChildControl(key)?.displayName;
            if (string.IsNullOrEmpty(shown)) shown = key;
            return char.ToUpperInvariant(shown[0]) + shown.Substring(1);
        }
    }
}
