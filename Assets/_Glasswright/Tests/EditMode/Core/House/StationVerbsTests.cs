using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C01–C03 · verbos das estações que mudam com o estado (HTML: GWverboCasa).</summary>
    public sealed class StationVerbsTests
    {
        private static StationVerb For(GameState s, string room, string station) =>
            StationVerbs.For(s, HtmlContent.Instance, room, station);

        [Test]
        public void For_CoveredStation_PullsTheSheet()
        {
            var s = new GameState();
            s.Sheets["mesa"] = 1;
            Assert.AreEqual(StationVerb.PullSheet, For(s, RoomIds.Workshop, "mesa"));
            s.Sheets["mesa"] = 0;
            Assert.AreNotEqual(StationVerb.PullSheet, For(s, RoomIds.Workshop, "mesa"));
        }

        [Test]
        public void For_Table_FollowsTheOrderAndThePanels()
        {
            var s = new GameState();
            Assert.AreEqual(StationVerb.SeeWhatsMissing, For(s, RoomIds.Workshop, "mesa"), "sem encomenda (GWbloqMesa)");
            s.Accepted = true;
            s.Measured = true;
            Assert.AreEqual(StationVerb.BuildTheWindow, For(s, RoomIds.Workshop, "mesa"));
            s.Built = true;
            s.Panels = PanelsLocation.Table;
            Assert.AreEqual(StationVerb.TakeToTheCrate, For(s, RoomIds.Workshop, "mesa"));
            s.Panels = PanelsLocation.Crate;
            Assert.AreEqual(StationVerb.SeeWhatsMissing, For(s, RoomIds.Workshop, "mesa"), "mesa livre");
        }

        [Test]
        public void For_TableWithAGalleryBoard_FollowsTheBoard()
        {
            // HTML: NV.galVerbo
            var s = new GameState { ActiveBoard = new GalleryBoard() };
            Assert.AreEqual(StationVerb.BuildTheGalleryWindow, For(s, RoomIds.Workshop, "mesa"));
            s.ActiveBoard.Stage = BoardStage.Built;
            Assert.AreEqual(StationVerb.TakeToTheCrate, For(s, RoomIds.Workshop, "mesa"));

            // HTML: NV.galCede, a encomenda medida vem primeiro quando a prancha já está no caixote.
            s.Accepted = s.Measured = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Measured;
            s.ActiveBoard.Stage = BoardStage.Crate;
            Assert.AreEqual(StationVerb.BuildTheWindow, For(s, RoomIds.Workshop, "mesa"));
            s.ActiveBoard.Stage = BoardStage.Card;
            Assert.AreEqual(StationVerb.BuildTheGalleryWindow, For(s, RoomIds.Workshop, "mesa"));
        }

        [Test]
        public void For_YardWithTheGalleryPanel_PacksAndSendsToBath()
        {
            // HTML: NV.galVerbo
            var s = new GameState { ActiveBoard = new GalleryBoard(), CurrentOrder = "E01", Panels = PanelsLocation.Yard };
            Assert.AreEqual(StationVerb.PackEverything, For(s, RoomIds.Yard, "caixote"), "prancha por montar não ocupa o caixote");
            s.ActiveBoard.Stage = BoardStage.Built;
            Assert.AreEqual(StationVerb.PackForBath, For(s, RoomIds.Yard, "caixote"));
            Assert.AreEqual(StationVerb.Look, For(s, RoomIds.Yard, "carroca"));
            s.ActiveBoard.Stage = BoardStage.Crate;
            Assert.AreEqual(StationVerb.SeeTheCrate, For(s, RoomIds.Yard, "caixote"));
            Assert.AreEqual(StationVerb.SendToBath, For(s, RoomIds.Yard, "carroca"));
            s.Glass = new GlassState { Cargo = new GlassAmounts().Set("az", 0.2) };
            Assert.AreEqual(StationVerb.Look, For(s, RoomIds.Yard, "carroca"), "primeiro o vidro");
        }

        [Test]
        public void For_YardCrate_FollowsTheExpedition()
        {
            // HTML: ln("expedicao") "Embalar tudo de uma vez" (step 0) e hLoad, com o verbo pela carta (de.kind).
            var s = new GameState { CurrentOrder = "E01", Panels = PanelsLocation.Yard };
            Assert.AreEqual(StationVerb.PackEverything, For(s, RoomIds.Yard, "caixote"));
            s.Panels = PanelsLocation.Crate;
            Assert.AreEqual(StationVerb.LoadTheCart, For(s, RoomIds.Yard, "caixote"));
            s.CurrentOrder = "E03";
            Assert.AreEqual(StationVerb.SendWithTobin, For(s, RoomIds.Yard, "caixote"), "encomenda por carta");
            s.Panels = PanelsLocation.Cart;
            Assert.AreEqual(StationVerb.SeeTheCrate, For(s, RoomIds.Yard, "caixote"), "o caixote já saiu do chão");
            Assert.AreEqual(StationVerb.SeeTheCrate, For(new GameState { Panels = PanelsLocation.Yard }, RoomIds.Yard, "caixote"), "sem encomenda");
        }

        // HTML: GWverboCasa, na ordem dele: porta de cômodo, GWVERBOS e "Olhar".
        [TestCase(RoomIds.Shop, "ofi", StationVerb.Cross)]
        [TestCase(RoomIds.Shop, "porta", StationVerb.OpenTheMap)]
        [TestCase(RoomIds.Shop, "cor", StationVerb.Open)]
        [TestCase(RoomIds.Shop, "lata", StationVerb.LookAtTheTin)]
        [TestCase(RoomIds.Shop, "gato", StationVerb.StrokeTheCat)]
        [TestCase(RoomIds.Shop, "vidi", StationVerb.Look)]
        [TestCase(RoomIds.Workshop, "vidros", StationVerb.SeeTheRack)]
        [TestCase(RoomIds.Workshop, "cav", StationVerb.SeeTheRack)]
        [TestCase(RoomIds.Workshop, "quadro", StationVerb.LookAtTheBoard)]
        [TestCase(RoomIds.Workshop, "patio", StationVerb.Cross)]
        [TestCase(RoomIds.Yard, "portao", StationVerb.OpenTheMap)]
        [TestCase(RoomIds.Yard, "egua", StationVerb.Look)]
        [TestCase(RoomIds.Yard, "nada", StationVerb.Own)]
        public void For_OtherStations_HaveTheVerbOfTheTable(string room, string station, StationVerb verb)
        {
            Assert.AreEqual(verb, For(new GameState(), room, station));
        }
    }
}
