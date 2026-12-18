using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// A estante de vidro da oficina (C02): 40 folhas em 2 prateleiras de 20, a família pela coluna e a ordem pela
    /// coluna e prateleira; uma família mostra uma folha a cada 0,15 m² no estoque, até 8. HTML: T14 #10,
    /// <c>gwFam = O % 5</c>, <c>gwRank = floor(O / 5) + 4·U</c>, visível se <c>gwRank &lt; min(8, ceil(stock / 0,15 − 1e-6))</c>.
    /// </summary>
    public static class GlassRack
    {
        public const int Rows = 2;
        public const int Columns = 20;
        public const int Sheets = Rows * Columns;
        public const int MaxShown = 8;
        public const double SquareMetersPerSheet = 0.15;

        /// <summary>Família da coluna, na ordem de NV.FAMS (az, rb, am, vd, cl).</summary>
        public static string Family(int column) => GlassFlow.Families[column % GlassFlow.Families.Length];

        public static int Rank(int row, int column) => column / GlassFlow.Families.Length + 4 * row;

        public static int ShownRanks(double stock)
        {
            var n = (int)System.Math.Ceiling(stock / SquareMetersPerSheet - 1e-6);
            return n < 0 ? 0 : n > MaxShown ? MaxShown : n;
        }

        public static bool IsShown(GlassState glass, int row, int column)
        {
            var stock = glass?.Stock?.Get(Family(column)) ?? 0;
            return Rank(row, column) < ShownRanks(stock);
        }
    }
}
