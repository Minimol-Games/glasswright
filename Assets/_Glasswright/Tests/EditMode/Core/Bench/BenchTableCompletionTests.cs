using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · a mesa completa (HTML: _checarMarcos e o passo da mesa): com a última peça o relógio tCompleto começa e
    /// anda com o passo; o vitral inteiro aparece com K2(tCompleto / ,6) (de uma vez no movimento reduzido) e o florescer
    /// com min(,42, ,42·acesa), acesa = tCompleto / ,6.
    /// </summary>
    public sealed class BenchTableCompletionTests
    {
        private static BenchTable Table()
        {
            var glass = HtmlWindows.Get("V04");
            return new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, Rotation = false, Flips = false, ReducedMotion = true });
        }

        private static void PlaceAll(BenchTable table)
        {
            foreach (var p in table.Pieces)
            {
                table.MoveTo(p, p.Target);
                Assert.IsTrue(table.TrySnap(p));
            }
        }

        [Test]
        public void CompleteTime_Unfinished_NotStartedAndTheStepDoesNothing()
        {
            var table = Table();
            Assert.AreEqual(-1, table.CompleteTime);
            table.AdvanceCompletion(1);
            Assert.AreEqual(-1, table.CompleteTime);
            Assert.AreEqual(0, table.CompletionGlow);
        }

        [Test]
        public void CompleteTime_LastPiece_StartsAtZeroAndAdvances()
        {
            var table = Table();
            PlaceAll(table);
            Assert.AreEqual(0, table.CompleteTime);
            table.AdvanceCompletion(.15);
            table.AdvanceCompletion(.15);
            Assert.AreEqual(.3, table.CompleteTime, 1e-12);
            Assert.AreEqual(.5, table.CompletionGlow, 1e-12);
            table.AdvanceCompletion(5);
            Assert.AreEqual(1, table.CompletionGlow);
        }

        [TestCase(0, false, 0)]
        [TestCase(.15, false, .0625)]
        [TestCase(.3, false, .5)]
        [TestCase(.6, false, 1)]
        [TestCase(2, false, 1)]
        [TestCase(0, true, 1)]
        public void ArtAlpha_K2OfTheTimeOver06(double time, bool reduced, double expected) =>
            Assert.AreEqual(expected, TableCompletion.ArtAlpha(time, reduced), 1e-12);

        [Test]
        public void ArtAlpha_NotComplete_Zero() =>
            Assert.AreEqual(0, TableCompletion.ArtAlpha(-1, true));

        [TestCase(0, 0)]
        [TestCase(.5, .21)]
        [TestCase(1, .42)]
        public void BloomAlpha_042TimesTheGlow(double glow, double expected) =>
            Assert.AreEqual(expected, TableCompletion.BloomAlpha(glow), 1e-12);

        [Test]
        public void BloomAlpha_LowPower_Is60Percent() =>
            Assert.AreEqual(.42 * .6, TableCompletion.BloomAlpha(1, true), 1e-12);

        [Test]
        public void Glow_TimeOver06Clamped()
        {
            Assert.AreEqual(0, TableCompletion.Glow(-1));
            Assert.AreEqual(1.0 / 3, TableCompletion.Glow(.2), 1e-12);
            Assert.AreEqual(1, TableCompletion.Glow(3));
        }
    }
}
