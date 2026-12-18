using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D11 · a barra do topo da mesa (HTML: .t06-topo, Y2 e T2): o contador e o relógio.</summary>
    public sealed class TableTopBarTests
    {
        private static BenchTable Table(int partial)
        {
            var glass = HtmlWindows.Get("V01");
            return new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, PieceSeed = 7, PartialPercent = partial, ReducedMotion = true });
        }

        [Test]
        public void Counter_NewTable_NothingPlacedOfAllPieces()
        {
            var table = Table(0);
            var c = TableTopBar.Counter(table);
            Assert.AreEqual(0, c.Placed);
            Assert.AreEqual(table.Pieces.Count, c.Total);
            Assert.AreEqual(0, c.Fixed);
        }

        [Test]
        public void Counter_PartialRestore_CountsTheFixedAsPlacedAndAlreadyInPlace()
        {
            // HTML: contador(v.feitas + A, v.pecas.length) e jaNoLugar(A), A = as peças fixas.
            var table = Table(30);
            var fixedPieces = table.Pieces.Count(p => p.Fixed);
            Assert.Greater(fixedPieces, 0);
            table.PlaceDirect(table.Pieces.First(p => !p.Placed));
            var c = TableTopBar.Counter(table);
            Assert.AreEqual(fixedPieces + 1, c.Placed);
            Assert.AreEqual(fixedPieces, c.Fixed);
            Assert.AreEqual(table.Pieces.Count, c.Total);
        }

        [Test]
        public void ToggleClock_FlipsTheSavedFlag()
        {
            var s = new GameState();
            Assert.IsTrue(TableTopBar.ToggleClock(s));
            Assert.IsTrue(s.ClockHidden);
            Assert.IsFalse(TableTopBar.ToggleClock(s));
            Assert.IsFalse(s.ClockHidden);
        }

        [Test]
        public void ClockSeconds_FloorsTheTimer()
        {
            Assert.AreEqual(187, TableTopBar.ClockSeconds(new TableTimer(187.9)));
            Assert.AreEqual(0, TableTopBar.ClockSeconds(new TableTimer()));
        }
    }
}
