using UnityEngine;

namespace Glasswright.UI.House
{
    /// <summary>Uma coluna do vidro necessário na ficha da carta: a família, quanto pede e o que falta. HTML: NV.vidLetter.</summary>
    public readonly struct LetterCardColumn
    {
        public LetterCardColumn(Color swatch, string label, string shortfall, string onRack)
        {
            Swatch = swatch;
            Label = label;
            Shortfall = shortfall;
            OnRack = onRack;
        }

        /// <summary>A cor da família (NV.FAMCOR).</summary>
        public Color Swatch { get; }

        /// <summary>"Rubis 0,6 m²" (bold 20px).</summary>
        public string Label { get; }

        /// <summary>"falta 0,4 m² · cerca de 40 xelins na Glass Co."; vazio quando tem na estante.</summary>
        public string Shortfall { get; }

        /// <summary>"✓ na estante" quando não falta.</summary>
        public string OnRack { get; }
    }
}
