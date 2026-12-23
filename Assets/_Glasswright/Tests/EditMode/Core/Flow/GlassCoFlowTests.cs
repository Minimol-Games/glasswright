using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// B07/B12 · Merrowby Glass Co.: quando abre, a compra de vidro (vai para o pedido, chega na charrete) e de ferramentas
    /// (vão no pacote do correio). HTML: NV.lojaAberta (L1883) e a sineta do balcão (GWL8 pay, L19016; ferrBuy, L18297).
    /// </summary>
    public sealed class GlassCoFlowTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        [Test]
        public void IsOpen_NewGame_IsClosed()
        {
            Assert.IsFalse(GlassCoFlow.IsOpen(NewGameFactory.Create(C), C));
        }

        [Test]
        public void IsOpen_OnTheDayOfTheFirstDelivery_IsClosed_AndOpensNextMorning()
        {
            var s = NewGameFactory.Create(C);
            s.Orders["E01"] = OrderStage.Delivered;
            s.ShopOpenDay = 1;
            Assert.IsFalse(GlassCoFlow.IsOpen(s, C));
            s.Day = 2;
            Assert.IsTrue(GlassCoFlow.IsOpen(s, C));
        }

        [Test]
        public void IsOpen_WhileMrHaleCardIsUnread_IsClosed()
        {
            var s = NewGameFactory.Create(C);
            s.ShopOpenDay = 1;
            s.Day = 2;
            s.Mail.Add(MailItem.LetterFrom("hale"));
            Assert.IsFalse(GlassCoFlow.IsOpen(s, C));
        }

        [Test]
        public void IsOpen_WithGuardedLetterShortOfGlass_IsOpen()
        {
            // HTML: NV.fornGuard — carta guardada por falta de vidro abre a loja mesmo antes da 1ª entrega
            var s = NewGameFactory.Create(C);
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Glass.Guarded.Add("E03");
            Assert.IsTrue(GlassCoFlow.IsOpen(s, C));
        }

        [Test]
        public void BuyGlass_PaysRoundedLinePrice_OrdersForTomorrow_OpensAccount()
        {
            // HTML: preço da linha = round(q × FAMPRECO); o vidro vai para de.vid.pedido e abre a conta (vidHale)
            var s = NewGameFactory.Create(C);
            s.Coins = 200;

            var paid = GlassCoFlow.Buy(s, C, new[] { GlassCoLine.Glass("rb", 0.3), GlassCoLine.Glass("az", 0.5) });

            var expected = (int)System.Math.Floor(0.3 * 100 + 0.5) + (int)System.Math.Floor(0.5 * 60 + 0.5);
            Assert.AreEqual(expected, paid);
            Assert.AreEqual(200 - expected, s.Coins);
            Assert.AreEqual(0.3, s.Glass.Ordered.Get("rb"), 1e-9);
            Assert.AreEqual(0.5, s.Glass.Ordered.Get("az"), 1e-9);
            Assert.IsTrue(s.GlassCoAccount);
        }

        [Test]
        public void Buy_MoreThanTheTin_IsRefused()
        {
            var s = NewGameFactory.Create(C);
            s.Coins = 10;
            Assert.AreEqual(0, GlassCoFlow.Buy(s, C, new[] { GlassCoLine.Glass("rb", 1.0) }));
            Assert.AreEqual(10, s.Coins);
            Assert.IsNull(s.Glass.Ordered);
        }

        [Test]
        public void BuyTool_GoesToTomorrowsPackage_AndIsOwned()
        {
            var s = NewGameFactory.Create(C);
            s.Coins = 200;
            var price = C.ToolPrice("L04");

            var paid = GlassCoFlow.Buy(s, C, new[] { GlassCoLine.Tool("L04") });

            Assert.AreEqual(price, paid);
            Assert.AreEqual(200 - price, s.Coins);
            CollectionAssert.Contains(s.OwnedTools, "L04");
            CollectionAssert.AreEqual(new[] { "L04" }, s.Package);
        }

        [Test]
        public void BuyTool_AlreadyOwned_IsSkipped()
        {
            var s = NewGameFactory.Create(C);
            s.Coins = 500;
            s.OwnedTools.Add("L04");
            Assert.AreEqual(0, GlassCoFlow.Buy(s, C, new[] { GlassCoLine.Tool("L04") }));
            Assert.AreEqual(500, s.Coins);
        }

        [Test]
        public void NewDay_PackageArrivesAsParcelMail()
        {
            // HTML: newDay (L23136) — de.pacote vira item de correio "pres" (junta num só) e vai para pacoteMail
            var s = NewGameFactory.Create(C);
            s.Package.Add("L04");
            s.Package.Add("L05");

            DayFlow.NewDay(s, C);

            var parcel = s.Mail.Find(m => m.Kind == MailKind.Package);
            Assert.IsNotNull(parcel);
            CollectionAssert.AreEqual(new[] { "L04", "L05" }, parcel.Package);
            Assert.AreEqual(0, s.Package.Count);
            CollectionAssert.AreEqual(new[] { "L04", "L05" }, s.PackagesMailed);
        }

        [Test]
        public void UnloadCart_MovesCargoToStock()
        {
            var s = NewGameFactory.Create(C);
            var rb = s.Glass.Stock.Get("rb");
            s.Glass.Ordered = new GlassAmounts().Set("rb", 0.6);

            DayFlow.NewDay(s, C);
            Assert.AreEqual(0.6, s.Glass.Cargo.Get("rb"), 1e-9);

            GlassFlow.Unload(s);
            Assert.IsNull(s.Glass.Cargo);
            Assert.AreEqual(GlassRules.RoundTenth(rb + 0.6), s.Glass.Stock.Get("rb"));
        }

        [Test]
        public void ClosedReason_NewGame_IsAfterTheFirstDelivery()
        {
            // HTML: NV.lojaMotivo → 90aae023 (nenhuma entregue).
            Assert.AreEqual(GlassCoClosedReason.AfterTheFirstDelivery, GlassCoFlow.ClosedReason(NewGameFactory.Create(C), C));
        }

        [Test]
        public void ClosedReason_HalesCardInTheMail_PointsToTheMail()
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Add(MailItem.LetterFrom("hale"));
            Assert.AreEqual(GlassCoClosedReason.HalesCardInTheMail, GlassCoFlow.ClosedReason(s, C));
        }

        [Test]
        public void ClosedReason_OnTheDayOfTheFirstDelivery_OpensTomorrow_AndNoneOnceOpen()
        {
            var s = NewGameFactory.Create(C);
            s.Orders["E01"] = OrderStage.Delivered;
            s.ShopOpenDay = 1;
            Assert.AreEqual(GlassCoClosedReason.OpensTomorrow, GlassCoFlow.ClosedReason(s, C));
            s.Day = 2;
            Assert.AreEqual(GlassCoClosedReason.None, GlassCoFlow.ClosedReason(s, C));
        }
    }
}
