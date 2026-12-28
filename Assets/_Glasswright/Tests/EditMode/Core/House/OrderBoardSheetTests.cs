using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C01 · os papéis do quadro de encomendas. HTML: ew.</summary>
    public sealed class OrderBoardSheetTests
    {
        private static OrderBoardSheet Of(GameState s) => OrderBoardSheet.Of(s, HtmlContent.Instance);

        [Test]
        public void Of_NewGame_IsEmpty()
        {
            var b = Of(new GameState());
            Assert.IsNull(b.Order);
            Assert.AreEqual(-1, b.Next);
            Assert.AreEqual(0, b.Past.Count);
        }

        [Test]
        public void Of_AcceptedInTown_TheNextStepIsToMeasure()
        {
            var b = Of(new GameState { CurrentOrder = "E01", Accepted = true });
            Assert.AreEqual("E01", b.Order);
            Assert.IsFalse(b.Guarded);
            Assert.IsFalse(b.ByLetter);
            CollectionAssert.AreEqual(new[] { false, false, false, false }, b.Done);
            Assert.AreEqual(0, b.Next);
        }

        [Test]
        public void Of_ByLetter_IsAlreadyMeasured()
        {
            var b = Of(new GameState { CurrentOrder = "E03", Accepted = true });
            Assert.IsTrue(b.ByLetter);
            Assert.IsTrue(b.Done[0], "HTML: !!de.measured || gwPost");
            Assert.AreEqual(1, b.Next);
        }

        [TestCase(PanelsLocation.Table, true, false, false, 2)]
        [TestCase(PanelsLocation.Yard, true, false, false, 2)]
        [TestCase(PanelsLocation.Crate, true, false, false, 2)]
        [TestCase(PanelsLocation.Cart, true, true, false, 3)]
        [TestCase(PanelsLocation.Installed, true, true, true, -1)]
        public void Of_ThePanelsMoveOn_TheStepsFollow(PanelsLocation panels, bool built, bool shipped, bool installed, int next)
        {
            var b = Of(new GameState
            {
                CurrentOrder = "E01", Accepted = true, Measured = true, Panels = panels, Built = built, Shipped = shipped,
                Installed = installed,
            });
            CollectionAssert.AreEqual(new[] { true, true, shipped, installed }, b.Done);
            Assert.AreEqual(next, b.Next);
        }

        [Test]
        public void Of_GuardedLetter_WaitsForTheFirstFamilyThenIsReady()
        {
            var c = HtmlContent.Instance;
            var s = new GameState { GlassMode = GlassMode.On, Glass = new GlassState() };
            s.Glass.Guarded.Add("E03");
            var b = Of(s);
            Assert.AreEqual("E03", b.Order);
            Assert.IsTrue(b.Guarded);
            Assert.AreEqual(-1, b.Next, "a carta guardada não tem andamento");
            var need = c.GlassNeed("E03");
            string first = null;
            foreach (var f in need.Families) { first ??= f; s.Glass.Stock.Set(f, need.Get(f)); }
            Assert.AreEqual(first, b.WaitingFor);

            Assert.IsNull(Of(s).WaitingFor, "o vidro chegou: VIDRO PRONTO");
        }

        [Test]
        public void Of_OrderInProgress_HidesTheGuardedLetter()
        {
            var s = new GameState { CurrentOrder = "E02", Accepted = true, GlassMode = GlassMode.On, Glass = new GlassState() };
            s.Glass.Guarded.Add("E03");
            var b = Of(s);
            Assert.AreEqual("E02", b.Order);
            Assert.IsFalse(b.Guarded);
            Assert.IsNull(b.WaitingFor);
        }

        [Test]
        public void Of_Delivered_KeepsTheLastTwoNewestFirst()
        {
            var s = new GameState();
            foreach (var id in new[] { "E01", "E02", "E03" }) s.Orders[id] = OrderStage.Delivered;
            CollectionAssert.AreEqual(new[] { "E03", "E02" }, Of(s).Past);
        }
    }
}
