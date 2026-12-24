using Glasswright.Core.Glass;

namespace Glasswright.Core.Windows
{
    /// <summary>
    /// C10, C13 · o vitral vai em 1, 2 ou 3 painéis pela altura em metros (HTML: NV.geo, np = h ≤ 0,62 ? 1 : h ≤ 1,3 ?
    /// 2 : 3, com h = H · 0,0015; NV.np = Ze.cuts.length − 1).
    /// </summary>
    public static class WindowPanels
    {
        /// <summary>Número de painéis de um vitral com <paramref name="heightPx"/> de altura (Z2.H).</summary>
        public static int Count(int heightPx)
        {
            var h = heightPx * GlassRules.MetersPerPixel;
            return h <= 0.62 ? 1 : h <= 1.3 ? 2 : 3;
        }
    }
}
