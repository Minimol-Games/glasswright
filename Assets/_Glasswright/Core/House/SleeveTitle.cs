using System;

namespace Glasswright.Core.House
{
    /// <summary>C17 · o título de um disco quebrado em duas linhas para caber na capa.</summary>
    public static class SleeveTitle
    {
        /// <summary>As duas linhas mais parecidas em tamanho; um título de uma palavra fica numa só. HTML: GWenvExtra.</summary>
        public static string Balanced(string title)
        {
            var w = title.Split(' ');
            if (w.Length < 2) return title;
            var best = 1;
            var bestGap = int.MaxValue;
            for (var k = 1; k < w.Length; k++)
            {
                var gap = Math.Abs(string.Join(" ", w, 0, k).Length - string.Join(" ", w, k, w.Length - k).Length);
                if (gap >= bestGap) continue;
                bestGap = gap;
                best = k;
            }
            return Break(w, best);
        }

        /// <summary>Metade das palavras em cada linha, a primeira com a sobra. HTML: GWL8env, o disco a caminho.</summary>
        public static string Halved(string title)
        {
            var w = title.Split(' ');
            return w.Length < 2 ? title : Break(w, (w.Length + 1) / 2);
        }

        private static string Break(string[] w, int k) =>
            string.Join(" ", w, 0, k) + "\n" + string.Join(" ", w, k, w.Length - k);
    }
}
