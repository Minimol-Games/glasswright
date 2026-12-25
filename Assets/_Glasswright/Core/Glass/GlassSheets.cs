using System.Collections.Generic;

namespace Glasswright.Core.Glass
{
    /// <summary>
    /// E02 · as 14 folhas que a Merrowby Glass Co. vende, pelo índice do HTML. O nome, a textura e a cor são da apresentação;
    /// a regra só precisa da família, que dá o preço. HTML: Rh e NV.FAMOF.
    /// </summary>
    public static class GlassSheets
    {
        /// <summary>A família de cada folha (HTML: NV.FAMOF).</summary>
        public static readonly IReadOnlyList<string> Families =
            new[] { "rb", "am", "am", "vd", "az", "az", "az", "rb", "cl", "az", "am", "vd", "rb", "cl" };

        /// <summary>As famílias na ordem da prateleira do balcão (HTML: GWL8 FAMS).</summary>
        public static readonly IReadOnlyList<string> RackFamilies = new[] { "rb", "am", "vd", "az", "cl" };

        /// <summary>As folhas na ordem da prateleira, família a família (HTML: SCR.loja flat).</summary>
        public static readonly IReadOnlyList<int> Rack = BuildRack();

        /// <summary>A posição na prateleira da primeira folha da família.</summary>
        public static int FirstOnRack(string family)
        {
            for (var i = 0; i < Rack.Count; i++)
                if (Families[Rack[i]] == family) return i;
            return 0;
        }

        private static int[] BuildRack()
        {
            var rack = new List<int>();
            foreach (var f in RackFamilies)
                for (var i = 0; i < Families.Count; i++)
                    if (Families[i] == f) rack.Add(i);
            return rack.ToArray();
        }
    }
}
