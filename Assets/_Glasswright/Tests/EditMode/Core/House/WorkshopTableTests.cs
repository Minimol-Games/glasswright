using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C02, C13 · o cartão, os painéis e as pranchas da oficina (HTML: NV.v, me.sync e me.GWpanels).</summary>
    public sealed class WorkshopTableTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState NewGame() => NewGameFactory.Create(C);

        private static GameState WithOrder(string id, OrderKind kind, PanelsLocation panels = PanelsLocation.None)
        {
            var s = NewGame();
            s.CurrentOrder = id;
            s.CurrentKind = kind;
            s.Panels = panels;
            return s;
        }

        private static GalleryBoard Board(BoardStage stage) => new GalleryBoard { StainedGlass = "V07", Stage = stage };

        [Test]
        public void Of_NewGame_ShowsTheFirstOrdersCartoon()
        {
            var table = WorkshopTable.Of(NewGame(), C);
            Assert.AreEqual(C.OrderStainedGlass("E01"), table.StainedGlass);
            Assert.IsNull(table.Order);
            Assert.IsFalse(table.PanelsOnTable);
            Assert.IsFalse(table.NotMeasured);
            Assert.AreEqual(0, table.Boards);
        }

        [Test]
        public void Of_NoOrder_KeepsTheLastDelivered()
        {
            var s = NewGame();
            s.Orders["E01"] = s.Orders["E02"] = OrderStage.Delivered;
            Assert.AreEqual(C.OrderStainedGlass("E02"), WorkshopTable.Of(s, C).StainedGlass);
        }

        [TestCase(OrderKind.City, false, true)]
        [TestCase(OrderKind.City, true, false)]
        [TestCase(OrderKind.Letter, false, false)]
        public void Of_Order_KnowsIfItWasMeasured(OrderKind kind, bool measured, bool missing)
        {
            var s = WithOrder("E02", kind);
            s.Measured = measured;
            var table = WorkshopTable.Of(s, C);
            Assert.AreEqual("E02", table.Order);
            Assert.AreEqual(missing, table.NotMeasured);
        }

        [TestCase(PanelsLocation.None, false)]
        [TestCase(PanelsLocation.Table, true)]
        [TestCase(PanelsLocation.Yard, false)]
        public void Of_Order_HasItsPanelsWhileTheyAreOnTheTable(PanelsLocation panels, bool shown) =>
            Assert.AreEqual(shown, WorkshopTable.Of(WithOrder("E01", OrderKind.City, panels), C).PanelsOnTable);

        [TestCase(BoardStage.Card, false)]
        [TestCase(BoardStage.Built, true)]
        [TestCase(BoardStage.Crate, false)]
        public void Of_GalleryBoard_ShowsItsPanelsWhenBuilt(BoardStage stage, bool shown)
        {
            var s = NewGame();
            s.ActiveBoard = Board(stage);
            var table = WorkshopTable.Of(s, C);
            Assert.AreEqual("V07", table.StainedGlass);
            Assert.IsNull(table.Order);
            Assert.AreEqual(shown, table.PanelsOnTable);
        }

        [TestCase(BoardStage.Card, "E01")]
        [TestCase(BoardStage.Built, null)]
        public void Of_OrderAndBoard_TheOrderComesFirst_UnlessTheBoardIsBuilt(BoardStage stage, string order)
        {
            var s = WithOrder("E01", OrderKind.City);
            s.ActiveBoard = Board(stage);
            Assert.AreEqual(order, WorkshopTable.Of(s, C).Order);
        }

        [TestCase(0, false, 0)]
        [TestCase(2, false, 2)]
        [TestCase(2, true, 3)]
        [TestCase(3, true, 3)]
        public void Of_Boards_CountsTheRackAndTheTable(int rack, bool active, int expected)
        {
            var s = NewGame();
            for (var i = 0; i < rack; i++) s.BoardRack.Add(Board(BoardStage.Card));
            if (active) s.ActiveBoard = Board(BoardStage.Card);
            Assert.AreEqual(expected, WorkshopTable.Of(s, C).Boards);
        }
    }
}
