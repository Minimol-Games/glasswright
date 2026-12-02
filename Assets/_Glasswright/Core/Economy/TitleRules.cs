using System.Collections.Generic;

namespace Glasswright.Core.Economy
{
    /// <summary>B14 · títulos por prestígio. Os limiares vêm do catálogo (f2.titulos), em ordem crescente.</summary>
    public static class TitleRules
    {
        /// <summary>
        /// Índice do título atual: o último cujo limiar é ≤ prestígio (o primeiro, se nenhum).
        /// HTML: bancada f.titulo.
        /// </summary>
        public static int CurrentTitleIndex(int prestige, IReadOnlyList<int> thresholds)
        {
            var current = 0;
            for (var i = 0; i < thresholds.Count; i++)
                if (prestige >= thresholds[i]) current = i;
            return current;
        }

        /// <summary>Índice do próximo título (o primeiro com limiar &gt; prestígio), ou −1. HTML: f.titulo, prox.</summary>
        public static int NextTitleIndex(int prestige, IReadOnlyList<int> thresholds)
        {
            for (var i = 0; i < thresholds.Count; i++)
                if (thresholds[i] > prestige) return i;
            return -1;
        }
    }
}
