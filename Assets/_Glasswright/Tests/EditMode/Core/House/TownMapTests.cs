using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C12 · as regras do mapa de Merrowby: alfinetes dos clientes da cidade, o que o clique em cada um faz e onde o mapa
    /// abre. HTML: ln("mapa") refreshPins, os rt de E01/E02/E05, "forn" e "casa", e o enter (foco da lupa).
    /// </summary>
    public sealed class TownMapTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState Accepted(string orderId)
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            OrderFlow.Arrive(s, C, orderId);
            MailFlow.ReadNext(s, C);
            return s;
        }

        [Test]
        public void ClientPin_ShowsOnlyAfterTheLetterIsAccepted()
        {
            var s = NewGameFactory.Create(C);
            Assert.IsFalse(TownMap.ClientPinShown(s, "E01"), "sem carta");
            s.Orders["E01"] = OrderStage.Letter;
            Assert.IsFalse(TownMap.ClientPinShown(s, "E01"), "HTML: de.o[id] !== \"carta\"");
            s.Orders["E01"] = OrderStage.Accepted;
            Assert.IsTrue(TownMap.ClientPinShown(s, "E01"));
        }

        [Test]
        public void Hint_FollowsTheOrderAndTheGlass()
        {
            var s = Accepted("E01");
            Assert.AreEqual(MapHint.NextStop, TownMap.Hint(s, C), "visita");
            s.Measured = true;
            Assert.AreEqual(MapHint.StillInWorkshop, TownMap.Hint(s, C), "medida, o vitral na oficina");
            s.CurrentKind = OrderKind.Letter;
            Assert.AreEqual(MapHint.ByLetter, TownMap.Hint(s, C));
            s.CurrentKind = OrderKind.City;
            s.Panels = PanelsLocation.Cart;
            Assert.AreEqual(MapHint.NextStop, TownMap.Hint(s, C), "instalação");
            s.Installed = true;
            Assert.AreEqual(MapHint.GoHome, TownMap.Hint(s, C));

            s = NewGameFactory.Create(C);
            s.Mail.Clear();
            Assert.AreEqual(MapHint.NothingToDo, TownMap.Hint(s, C), "Glass Co. ainda fechada");
        }

        [Test]
        public void Hint_GuardedLetterShortOfGlass_PointsToTheGlassCo_UntilItIsOrdered()
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            GlassFlow.Init(s, C);
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Orders["E02"] = OrderStage.Letter;
            s.Glass.Guarded.Add("E02");
            Assert.AreEqual(MapHint.BuyGlass, TownMap.Hint(s, C));
            s.Glass.Ordered = new GlassAmounts().Set("az", 1);
            Assert.AreNotEqual(MapHint.BuyGlass, TownMap.Hint(s, C), "HTML: !de.vid.pedido");
        }

        [Test]
        public void Postcards_OnlyDeliveredLetterOrders_TheMailBoatLeavesFromTheQuay()
        {
            var s = NewGameFactory.Create(C);
            Assert.IsEmpty(TownMap.Postcards(s, C));
            foreach (var id in new[] { "E01", "E03", "E06", "E09" }) s.Orders[id] = OrderStage.Delivered;
            var cards = TownMap.Postcards(s, C);
            CollectionAssert.AreEqual(new[] { "E03", "E06", "E09" }, cards.ConvertAll(p => p.OrderId));
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, cards.ConvertAll(p => p.Slot));
            CollectionAssert.AreEqual(new[] { false, false, true }, cards.ConvertAll(p => p.BySea));
        }

        [Test]
        public void ClientPin_LightsWhenTheOrderNeedsTheTown()
        {
            var s = Accepted("E01");
            Assert.IsTrue(TownMap.ClientPinLit(s, "E01"), "visita pendente (Ch)");
            Assert.IsFalse(TownMap.ClientPinLit(s, "E02"));
            ProductionFlow.Measure(s);
            Assert.IsFalse(TownMap.ClientPinLit(s, "E01"), "medida e sem caixote na carroça");
        }

        [Test]
        public void TapClient_FollowsTheOrder()
        {
            var s = Accepted("E01");
            Assert.AreEqual(MapTap.Visit, TownMap.TapClient(s, "E01"));
            Assert.AreEqual(MapTap.NothingHere, TownMap.TapClient(s, "E02"), "eea2d9e6");
            ProductionFlow.Measure(s);
            Assert.AreEqual(MapTap.BuildFirst, TownMap.TapClient(s, "E01"), "aab965b3");
            ProductionFlow.CompleteOnBench(s);
            ProductionFlow.CarryToYard(s);
            ProductionFlow.Pack(s);
            ProductionFlow.LoadCart(s);
            Assert.AreEqual(MapTap.Install, TownMap.TapClient(s, "E01"));
            ProductionFlow.Install(s, C);
            Assert.AreEqual(MapTap.Memories, TownMap.TapClient(s, "E01"), "c6b38b50: instalada");
            s.Orders["E02"] = OrderStage.Delivered;
            Assert.AreEqual(MapTap.Memories, TownMap.TapClient(s, "E02"), "entregue");
        }

        [Test]
        public void FocusOnOpen_PrefersThePendingClient()
        {
            var s = Accepted("E01");
            Assert.AreEqual("E01", TownMap.FocusOnOpen(s, C));
            ProductionFlow.Measure(s);
            Assert.AreEqual(TownMap.Home, TownMap.FocusOnOpen(s, C), "nada pendente na cidade");
        }

        [Test]
        public void FocusOnOpen_FallsBackToTheLastDestination()
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            TownMap.Remember(s, "E02");
            Assert.AreEqual("E02", TownMap.FocusOnOpen(s, C), "HTML: de.lastDest");
            TownMap.Remember(s, TownMap.GlassCo);
            Assert.AreEqual(TownMap.Home, TownMap.FocusOnOpen(s, C), "Glass Co. fechada: não");
            s.Orders["E01"] = OrderStage.Delivered;
            Assert.AreEqual(TownMap.GlassCo, TownMap.FocusOnOpen(s, C), "Glass Co. aberta (NV.fornAberto)");
            TownMap.Remember(s, "estacao");
            Assert.AreEqual(TownMap.Home, TownMap.FocusOnOpen(s, C), "fora do Sf");
        }

        [Test]
        public void TagLine_FollowsTheOrderAndTheGlassCo()
        {
            var s = Accepted("E01");
            Assert.AreEqual(MapTagLine.GoHome, TownMap.TagLine(s, C, TownMap.Home));
            Assert.AreEqual(MapTagLine.Closed, TownMap.TagLine(s, C, TownMap.GlassCo), "afebf802: antes da 1ª entrega");
            Assert.AreEqual(MapTagLine.Visit, TownMap.TagLine(s, C, "E01"), "eeacc3b9");
            Assert.AreEqual(MapTagLine.LetterInTheMail, TownMap.TagLine(s, C, "E02"), "32eee359");
            ProductionFlow.Measure(s);
            Assert.AreEqual(MapTagLine.InProduction, TownMap.TagLine(s, C, "E01"), "49d9c197");
            ProductionFlow.CompleteOnBench(s);
            ProductionFlow.CarryToYard(s);
            ProductionFlow.Pack(s);
            ProductionFlow.LoadCart(s);
            Assert.AreEqual(MapTagLine.Installation, TownMap.TagLine(s, C, "E01"));
            ProductionFlow.Install(s, C);
            Assert.AreEqual(MapTagLine.Delivered, TownMap.TagLine(s, C, "E01"));
        }
    }
}
