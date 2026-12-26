using System.Collections.Generic;

namespace Glasswright.Core.Bench
{
    /// <summary>
    /// Tamanhos de mesa da bancada: listas por corte e escala e a conversão de um tamanho pedido para o tamanho
    /// que a mesa usa. HTML: bancada S5, D5, Ta, h0, Pa, t5.
    /// </summary>
    public static class BenchSizeRules
    {
        /// <summary>Escala curta (S5).</summary>
        private static readonly Dictionary<string, int[]> Short = new Dictionary<string, int[]>
        {
            ["classico"] = new[] { 9, 12, 16, 20, 25 }, ["radial"] = new[] { 9, 13, 19, 25, 31 },
        };

        /// <summary>Escala real (D5).</summary>
        private static readonly Dictionary<string, int[]> Real = new Dictionary<string, int[]>
        {
            ["classico"] = new[] { 48, 108, 192, 300, 432 }, ["radial"] = new[] { 60, 108, 180, 252, 360 },
        };

        /// <summary>Tamanhos especiais do clássico na escala real (Ta) e gigantes (h0).</summary>
        private static readonly int[] ClassicSpecial = { 30, 36, 72 };
        private static readonly int[] ClassicGiant = { 600, 800, 1000 };

        /// <summary>
        /// Os tamanhos da escala real de um corte, do menor ao maior; vazio quando o corte tem tamanho fixo. HTML: K7(corte, "real").
        /// </summary>
        public static IReadOnlyList<int> RealSizes(string cut) => Real.TryGetValue(cut, out var l) ? l : System.Array.Empty<int>();

        /// <summary>Os tamanhos gigantes de um corte. HTML: h0.</summary>
        public static IReadOnlyList<int> GiantSizes(string cut) => cut == "classico" ? ClassicGiant : System.Array.Empty<int>();

        /// <summary>
        /// Tamanho que a mesa usa para o corte, o tamanho pedido e a escala; null quando o corte não tem tabela
        /// (chumbo, estrutura). HTML: t5(corte, tamanho, escala, corteDaEncomenda).
        /// </summary>
        public static int? TableSize(string cut, int requested, bool shortScale, string orderCut = null)
        {
            var list = (shortScale ? Short : Real).TryGetValue(cut, out var l) ? l : null;
            if (list == null) return null;
            if (System.Array.IndexOf(list, requested) >= 0) return requested;
            if (!shortScale && cut == "classico" &&
                (System.Array.IndexOf(ClassicSpecial, requested) >= 0 || System.Array.IndexOf(ClassicGiant, requested) >= 0))
                return requested;
            return list[SizeIndex(requested, orderCut)];
        }

        /// <summary>Posição do tamanho nas listas conhecidas (1 se nenhuma). HTML: Pa(tamanho, corte).</summary>
        private static int SizeIndex(int size, string cut)
        {
            if (System.Array.IndexOf(ClassicSpecial, size) >= 0) return size < 60 ? 0 : 1;
            if (System.Array.IndexOf(ClassicGiant, size) >= 0) return 4;
            var lists = new List<int[]>();
            if (cut != null && Short.ContainsKey(cut)) { lists.Add(Short[cut]); lists.Add(Real[cut]); }
            lists.Add(Short["classico"]); lists.Add(Real["classico"]); lists.Add(Short["radial"]); lists.Add(Real["radial"]);
            foreach (var l in lists)
            {
                var i = System.Array.IndexOf(l, size);
                if (i >= 0) return i;
            }
            return 1;
        }
    }
}
