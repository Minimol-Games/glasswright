using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C02 · a estante de vidro da oficina mostra as folhas pelo estoque (HTML: T14 #10, de.vid.stock).</summary>
    public sealed class GlassRackTests
    {
        [TestCase(0, 0, "az", 0)]
        [TestCase(0, 1, "rb", 0)]
        [TestCase(0, 4, "cl", 0)]
        [TestCase(0, 5, "az", 1)]
        [TestCase(0, 19, "cl", 3)]
        [TestCase(1, 0, "az", 4)]
        [TestCase(1, 19, "cl", 7)]
        public void FamilyAndRank_ByRowAndColumn(int row, int column, string family, int rank)
        {
            Assert.AreEqual(family, GlassRack.Family(column));
            Assert.AreEqual(rank, GlassRack.Rank(row, column));
        }

        [TestCase(-0.1, 0)]
        [TestCase(0, 0)]
        [TestCase(0.01, 1)]
        [TestCase(0.15, 1)]
        [TestCase(0.16, 2)]
        [TestCase(0.45, 3)]
        [TestCase(1.05, 7)]
        [TestCase(1.2, 8)]
        [TestCase(5, 8)]
        public void ShownRanks_ByStock_OneSheetPerFifteenCentiSquareMeters(double stock, int expected)
        {
            Assert.AreEqual(expected, GlassRack.ShownRanks(stock));
        }

        [Test]
        public void IsShown_FollowsTheFamilyStock_AndNoGlassStateShowsNothing()
        {
            Assert.IsFalse(GlassRack.IsShown(null, 0, 0));

            var glass = new GlassState { Stock = new GlassAmounts().Set("az", 0.3).Set("cl", 2) };
            Assert.IsTrue(GlassRack.IsShown(glass, 0, 0), "azul, rank 0");
            Assert.IsTrue(GlassRack.IsShown(glass, 0, 5), "azul, rank 1");
            Assert.IsFalse(GlassRack.IsShown(glass, 0, 10), "azul, rank 2: 0,3 m² mostram 2 folhas");
            Assert.IsFalse(GlassRack.IsShown(glass, 0, 1), "rubi sem estoque");
            Assert.IsTrue(GlassRack.IsShown(glass, 1, 19), "claro cheio, rank 7");
        }
    }
}
