using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>E06 · a estante de pranchas (HTML: SCR.pran).</summary>
    public sealed class BoardShelfTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState NewGame()
        {
            var s = NewGameFactory.Create(C);
            GlassFlow.Init(s, C);
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            return s;
        }

        private static GalleryBoard Board(string glass, bool debited = false) => new GalleryBoard
        {
            StainedGlass = glass, Cut = "classico", Size = 48, Scale = "real", Pieces = 48, Value = 55, Debited = debited,
            Need = new GlassAmounts().Set("rb", 0.4),
        };

        private static BoardShelfPlace PlaceOf(GameState s, GalleryBoard board) =>
            new BoardShelf(s, C).Items.Single(i => i.Board == board).Place;

        [Test]
        public void NewGame_HasOnlyTheNewBoard_WithTheFolderClosed()
        {
            var shelf = new BoardShelf(NewGame(), C);
            Assert.IsTrue(shelf.Items.Single().IsNew);
            Assert.IsFalse(shelf.FolderOpen);
        }

        [TestCase(OrderStage.Letter, false)]
        [TestCase(OrderStage.Delivered, false)]
        [TestCase(OrderStage.Accepted, true)]
        [TestCase(OrderStage.Built, true)]
        public void Order_AppearsOnlyWhileInProgress(OrderStage stage, bool shown)
        {
            var s = NewGame();
            s.CurrentOrder = "E03";
            s.Orders["E03"] = stage;
            Assert.AreEqual(shown, new BoardShelf(s, C).Items.Any(i => i.OrderId == "E03"));
        }

        [TestCase(false, false, BoardShelfPlace.MeasureFirst)]
        [TestCase(true, false, BoardShelfPlace.OnTable)]
        [TestCase(true, true, BoardShelfPlace.OrderBuilt)]
        public void Order_SaysItsStep(bool measured, bool built, BoardShelfPlace expected)
        {
            var s = NewGame();
            s.CurrentOrder = "E03";
            s.Orders["E03"] = OrderStage.Accepted;
            s.Measured = measured;
            s.Built = built;
            var shelf = new BoardShelf(s, C);
            Assert.AreEqual(expected, shelf.Current.Place);
            Assert.AreEqual(69, shelf.OrderPieces("E03"), "a coruja do HTML");
        }

        [Test]
        public void Items_OrderTableRackAndNew_UntilTheRackIsFull()
        {
            var s = NewGame();
            s.CurrentOrder = "E03";
            s.Orders["E03"] = OrderStage.Accepted;
            s.ActiveBoard = Board("V01");
            s.BoardRack.Add(Board("V02"));
            var items = new BoardShelf(s, C).Items;
            Assert.AreEqual("E03", items[0].OrderId);
            CollectionAssert.AreEqual(new[] { "V01", "V02", null }, items.Skip(1).Select(i => i.StainedGlass));
            Assert.IsTrue(items[1].CanGoToTheTable);
            Assert.IsTrue(items[2].OnTheRack);
            Assert.IsTrue(items[3].IsNew);
            s.BoardRack.Add(Board("V04"));
            Assert.IsFalse(new BoardShelf(s, C).Items.Any(i => i.IsNew), "três com a da mesa");
        }

        [TestCase(BoardStage.Card, BoardShelfPlace.OnTable, 0)]
        [TestCase(BoardStage.Built, BoardShelfPlace.ReadyForTheCrate, 48)]
        [TestCase(BoardStage.Crate, BoardShelfPlace.InTheCrate, 48)]
        public void BoardOnTheTable_SaysItsStage(BoardStage stage, BoardShelfPlace expected, int pieces)
        {
            var s = NewGame();
            var board = s.ActiveBoard = Board("V01");
            board.Stage = stage;
            Assert.AreEqual(expected, PlaceOf(s, board));
            Assert.AreEqual(pieces, new BoardShelf(s, C).PiecesDone(board));
            Assert.AreEqual(stage == BoardStage.Card, new BoardShelf(s, C).Current.CanGoToTheTable);
        }

        [Test]
        public void BoardOnTheRack_SaysWhereItsGlassIs()
        {
            var s = NewGame();
            var board = Board("V01");
            s.BoardRack.Add(board);
            Assert.AreEqual(BoardShelfPlace.ShortOfGlass, PlaceOf(s, board));
            s.Glass.Ordered = new GlassAmounts().Set("rb", 0.4);
            Assert.AreEqual(BoardShelfPlace.GlassOnTheWay, PlaceOf(s, board));
            s.Glass.Ordered = null;
            s.Glass.Stock.Set("rb", 0.4);
            Assert.AreEqual(BoardShelfPlace.GlassArrived, PlaceOf(s, board));
            board.Debited = true;
            Assert.AreEqual(BoardShelfPlace.WaitingForTheTable, PlaceOf(s, board));
        }

        [Test]
        public void Percent_CountsThePlacedPieces_AndUndoForgetsTheTable()
        {
            var s = NewGame();
            var board = Board("V01", true);
            s.BoardRack.Add(board);
            var table = new BenchTableSave();
            for (var i = 0; i < 48; i++) table.Pieces.Add(new SavedPiece { Placed = i < 6 });
            s.GalleryTables[board.Key] = new BenchOrderRecord { Table = table };
            var shelf = new BoardShelf(s, C);
            Assert.AreEqual(13, shelf.Percent(board), "12,5 sobe, como o Math.round do JS");
            Assert.AreEqual(6, shelf.PiecesDone(board));
            Assert.IsTrue(GalleryFlow.RackUndo(s, 0));
            CollectionAssert.IsEmpty(s.GalleryTables);
        }

        [TestCase(48, 0)]
        [TestCase(60, 0)]
        [TestCase(61, 1)]
        [TestCase(200, 2)]
        [TestCase(320, 3)]
        [TestCase(450, 4)]
        [TestCase(451, 5)]
        public void SizeName_GrowsWithThePieces(int pieces, int expected) => Assert.AreEqual(expected, BoardShelf.SizeNameIndex(pieces));

        [Test]
        public void Selection_StaysInsideTheList()
        {
            var s = NewGame();
            s.BoardRack.Add(Board("V01", true));
            s.BoardRack.Add(Board("V02", true));
            var shelf = new BoardShelf(s, C);
            shelf.Move(-1);
            Assert.AreEqual(0, shelf.Selected);
            shelf.Move(1);
            shelf.Move(1);
            shelf.Move(1);
            Assert.IsTrue(shelf.Current.IsNew);
            GalleryFlow.RackUndo(s, 0);
            Assert.AreEqual(1, shelf.Selected);
        }
    }
}
