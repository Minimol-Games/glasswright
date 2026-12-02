using System;
using System.Collections.Generic;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// O Array.prototype.sort do Chrome para listas curtas, "frio" (como numa sessão de jogo, que abre poucas mesas):
    /// inserção binária a partir do segundo item, com a mesma sequência de comparações. Necessário quando o HTML
    /// ordena com um comparador aleatório (<c>sort(() =&gt; rnd() - .5)</c>), porque o resultado depende de quantas
    /// vezes e em que ordem o comparador é chamado. Com o JIT quente o Chrome troca de algoritmo e o resultado muda;
    /// o porte fixa o frio (verificado contra páginas novas do HTML; Docs/desvios.md, D12).
    /// </summary>
    internal static class V8Sort
    {
        /// <summary>Maior lista verificada contra o Chrome com comparador aleatório.</summary>
        private const int MaxVerified = 8;

        public static void Sort<T>(IList<T> a, Func<T, T, double> compare)
        {
            var n = a.Count;
            if (n > MaxVerified) throw new NotSupportedException($"V8Sort só foi verificado até {MaxVerified} itens.");
            for (var start = 1; start < n; start++)
            {
                int left = 0, right = start;
                var pivot = a[start];
                while (left < right)
                {
                    var mid = left + ((right - left) >> 1);
                    if (compare(pivot, a[mid]) < 0) right = mid;
                    else left = mid + 1;
                }
                for (var p = start; p > left; p--) a[p] = a[p - 1];
                a[left] = pivot;
            }
        }
    }
}
