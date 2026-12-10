using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cutting;
using Glasswright.Core.Bench.Cuts;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench.Cutting
{
    /// <summary>
    /// D02 · a mesa de corte (HTML: gw10_mesaCorte): cor por cor, escolher a folha, riscar, destacar e o monte; "A casa
    /// corta"; levar para a bancada.
    /// </summary>
    public sealed class CuttingTableTests
    {
        private static IEnumerable<CutPattern> Patterns(params (ColorFamily Family, int Count)[] groups)
        {
            var i = 0;
            foreach (var (family, count) in groups)
                for (var k = 0; k < count; k++, i++)
                    yield return new CutPattern(i, family, 100 + i, new double4(0, 0, 10 + i, 12 + i));
        }

        private static CuttingTable Table(bool reduced = false, IReadOnlyDictionary<ColorFamily, int> chosen = null) =>
            new CuttingTable(Patterns((ColorFamily.Blues, 3), (ColorFamily.Reds, 7), (ColorFamily.Yellows, 12)), chosen,
                reduced);

        private static void Run(CuttingTable table, double seconds)
        {
            for (var t = 0.0; t < seconds; t += 1 / 60.0) table.Update(1 / 60.0);
        }

        [Test]
        public void Families_InTheTableOrder_OnlyThoseWithPieces()
        {
            var table = Table();
            CollectionAssert.AreEqual(new[] { ColorFamily.Yellows, ColorFamily.Reds, ColorFamily.Blues }, table.Families);
            Assert.AreEqual(ColorFamily.Yellows, table.Family);
            Assert.AreEqual(CuttingPhase.Choose, table.Phase);
        }

        [Test]
        public void Chosen_StartsWithTheOrderSheets_DefaultCathedral()
        {
            var table = Table(chosen: new Dictionary<ColorFamily, int> { [ColorFamily.Reds] = 2 });
            Assert.AreEqual(2, table.Chosen(ColorFamily.Reds));
            Assert.AreEqual(0, table.Chosen(ColorFamily.Yellows));
        }

        [TestCase(3, 1)]
        [TestCase(7, 2)]
        [TestCase(12, 3)]
        public void Pens_ByPatternCount(int patterns, int pens)
        {
            // HTML: np = n > 10 ? 3 : n > 5 ? 2 : 1.
            var table = new CuttingTable(Patterns((ColorFamily.Greens, patterns)), null, false);
            Assert.AreEqual(pens, table.Pens);
            Assert.AreEqual(1 % pens, table.PenOf(1));
        }

        [TestCase(false, 12, 1.28)]
        [TestCase(false, 40, 1.52)]
        [TestCase(true, 12, .4)]
        public void Score_Duration_FollowsTheHtml(bool reduced, int patterns, double expected)
        {
            // HTML: dur = mov ? ,4 : min(2,6, ,8 + ,12·ceil(n / np)), n até 16 na folha.
            var table = new CuttingTable(Patterns((ColorFamily.Greens, patterns)), null, reduced);
            table.Score();
            Assert.AreEqual(CuttingPhase.Scoring, table.Phase);
            Assert.AreEqual(expected, table.ScoreDuration, 1e-12);
        }

        [Test]
        public void Choose_OnlyBeforeScoring()
        {
            var table = Table();
            table.Choose(1);
            Assert.AreEqual(1, table.Chosen(ColorFamily.Yellows));
            table.Score();
            table.Choose(2);
            Assert.AreEqual(1, table.Chosen(ColorFamily.Yellows), "a folha não muda depois de riscar");
        }

        [Test]
        public void Cycle_WrapsAroundTheThreeSheets()
        {
            var table = Table();
            table.Cycle(-1);
            Assert.AreEqual(2, table.Chosen(ColorFamily.Yellows));
            table.Cycle(1);
            Assert.AreEqual(0, table.Chosen(ColorFamily.Yellows));
        }

        [Test]
        public void ScoreThenBreak_FallsStaggered_ThenNextFamily()
        {
            var table = Table();
            table.Score();
            Run(table, 1.29);
            Assert.AreEqual(CuttingPhase.Scored, table.Phase);
            Assert.AreEqual(1, table.ScoreProgress);
            Run(table, .2);
            Assert.AreEqual(CuttingPhase.Breaking, table.Phase);
            Assert.AreEqual(12, table.Falls.Count);
            // HTML: t = −j·pas, pas = min(,05, 1,1 / n): cada molde sai ,05 s depois do anterior.
            Assert.AreEqual(.05, table.Falls[0] - table.Falls[1], 1e-9);
            Run(table, 2);
            Assert.IsTrue(table.IsDone(ColorFamily.Yellows));
            Assert.AreEqual(12, table.Pile(ColorFamily.Yellows));
            Assert.AreEqual(ColorFamily.Reds, table.Family);
            Assert.AreEqual(CuttingPhase.Choose, table.Phase);
            Assert.IsEmpty(table.Falls);
        }

        [Test]
        public void Step_SkipsTheCutFamilies()
        {
            var table = Table(reduced: true);
            table.Score();
            Run(table, 1);
            Assert.AreEqual(ColorFamily.Reds, table.Family);
            table.Step(-1);
            Assert.AreEqual(ColorFamily.Blues, table.Family, "pula os amarelos, já cortados");
            table.Select(0);
            Assert.AreEqual(ColorFamily.Blues, table.Family, "não escolhe uma cor cortada");
        }

        [Test]
        public void AllFamilies_Done_ThenConfirmFinishesAndCloses()
        {
            var table = Table(reduced: true);
            for (var i = 0; i < 3; i++)
            {
                table.Confirm();
                Run(table, 1);
            }
            Assert.AreEqual(CuttingPhase.Done, table.Phase);
            Assert.IsFalse(table.Finished);
            Assert.IsFalse(table.CanHouseCut);
            table.Confirm();
            Assert.IsTrue(table.Finished);
            Run(table, .1);
            Assert.IsTrue(table.Closed);
        }

        [Test]
        public void HouseCut_CutsTheRestWithTheSheetsAsTheyAre()
        {
            var table = Table(chosen: new Dictionary<ColorFamily, int> { [ColorFamily.Blues] = 1 });
            table.Choose(2);
            table.HouseCut();
            Assert.AreEqual(CuttingPhase.Done, table.Phase);
            Assert.IsTrue(table.Finished);
            Assert.AreEqual(7, table.Pile(ColorFamily.Reds));
            CollectionAssert.AreEquivalent(new Dictionary<ColorFamily, int>
            {
                [ColorFamily.Yellows] = 2, [ColorFamily.Reds] = 0, [ColorFamily.Blues] = 1,
            }, table.Sheets);
            // HTML: saida > ,45 fecha; o alfa é 1 − saida / ,45.
            Run(table, .3);
            Assert.IsFalse(table.Closed);
            Assert.AreEqual(.3 / .45, table.Closing.Value, .04);
            Run(table, .2);
            Assert.IsTrue(table.Closed);
        }

        [Test]
        public void Opening_TakesPoint35Seconds()
        {
            var table = Table();
            table.Update(.035);
            Assert.AreEqual(.1, table.Opening, 1e-9);
            Run(table, .4);
            Assert.AreEqual(1, table.Opening);
        }

        [Test]
        public void Update_CapsTheStepAtFiftyMilliseconds()
        {
            var table = Table();
            table.Update(1);
            Assert.AreEqual(.05 / .35, table.Opening, 1e-9);
        }

        [Test]
        public void FallPoint_ArcsAndShrinksIntoThePile()
        {
            var from = new double2(700, 300);
            var pile = CuttingTable.PileCenter(1, 3);
            Assert.AreEqual(new double2(520 + 320 + 60, 930), pile);
            var (start, s0) = CuttingTable.FallPoint(0, from, pile);
            Assert.AreEqual(from, start);
            Assert.AreEqual(1, s0);
            var (mid, _) = CuttingTable.FallPoint(.5, from, pile);
            Assert.AreEqual(700 + 200 * .25 - 30, mid.x, 1e-9);
            Assert.AreEqual(300 + 630 * .25 - 40, mid.y, 1e-9);
            var (end, s1) = CuttingTable.FallPoint(1, from, pile);
            Assert.AreEqual(pile.x, end.x, 1e-9);
            Assert.AreEqual(pile.y, end.y, 1e-9);
            Assert.AreEqual(.45, s1, 1e-12);
        }
    }
}
