using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>E04 · o catálogo de discos por correspondência (HTML: SCR.discos).</summary>
    public sealed class RecordCatalogueTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private GameState _s;

        [SetUp]
        public void SetUp()
        {
            _s = NewGameFactory.Create(C);
            _s.Coins = 60;
        }

        private RecordCatalogue Open(string id = null) => new RecordCatalogue(_s, C, id);

        private static void Press(RecordCatalogue c, params CatalogueKey[] keys)
        {
            foreach (var k in keys) c.Press(k);
        }

        [Test]
        public void Open_NewGame_StartsOnTheFirstRecord()
        {
            var c = Open();
            Assert.AreEqual(12, c.Records.Count);
            Assert.AreEqual("padaria", c.Selected);
            Assert.AreEqual(0, c.Page);
            Assert.AreEqual(2, c.PageCount);
        }

        [Test]
        public void Open_FirstOwnedAndSecondOrdered_StartsOnTheThird()
        {
            _s.OwnedRecords.Add("padaria");
            _s.OrderedRecords.Add(new RecordOrder { RecordId = "sala", ArrivalDay = 3 });
            Assert.AreEqual("biblioteca", Open().Selected);
        }

        [Test]
        public void Open_OnAVacantSlot_StartsOnThatRecord_ButNotOutsideTheDemo()
        {
            Assert.AreEqual("sala", Open("sala").Selected);
            Assert.AreEqual("padaria", Open("farol").Selected);
        }

        [Test]
        public void Open_EverythingOwned_StartsOnTheFirst()
        {
            foreach (var id in C.Records.Where(C.RecordForSale)) _s.OwnedRecords.Add(id);
            Assert.AreEqual("padaria", Open().Selected);
        }

        [Test]
        public void Arrows_WalkTheRecords_AndTurnThePageOnTheSameRow()
        {
            var c = Open();
            Press(c, CatalogueKey.Up);
            Assert.AreEqual(c.Records[0], c.Selected);
            Press(c, CatalogueKey.Down, CatalogueKey.Down, CatalogueKey.Right);
            Assert.AreEqual(c.Records[8], c.Selected);
            Assert.AreEqual(1, c.Page);
            Press(c, CatalogueKey.Right);
            Assert.AreEqual(c.Records[8], c.Selected);
            Press(c, CatalogueKey.Left);
            Assert.AreEqual(c.Records[2], c.Selected);
            Press(c, CatalogueKey.Down, CatalogueKey.Down, CatalogueKey.Down, CatalogueKey.Down);
            Assert.AreEqual(1, c.Page, "a seta passa sozinha para a outra página");
        }

        [Test]
        public void Confirm_NotesTheRecord_AndAgainCrossesItOut()
        {
            var c = Open();
            Press(c, CatalogueKey.Confirm);
            CollectionAssert.AreEqual(new[] { "padaria" }, c.Coupon);
            Assert.AreEqual(CatalogueRecordState.OnCoupon, c.StateOf("padaria"));
            Assert.AreEqual(C.RecordPrice("padaria"), c.Total);
            Press(c, CatalogueKey.Confirm);
            Assert.IsEmpty(c.Coupon);
        }

        [Test]
        public void Note_OwnedOrderedOrOutsideTheDemo_DoesNothing()
        {
            _s.OwnedRecords.Add("padaria");
            _s.OrderedRecords.Add(new RecordOrder { RecordId = "sala", ArrivalDay = 3 });
            var c = Open();
            foreach (var id in new[] { "padaria", "sala", "farol" })
            {
                c.Select(id);
                c.Note();
            }
            Assert.IsEmpty(c.Coupon);
        }

        [Test]
        public void Post_PaysFromTheTin_AndTheRecordsAreOnTheWay()
        {
            var c = Open();
            Press(c, CatalogueKey.Confirm, CatalogueKey.Down, CatalogueKey.Confirm, CatalogueKey.Post);
            Assert.AreEqual(30, _s.Coins);
            CollectionAssert.AreEqual(new[] { "padaria", "sala" }, c.Receipt.RecordIds);
            Assert.AreEqual(30, c.Receipt.Total);
            Assert.AreEqual(RecordsFlow.ArrivalDay(_s, C, _s.Day), c.Receipt.ArrivalDay);
            Assert.AreEqual(CatalogueRecordState.OnTheWay, c.StateOf("sala"));
            Assert.IsEmpty(c.Coupon);
        }

        [Test]
        public void Post_EmptyOrShort_DoesNothing()
        {
            var c = Open();
            Press(c, CatalogueKey.Post);
            Assert.IsNull(c.Receipt);
            _s.Coins = 10;
            Press(c, CatalogueKey.Confirm, CatalogueKey.Post);
            Assert.IsNull(c.Receipt);
            Assert.AreEqual(5, c.Missing);
            Assert.IsFalse(c.CanPost);
            Assert.AreEqual(10, _s.Coins);
        }

        [Test]
        public void Receipt_HoldsTheKeyboard_UntilItIsKept()
        {
            var c = Open();
            Press(c, CatalogueKey.Confirm, CatalogueKey.Post, CatalogueKey.Down, CatalogueKey.SwitchZone);
            Assert.AreEqual("padaria", c.Selected);
            Assert.IsFalse(c.OnCabinet);
            Press(c, CatalogueKey.Back);
            Assert.IsNull(c.Receipt);
            Assert.IsFalse(c.HasLeft, "o Esc só guarda o canhoto");
            Press(c, CatalogueKey.Back);
            Assert.IsTrue(c.HasLeft);
        }

        [Test]
        public void Cabinet_ArrowsReachTheHouseRecord_AndComeBack()
        {
            var c = Open();
            Press(c, CatalogueKey.SwitchZone, CatalogueKey.Down);
            Assert.AreEqual(6, c.CabinetIndex);
            Press(c, CatalogueKey.Down);
            Assert.AreEqual(12, c.CabinetIndex);
            Assert.AreEqual(RecordsFlow.HouseRecord, c.RecordAt(12));
            Press(c, CatalogueKey.Right, CatalogueKey.Down);
            Assert.AreEqual(12, c.CabinetIndex);
            Press(c, CatalogueKey.Up);
            Assert.AreEqual(9, c.CabinetIndex);
            Press(c, CatalogueKey.Up, CatalogueKey.Left);
            Assert.AreEqual(2, c.CabinetIndex);
        }

        [Test]
        public void Cabinet_ConfirmOnAnOwnedRecord_PlaysIt_EvenWithTheNeedleUp()
        {
            _s.OwnedRecords.Add("padaria");
            _s.RecordPlaying = false;
            var c = Open();
            Press(c, CatalogueKey.SwitchZone, CatalogueKey.Right, CatalogueKey.Confirm);
            Assert.IsFalse(_s.RecordPlaying, "a divisória vaga não toca");
            Press(c, CatalogueKey.Left, CatalogueKey.Play);
            Assert.AreEqual("padaria", _s.RecordOnPlatter);
            Assert.IsTrue(_s.RecordPlaying);
        }

        [Test]
        public void Select_FromTheCabinet_GoesBackToTheCatalogue()
        {
            var c = Open();
            Press(c, CatalogueKey.SwitchZone);
            c.Select("sala");
            Assert.IsFalse(c.OnCabinet);
        }

        [Test]
        public void CrossOut_RemovesTheLine()
        {
            var c = Open();
            Press(c, CatalogueKey.Confirm, CatalogueKey.Down, CatalogueKey.Confirm);
            c.CrossOut("padaria");
            CollectionAssert.AreEqual(new[] { "sala" }, c.Coupon);
        }
    }
}
