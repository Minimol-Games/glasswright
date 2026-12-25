using Glasswright.Core.Counter;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Counter
{
    /// <summary>E02 · os casos do balcão da Glass Co. que dizem a regra pelo nome; o resto está em GlassCounterGoldenTests.</summary>
    public sealed class GlassCounterTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState Shop(int coins)
        {
            var s = NewGameFactory.Create(C);
            s.Coins = coins;
            return s;
        }

        [Test]
        public void Open_FirstVisit_WelcomesInThreeLines()
        {
            var counter = new GlassCounter(Shop(100), C);
            Assert.AreEqual(HaleLine.Welcome1, counter.Speech.Line);
            counter.Talk();
            counter.Talk();
            Assert.AreEqual(HaleLine.Welcome3, counter.Speech.Line);
            Assert.IsFalse(counter.HasMoreToSay);
        }

        [Test]
        public void Open_OrderShortOfGlass_PutsTheMissingAmountOnTheTray()
        {
            var s = Shop(900);
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Glass.Guarded.Add("E03");
            var counter = new GlassCounter(s, C);
            var family = GlassSheets.Families[counter.Sheet];
            Assert.Greater(C.GlassNeed("E03").Get(family), 0);
            Assert.AreEqual(System.Math.Min(1, C.GlassNeed("E03").Get(family)), counter.SquareMeters, 1e-9);
        }

        [Test]
        public void Leave_WithLinesInTheBook_AsksFirst_AndKeepsThemForNextTime()
        {
            var s = Shop(500);
            var counter = new GlassCounter(s, C);
            counter.Add();
            counter.Back();
            Assert.IsFalse(counter.HasLeft);
            Assert.AreEqual(CounterLevel.Leaving, counter.Level);
            counter.Answer(false);
            Assert.IsTrue(counter.HasLeft);
            Assert.AreEqual(500, s.Coins);
            Assert.AreEqual(1, s.OrderBook.Count);
            Assert.AreEqual(HaleLine.BackToTheList, new GlassCounter(s, C).Speech.Line);
        }

        [Test]
        public void Open_ToolBoughtSinceLastVisit_LeavesTheBook()
        {
            var s = Shop(500);
            s.OrderBook.Add(new OrderBookLine { ToolId = "L04" });
            s.OwnedTools.Add("L04");
            Assert.IsEmpty(new GlassCounter(s, C).Book);
        }

        [Test]
        public void Rack_HasEverySheetOnce_FamilyByFamily()
        {
            CollectionAssert.AreEqual(new[] { 0, 7, 12, 1, 2, 10, 3, 11, 4, 5, 6, 9, 8, 13 }, GlassSheets.Rack);
        }
    }
}
