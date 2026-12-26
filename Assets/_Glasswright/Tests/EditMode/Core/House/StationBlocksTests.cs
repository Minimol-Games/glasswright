using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C01–C03 · estações que só respondem com legenda (HTML: q_ e Mw).</summary>
    public sealed class StationBlocksTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static StationBlock For(GameState s, string room, string station) => StationBlocks.For(s, C, room, station);

        [TestCase(RoomIds.Shop, "porta")]
        [TestCase(RoomIds.Yard, "portao")]
        public void For_DoorAndGate_NothingOutsideUntilTheGlassCoOpens(string room, string station)
        {
            var s = new GameState { Day = 1 };
            Assert.AreEqual(StationBlock.NothingOutside, For(s, room, station));
            s.Orders["E01"] = OrderStage.Delivered;
            Assert.AreEqual(StationBlock.None, For(s, room, station), "a Glass Co. abriu (NV.fornAberto)");
        }

        [TestCase(RoomIds.Shop, "porta")]
        [TestCase(RoomIds.Yard, "portao")]
        public void For_DoorAndGate_OpenWhileATownOrderNeedsTheVisitOrTheFitting(string room, string station)
        {
            var s = new GameState { Day = 1, CurrentOrder = "E01", CurrentKind = OrderKind.City, Accepted = true };
            Assert.AreEqual(StationBlock.None, For(s, room, station), "medir a janela (Ch)");
            s.Measured = true;
            Assert.AreEqual(StationBlock.NothingOutside, For(s, room, station), "medida, na bancada");
            s.Panels = PanelsLocation.Cart;
            Assert.AreEqual(StationBlock.None, For(s, room, station), "caixote na carroça: instalar");
            s.CurrentKind = OrderKind.Letter;
            Assert.AreEqual(StationBlock.NothingOutside, For(s, room, station), "carta vai pela charrete");
        }

        [Test]
        public void For_Mail_OnlyAfterItIsRead()
        {
            var s = new GameState();
            Assert.AreEqual(StationBlock.None, For(s, RoomIds.Shop, "cor"));
            s.MailDone = true;
            Assert.AreEqual(StationBlock.NoNewMail, For(s, RoomIds.Shop, "cor"));
        }

        [Test]
        public void For_Table_FollowsTheOrder()
        {
            var s = new GameState();
            Assert.AreEqual(StationBlock.NoOrderYet, For(s, RoomIds.Workshop, "mesa"));
            s.Accepted = true;
            Assert.AreEqual(StationBlock.MeasureFirst, For(s, RoomIds.Workshop, "mesa"));
            s.Measured = true;
            Assert.AreEqual(StationBlock.None, For(s, RoomIds.Workshop, "mesa"), "vai à bancada");
            s.Built = true;
            s.Panels = PanelsLocation.Table;
            Assert.AreEqual(StationBlock.None, For(s, RoomIds.Workshop, "mesa"), "painéis na mesa: levar ao caixote");
            s.Panels = PanelsLocation.Crate;
            Assert.AreEqual(StationBlock.TableFree, For(s, RoomIds.Workshop, "mesa"));
        }

        [Test]
        public void For_Table_WithAGalleryBoard_IsTheGallerys()
        {
            var s = new GameState { ActiveBoard = new GalleryBoard() };
            Assert.AreEqual(StationBlock.None, For(s, RoomIds.Workshop, "mesa"));

            s.Accepted = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Accepted;
            s.ActiveBoard.Stage = BoardStage.Crate;
            Assert.AreEqual(StationBlock.MeasureFirst, For(s, RoomIds.Workshop, "mesa"), "HTML: NV.galCede");
        }

        [Test]
        public void For_Table_WaitsForTheGlassOfItsOrder()
        {
            // HTML: NV.vidMesaMsg
            var s = NewGameFactory.Create(HtmlContent.Instance);
            GlassFlow.Init(s, HtmlContent.Instance);
            s.GlassMode = GlassMode.On;
            s.CurrentOrder = "E03";
            s.Orders["E03"] = OrderStage.Measured;
            s.Accepted = s.Measured = true;
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            Assert.AreEqual(StationBlock.None, StationBlocks.For(s, HtmlContent.Instance, RoomIds.Workshop, "mesa"), "o vidro dela já foi gasto no aceite");
            s.Glass.AcceptedWithoutGlass = "E03";
            Assert.AreEqual(StationBlock.GlassMissing, StationBlocks.For(s, HtmlContent.Instance, RoomIds.Workshop, "mesa"));
            s.GlassMode = GlassMode.Off;
            Assert.AreEqual(StationBlock.None, StationBlocks.For(s, HtmlContent.Instance, RoomIds.Workshop, "mesa"));
        }

        [Test]
        public void For_GlassRack_OpensAfterTheFirstWindow()
        {
            var s = new GameState();
            Assert.AreEqual(StationBlock.RackBeforeFirstWindow, For(s, RoomIds.Workshop, "vidros"));
            s.Orders["E01"] = OrderStage.Built;
            Assert.AreEqual(StationBlock.None, For(s, RoomIds.Workshop, "vidros"));
        }

        [Test]
        public void For_Crate_FollowsThePanels()
        {
            var s = new GameState();
            Assert.AreEqual(StationBlock.CrateEmptyBeforeBuilt, For(s, RoomIds.Yard, "caixote"));
            s.Panels = PanelsLocation.Yard;
            Assert.AreEqual(StationBlock.None, For(s, RoomIds.Yard, "caixote"));
            s.Panels = PanelsLocation.Crate;
            Assert.AreEqual(StationBlock.None, For(s, RoomIds.Yard, "caixote"));
            s.Panels = PanelsLocation.Cart;
            Assert.AreEqual(StationBlock.CrateOnCart, For(s, RoomIds.Yard, "caixote"));
            s.Panels = PanelsLocation.Installed;
            Assert.AreEqual(StationBlock.CrateEmptyDelivered, For(s, RoomIds.Yard, "caixote"));
        }

        [TestCase(RoomIds.Workshop, "forno")]
        [TestCase(RoomIds.Shop, "lata")]
        [TestCase(RoomIds.Workshop, "cav")]
        public void For_OtherStations_NeverBlock(string room, string station)
        {
            Assert.AreEqual(StationBlock.None, For(new GameState(), room, station));
        }

        [Test]
        public void DimsTheLabel_OnlyTheBlockedTableAndGlassRack()
        {
            var s = new GameState();
            Assert.IsTrue(StationBlocks.DimsTheLabel(s, C, RoomIds.Workshop, "mesa"));
            Assert.IsTrue(StationBlocks.DimsTheLabel(s, C, RoomIds.Workshop, "vidros"));
            Assert.IsFalse(StationBlocks.DimsTheLabel(s, C, RoomIds.Yard, "caixote"), "o caixote bloqueia sem apagar");
            s.Orders["E01"] = OrderStage.Built;
            Assert.IsFalse(StationBlocks.DimsTheLabel(s, C, RoomIds.Workshop, "vidros"));
        }
    }
}
