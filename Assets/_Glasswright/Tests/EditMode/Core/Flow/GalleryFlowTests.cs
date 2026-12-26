using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// B09/B10/B11 · galeria de Bath e estante de pranchas. Regras do HTML (app.js v10.3, L21465–21610 e L23480–24017):
    /// NV.galLevar, galDone + closeBench("gal") + f.pagarLivre, galCaixoteFim, galDespachar, prsLevar, prsDesfazer,
    /// galPedirFalta. O caso real da jogada (galLevar, galCaixoteFim) também roda em FlowTraceTests.
    /// </summary>
    public sealed class GalleryFlowTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState NewGame()
        {
            var s = NewGameFactory.Create(C);
            s.GalleryUnlocked = true;
            return s;
        }

        private static BoardRequest V02Classic108 => new BoardRequest("V02", "classico", 108, "real");

        [Test]
        public void NewGame_StartsWithAdaLetterSheetsAndStartingGlass()
        {
            // HTML: NV.load (jogo novo) + NV.vidInit
            var s = NewGameFactory.Create(C);
            Assert.AreEqual(1, s.Mail.Count);
            Assert.AreEqual(MailKind.Ada, s.Mail[0].Kind);
            CollectionAssert.AreEquivalent(new[] { "vit", "quadro", "mem", "mesa", "cav" }, s.Sheets.Keys);
            Assert.AreEqual(0, s.Beat.GetValueOrDefault());
            CollectionAssert.AreEqual(GlassFlow.Families, s.Glass.Stock.Families);
            Assert.Greater(s.Glass.Stock.Get("am"), 0);
        }

        [Test]
        public void Take_WithGlass_DebitsAndPutsBoardOnTable()
        {
            var s = NewGame();
            var before = s.Glass.Stock.Get("az");

            var r = GalleryFlow.Take(s, C, V02Classic108, quickOrderIfShort: false);

            Assert.AreEqual(TakeResult.OnTable, r);
            Assert.IsNotNull(s.ActiveBoard);
            Assert.AreEqual(BoardStage.Card, s.ActiveBoard.Stage);
            Assert.AreEqual(C.PieceCount("V02", "classico", 108, "real"), s.ActiveBoard.Pieces);
            Assert.IsTrue(s.ActiveBoard.Debited);
            Assert.Less(s.Glass.Stock.Get("az"), before);
            Assert.AreEqual(GalleryRules.SaleValue(s.ActiveBoard.Pieces, true, false, false), s.ActiveBoard.Value);
        }

        [Test]
        public void Take_WhenBoardAlreadyOnTable_GoesToRack()
        {
            var s = NewGame();
            GalleryFlow.Take(s, C, V02Classic108, false);

            var r = GalleryFlow.Take(s, C, new BoardRequest("V01", "classico", 48, "real"), false);

            Assert.AreEqual(TakeResult.ToRack, r);
            Assert.AreEqual(1, s.BoardRack.Count);
        }

        [Test]
        public void Take_WhenClientOrderOnTable_GoesToRack()
        {
            // HTML: praEst = de.gal || (de.panels === "mesa" && de.cur && !de.built)
            var s = NewGame();
            s.CurrentOrder = "E01";
            s.Panels = PanelsLocation.Table;

            Assert.AreEqual(TakeResult.ToRack, GalleryFlow.Take(s, C, V02Classic108, false));
            Assert.IsNull(s.ActiveBoard);
        }

        [Test]
        public void Take_SameDesignCutSizeAndScale_IsRefused()
        {
            var s = NewGame();
            GalleryFlow.Take(s, C, V02Classic108, false);
            Assert.AreEqual(TakeResult.Duplicate, GalleryFlow.Take(s, C, V02Classic108, false));
        }

        [Test]
        public void Take_ShortOfGlass_WithoutQuickOrder_IsRefusedAndKeepsStock()
        {
            var s = NewGame();
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);

            Assert.AreEqual(TakeResult.ShortOfGlass, GalleryFlow.Take(s, C, V02Classic108, false));
            Assert.IsNull(s.ActiveBoard);
            Assert.AreEqual(0, s.BoardRack.Count);
        }

        [Test]
        public void Take_ShortOfGlass_WithQuickOrder_PaysAndWaitsOnRack()
        {
            var s = NewGame();
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Coins = 500;

            var r = GalleryFlow.Take(s, C, V02Classic108, quickOrderIfShort: true);

            Assert.AreEqual(TakeResult.OrderedGlassToRack, r);
            Assert.AreEqual(1, s.BoardRack.Count);
            Assert.IsFalse(s.BoardRack[0].Debited);
            Assert.IsNotNull(s.Glass.Ordered);
            Assert.Less(s.Coins, 500);
        }

        [Test]
        public void QuickOrder_RoundsEachFamilyUpToTwoTenths_AndCharges()
        {
            // HTML: NV.galPedirFalta — custo = vidCusto(falta); pedido += ceil(q·5 − 1e-6)/5
            var s = NewGame();
            s.Coins = 100;
            var shortfall = new GlassAmounts().Set("az", 0.3).Set("cl", 0.1);

            var cost = GalleryFlow.QuickOrder(s, C, shortfall);

            Assert.AreEqual(GlassRules.Cost(shortfall, C.FamilyPrices), cost);
            Assert.AreEqual(100 - cost, s.Coins);
            Assert.AreEqual(0.4, s.Glass.Ordered.Get("az"), 1e-9);
            Assert.AreEqual(0.2, s.Glass.Ordered.Get("cl"), 1e-9);
        }

        [Test]
        public void QuickOrder_WithoutEnoughCoins_ChangesNothing()
        {
            var s = NewGame();
            s.Coins = 1;
            Assert.AreEqual(0, GalleryFlow.QuickOrder(s, C, new GlassAmounts().Set("rb", 0.5)));
            Assert.AreEqual(1, s.Coins);
            Assert.IsNull(s.Glass.Ordered);
        }

        [Test]
        public void CompleteOnBench_FirstSale_MarksSoldAndShownAndBuilt()
        {
            var s = NewGame();
            GalleryFlow.Take(s, C, V02Classic108, false);
            var value = s.ActiveBoard.Value;

            GalleryFlow.CompleteOnBench(s);

            Assert.AreEqual(BoardStage.Built, s.ActiveBoard.Stage);
            Assert.AreEqual(value, s.ActiveBoard.Value);
            Assert.IsFalse(s.ActiveBoard.AlreadySold);
            Assert.IsTrue(s.GallerySold.ContainsKey(s.ActiveBoard.SaleKey));
            Assert.IsTrue(s.GalleryShownDesigns.Contains("V02"));
            Assert.AreEqual(1, s.ToolLevel, "HTML: GWhook.galDone, de.ferrNiv++");
        }

        [TestCase(OrderStage.Accepted, false, BoardStage.Card, true)]
        [TestCase(OrderStage.Measured, false, BoardStage.Card, true)]
        [TestCase(OrderStage.Measured, false, BoardStage.Crate, true)]
        [TestCase(OrderStage.Measured, false, BoardStage.Built, false)]
        [TestCase(OrderStage.Built, true, BoardStage.Card, false)]
        [TestCase(OrderStage.Delivered, false, BoardStage.Card, false)]
        public void OrderTakesTheTable_FollowsTheHtml(OrderStage order, bool built, BoardStage board, bool expected)
        {
            // HTML: NV.galCede("mesa")
            var s = NewGame();
            s.ActiveBoard = new GalleryBoard { StainedGlass = "V02", Cut = "classico", Size = 108, Scale = "real", Stage = board };
            Assert.IsFalse(GalleryFlow.OrderTakesTheTable(s), "sem encomenda a mesa é da galeria");
            s.CurrentOrder = "E01";
            s.Orders["E01"] = order;
            s.Accepted = order != OrderStage.Delivered;
            s.Built = built;

            Assert.AreEqual(expected, GalleryFlow.OrderTakesTheTable(s));
        }

        [Test]
        public void CompleteOnBench_SameKeyAgain_PaysAsCopy()
        {
            // HTML: gw103_galValor — cópia de um já vendido paga 60%
            var s = NewGame();
            GalleryFlow.Take(s, C, V02Classic108, false);
            var key = s.ActiveBoard.SaleKey;
            s.GallerySold[key] = 1;
            s.GalleryShownDesigns.Add("V02");

            GalleryFlow.CompleteOnBench(s);

            var pieces = s.ActiveBoard.Pieces;
            Assert.AreEqual(GalleryRules.SaleValue(pieces, true, alreadySold: true, designShown: true), s.ActiveBoard.Value);
        }

        [Test]
        public void PackAndShip_PutsVoucherInPendingAndFreesTable()
        {
            var s = NewGame();
            GalleryFlow.Take(s, C, V02Classic108, false);
            GalleryFlow.CompleteOnBench(s);
            var value = s.ActiveBoard.Value;

            Assert.IsTrue(GalleryFlow.Pack(s));
            Assert.AreEqual(BoardStage.Crate, s.ActiveBoard.Stage);
            Assert.AreEqual(ShipResult.Shipped, GalleryFlow.Ship(s));

            Assert.IsNull(s.ActiveBoard);
            Assert.AreEqual(1, s.GalleryShipments);
            var p = s.Pending[s.Pending.Count - 1];
            Assert.IsTrue(p.Gallery);
            Assert.AreEqual(value, p.Total);
            Assert.AreEqual("GAL1", p.OrderId);
        }

        [Test]
        public void Ship_WithGlassOnTheCart_IsRefused()
        {
            // HTML: NV.galCarroca — a charrete com vidro não leva o caixote
            var s = NewGame();
            GalleryFlow.Take(s, C, V02Classic108, false);
            GalleryFlow.CompleteOnBench(s);
            GalleryFlow.Pack(s);
            s.Glass.Cargo = new GlassAmounts().Set("az", 0.2);

            Assert.AreEqual(ShipResult.CartHasGlass, GalleryFlow.Ship(s));
            Assert.IsNotNull(s.ActiveBoard);
        }

        [TestCase(BoardStage.Crate, PanelsLocation.Yard, true)]
        [TestCase(BoardStage.Crate, PanelsLocation.Crate, true)]
        [TestCase(BoardStage.Crate, PanelsLocation.Table, false)]
        [TestCase(BoardStage.Built, PanelsLocation.Yard, false)]
        public void OrderWaitsForTheCrate_OnlyWithBothInTheYard(BoardStage stage, PanelsLocation panels, bool waits)
        {
            // HTML: NV.galStation, 96b64ee4
            var s = NewGame();
            s.CurrentOrder = "E01";
            s.Panels = panels;
            s.ActiveBoard = new GalleryBoard { Stage = stage };
            Assert.AreEqual(waits, GalleryFlow.OrderWaitsForTheCrate(s));
        }

        [Test]
        public void Pack_BoardStillToBuild_IsRefused()
        {
            var s = NewGame();
            s.ActiveBoard = new GalleryBoard();
            Assert.IsFalse(GalleryFlow.Pack(s));
            Assert.AreEqual(BoardStage.Card, s.ActiveBoard.Stage);
        }

        [Test]
        public void Ship_BeforeCrate_DoesNothing()
        {
            var s = NewGame();
            GalleryFlow.Take(s, C, V02Classic108, false);
            Assert.AreEqual(ShipResult.NotPacked, GalleryFlow.Ship(s));
        }

        [Test]
        public void NewDay_MailsOneGalleryPaymentPerVoucher()
        {
            var s = NewGame();
            s.Beat = 2;
            s.Pending.Add(new PendingPayment { OrderId = "GAL1", Gallery = true, Total = 110 });
            s.Pending.Add(new PendingPayment { OrderId = "GAL2", Gallery = true, Total = 55 });

            DayFlow.NewDay(s, C);

            var galleryMail = s.Mail.FindAll(m => m.Kind == MailKind.Payment && m.Gallery);
            Assert.AreEqual(2, galleryMail.Count);
            Assert.AreEqual("GAL1", galleryMail[0].OrderId);
        }

        // ---------- estante de pranchas (B10) ----------

        [Test]
        public void RackIsFull_CountsTheBoardOnTheTable()
        {
            var s = NewGame();
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 9); // vidro para as três pranchas
            Assert.AreEqual(TakeResult.OnTable, GalleryFlow.Take(s, C, V02Classic108, false));
            GalleryFlow.Take(s, C, new BoardRequest("V01", "classico", 48, "real"), false);
            Assert.IsFalse(GalleryFlow.RackIsFull(s));
            Assert.AreEqual(TakeResult.ToRack, GalleryFlow.Take(s, C, new BoardRequest("V03", "classico", 48, "real"), false));
            Assert.IsTrue(GalleryFlow.RackIsFull(s));
        }

        [Test]
        public void RackTake_SwapsWithTheBoardOnTheTable()
        {
            var s = NewGame();
            GalleryFlow.Take(s, C, V02Classic108, false);
            GalleryFlow.Take(s, C, new BoardRequest("V01", "classico", 48, "real"), false);

            Assert.AreEqual(RackResult.OnTable, GalleryFlow.RackTake(s, C, 0));

            Assert.AreEqual("V01", s.ActiveBoard.StainedGlass);
            Assert.AreEqual(1, s.BoardRack.Count);
            Assert.AreEqual("V02", s.BoardRack[0].StainedGlass);
            Assert.AreEqual(BoardStage.Card, s.BoardRack[0].Stage);
        }

        [Test]
        public void RackTake_WhileClientPanelsAreBeingBuilt_IsRefused()
        {
            var s = NewGame();
            GalleryFlow.Take(s, C, V02Classic108, false);
            s.BoardRack.Add(s.ActiveBoard);
            s.ActiveBoard = null;
            s.CurrentOrder = "E01";
            s.Panels = PanelsLocation.Table;

            Assert.AreEqual(RackResult.TableBusyWithOrder, GalleryFlow.RackTake(s, C, 0));
        }

        [Test]
        public void RackTake_WhenBuiltBoardStillOnTable_IsRefused()
        {
            var s = NewGame();
            GalleryFlow.Take(s, C, V02Classic108, false);
            GalleryFlow.Take(s, C, new BoardRequest("V01", "classico", 48, "real"), false);
            GalleryFlow.CompleteOnBench(s);

            Assert.AreEqual(RackResult.BuiltBoardOnTable, GalleryFlow.RackTake(s, C, 0));
        }

        [Test]
        public void RackTake_NotDebitedAndStillShort_IsRefused()
        {
            var s = NewGame();
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Coins = 500;
            GalleryFlow.Take(s, C, V02Classic108, true);

            Assert.AreEqual(RackResult.ShortOfGlass, GalleryFlow.RackTake(s, C, 0));
        }

        [Test]
        public void RackUndo_ReturnsDebitedGlass()
        {
            var s = NewGame();
            GalleryFlow.Take(s, C, V02Classic108, false);
            GalleryFlow.Take(s, C, new BoardRequest("V01", "classico", 48, "real"), false);
            var az = s.Glass.Stock.Get("az");
            var need = s.BoardRack[0].Need;

            GalleryFlow.RackUndo(s, 0);

            Assert.AreEqual(0, s.BoardRack.Count);
            Assert.AreEqual(GlassRules.RoundTenth(az + need.Get("az")), s.Glass.Stock.Get("az"));
        }
    }
}
