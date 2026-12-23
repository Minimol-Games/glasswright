using System;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Glasswright.Core.Windows;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C01/C02 · o que as legendas de perto que leem o estado dizem (HTML: ge.st placa, cal, vidros, carroca e egua).</summary>
    public sealed class ZoomCaptionsTests
    {
        [Test]
        public void Sign_NoOrderNoGlass_IsThePlainSign()
        {
            var c = ZoomCaptions.Sign(new GameState());
            Assert.IsFalse(c.OrderInProgress);
            Assert.IsFalse(c.GlassComing);
        }

        [Test]
        public void Sign_OrderInProgressAndGlassOrdered_SaysBoth()
        {
            var s = new GameState { CurrentOrder = "E01" };
            s.Glass = new GlassState { Ordered = new GlassAmounts().Set("az", 0.2) };

            var c = ZoomCaptions.Sign(s);

            Assert.IsTrue(c.OrderInProgress, "de.cur");
            Assert.IsTrue(c.GlassComing, "de.vid.pedido");
        }

        [Test]
        public void Calendar_DayOne_IsWednesdayTheThirdOfApril()
        {
            var c = ZoomCaptions.Calendar(new GameState { Day = 1 });

            Assert.AreEqual(DayOfWeek.Wednesday, c.Date.DayOfWeek);
            Assert.AreEqual(3, c.Date.Day);
            Assert.AreEqual(4, c.Date.Month);
            Assert.IsNull(c.OrderInProgress);
        }

        [Test]
        public void Calendar_DayThree_SkipsTheWeekend_AndNamesTheOrder()
        {
            // Dia 1 = qua 03/04; dia 3 = sex 05/04; dia 4 = seg 08/04 (B01).
            var c = ZoomCaptions.Calendar(new GameState { Day = 4, CurrentOrder = "E02" });

            Assert.AreEqual(new DateTime(1907, 4, 8), c.Date);
            Assert.AreEqual("E02", c.OrderInProgress);
        }
    
        [Test]
        public void GlassRack_NewGame_CountsGlass_NothingComing_NothingBuilt()
        {
            var s = new GameState { Glass = new GlassState() };

            var c = ZoomCaptions.GlassRack(s);

            Assert.IsTrue(c.Counted, "vidMode on");
            Assert.IsFalse(c.JustArrived);
            Assert.IsNull(c.Coming);
            Assert.IsFalse(c.AnyBuilt, "vidMontados vazio");
        }

        [Test]
        public void GlassRack_CargoWinsOverTheOrder_AndRelaxedModeDoesNotCount()
        {
            var cargo = new GlassAmounts().Set("rb", 0.6);
            var s = new GameState
            {
                GlassMode = GlassMode.Relax,
                Glass = new GlassState { Ordered = new GlassAmounts().Set("az", 0.2), Cargo = cargo },
            };

            var c = ZoomCaptions.GlassRack(s);

            Assert.IsFalse(c.Counted);
            Assert.AreSame(cargo, c.Coming, "v.carga || v.pedido");
        }

        [Test]
        public void GlassRack_AfterUnload_IsJustArrived_UntilTheRackIsLookedAt()
        {
            var s = new GameState { Glass = new GlassState { Cargo = new GlassAmounts().Set("rb", 0.6) } };

            GlassFlow.Unload(s);
            Assert.IsTrue(ZoomCaptions.GlassRack(s).JustArrived, "de.vid.novo depois da descarga");

            ZoomCaptions.LookAtGlassRack(s);
            Assert.IsFalse(ZoomCaptions.GlassRack(s).JustArrived, "o act da estante apaga o novo");
        }

        [Test]
        public void GlassRack_AnyBuilt_FromDeliveredOrBuiltOrders_TheCurrentBuiltOrBath()
        {
            var s = new GameState { Glass = new GlassState() };
            s.Orders["E01"] = OrderStage.Accepted;
            Assert.IsFalse(ZoomCaptions.GlassRack(s).AnyBuilt);

            s.CurrentOrder = "E01";
            s.Built = true;
            Assert.IsTrue(ZoomCaptions.GlassRack(s).AnyBuilt, "e === de.cur && de.built");

            s.Built = false;
            s.Orders["E01"] = OrderStage.Delivered;
            Assert.IsTrue(ZoomCaptions.GlassRack(s).AnyBuilt, "entregue");

            var t = new GameState { Glass = new GlassState() };
            t.GalleryShownDesigns.Add("V03");
            Assert.IsTrue(ZoomCaptions.GlassRack(t).AnyBuilt, "estreou em Bath");
        }
    
        [Test]
        public void Cart_CargoFirst_ThenTheCrate_ThenTheGlassOrdered()
        {
            var s = new GameState { Glass = new GlassState { Ordered = new GlassAmounts().Set("az", 0.2) } };
            var c = ZoomCaptions.Cart(s);
            Assert.IsNull(c.Cargo);
            Assert.IsFalse(c.CrateOnCart);
            Assert.IsTrue(c.GlassOrdered, "de.vid.pedido: a linha patio.semCarga");

            s.Panels = PanelsLocation.Cart;
            Assert.IsTrue(ZoomCaptions.Cart(s).CrateOnCart, "de.panels === carroca");

            var cargo = new GlassAmounts().Set("rb", 0.6);
            s.Glass.Cargo = cargo;
            Assert.AreSame(cargo, ZoomCaptions.Cart(s).Cargo, "a carga vence");
        }

        [TestCase(1, 1, 0)]
        [TestCase(1, 7, 0)]
        [TestCase(2, 1, 3)]
        [TestCase(3, 1, 0)]
        [TestCase(4, 1, 1)]
        [TestCase(2, 4, 2)]
        public void MarePatLine_FirstPatIsTheNuzzle_ThenRotatesWithTheDay(int pats, int day, int expected)
        {
            Assert.AreEqual(expected, ZoomCaptions.MarePatLine(pats, day), "n === 1 ? F[0] : F[(n + dia) % 4]");
        }
    
        [Test]
        public void DispatchWall_DeliveredOrdersThenBathSales_EmptyOnANewGame()
        {
            var s = new GameState();
            Assert.IsEmpty(ZoomCaptions.DispatchWall(s), "sem despacho o muro fica desligado");

            s.Orders["E01"] = OrderStage.Delivered;
            s.Orders["E02"] = OrderStage.Accepted;
            s.Orders["E03"] = OrderStage.Delivered;
            s.DispatchDay["E01"] = 2;
            s.GallerySold["v04|radial|100"] = 7;

            var wall = ZoomCaptions.DispatchWall(s);
            Assert.AreEqual(3, wall.Count);
            Assert.AreEqual(("E01", (string)null, 2), (wall[0].OrderId, wall[0].StainedGlass, wall[0].Day));
            Assert.AreEqual(("E03", (string)null, 0), (wall[1].OrderId, wall[1].StainedGlass, wall[1].Day), "sem de.desp, sem data");
            Assert.AreEqual(((string)null, "v04", 7), (wall[2].OrderId, wall[2].StainedGlass, wall[2].Day));
        }

        [Test]
        public void DispatchWallCaption_LastSixNewestFirst()
        {
            var s = new GameState();
            for (var i = 1; i <= 8; i++) s.GallerySold["v0" + (i % 10) + "|classico|" + i] = i;
            var caption = ZoomCaptions.DispatchWallCaption(s);
            Assert.AreEqual(6, caption.Count);
            Assert.AreEqual(8, caption[0].Day);
            Assert.AreEqual(3, caption[5].Day);
        }
    
        [Test]
        public void Board_PinnedOrderWinsOverTheGuardedLetter()
        {
            var s = new GameState { CurrentOrder = "E02", Accepted = true, Glass = new GlassState() };
            s.Glass.Guarded.Add("E03");
            var b = ZoomCaptions.Board(s, HtmlContent.Instance);
            Assert.AreEqual("E02", b.PinnedOrder);
            Assert.AreEqual("E03", b.GuardedOrder);

            s.Accepted = false;
            Assert.IsNull(ZoomCaptions.Board(s, HtmlContent.Instance).PinnedOrder, "de.accepted só depois de aceitar");
        }

        [Test]
        public void Board_GuardedLetter_MissingGlassUntilTheStockCovers()
        {
            var c = HtmlContent.Instance;
            var s = new GameState { GlassMode = GlassMode.On, Glass = new GlassState() };
            s.Glass.Guarded.Add("E03");
            var b = ZoomCaptions.Board(s, c);
            var need = c.GlassNeed("E03");
            CollectionAssert.AreEqual(need.Families, b.Missing.Families, "sem estoque falta tudo");
            Assert.IsFalse(b.CargoInYard);
            Assert.IsFalse(b.GlassOrdered);

            foreach (var f in need.Families) s.Glass.Stock.Set(f, need.Get(f));
            s.Glass.Cargo = new GlassAmounts().Set("az", 0.2);
            b = ZoomCaptions.Board(s, c);
            Assert.AreEqual(0, b.Missing.Count, "o vidro chegou: já dá para aceitar");
            Assert.IsTrue(b.CargoInYard);

            s.GlassMode = GlassMode.Relax;
            s.Glass.Stock = new GlassAmounts();
            Assert.AreEqual(0, ZoomCaptions.Board(s, c).Missing.Count, "fora do modo on nada falta");
        }

        [Test]
        public void Board_Empty_CountsTheDemoOrdersDelivered()
        {
            var s = new GameState();
            Assert.AreEqual(0, ZoomCaptions.Board(s, HtmlContent.Instance).Delivered);
            s.Orders["E01"] = OrderStage.Delivered;
            s.Orders["E02"] = OrderStage.Delivered;
            s.Orders["E04"] = OrderStage.Delivered;
            Assert.AreEqual(2, ZoomCaptions.Board(s, HtmlContent.Instance).Delivered, "E04 não está em NV.ordem");
        }
    
        [Test]
        public void Drawing_NoOrder_IsTheEmptyBoard() =>
            Assert.IsNull(ZoomCaptions.Drawing(new GameState(), HtmlContent.Instance).OrderId);

        [Test]
        public void Drawing_CityOrderBeforeMeasuring_StillNeedsTheMeasure()
        {
            var s = new GameState { CurrentOrder = "E02", CurrentKind = OrderKind.City };
            var d = ZoomCaptions.Drawing(s, HtmlContent.Instance);
            Assert.AreEqual("E02", d.OrderId);
            Assert.IsTrue(d.NotMeasured);
            Assert.IsFalse(d.ByLetter);

            s.Measured = true;
            d = ZoomCaptions.Drawing(s, HtmlContent.Instance);
            Assert.IsFalse(d.NotMeasured);
            Assert.AreEqual(WindowSize.Of(HtmlContent.Instance.StainedGlassShape("V02")), d.Size);
        }

        [Test]
        public void Drawing_LetterOrder_HasTheMeasureFromTheClient()
        {
            var d = ZoomCaptions.Drawing(new GameState { CurrentOrder = "E03", CurrentKind = OrderKind.Letter }, HtmlContent.Instance);
            Assert.IsFalse(d.NotMeasured, "por carta a medida vem do cliente");
            Assert.IsTrue(d.ByLetter);
        }
    
        [Test]
        public void BoardAcceptable_GuardedLetterWithGlassAndNoOrderInProgress()
        {
            var c = HtmlContent.Instance;
            var s = new GameState { GlassMode = GlassMode.On, Glass = new GlassState() };
            Assert.IsNull(ZoomCaptions.BoardAcceptable(s, c), "quadro vazio");

            s.Glass.Guarded.Add("E03");
            Assert.IsNull(ZoomCaptions.BoardAcceptable(s, c), "sem vidro");

            var need = c.GlassNeed("E03");
            foreach (var f in need.Families) s.Glass.Stock.Set(f, need.Get(f));
            Assert.AreEqual("E03", ZoomCaptions.BoardAcceptable(s, c));

            s.CurrentOrder = "E02";
            Assert.IsNull(ZoomCaptions.BoardAcceptable(s, c), "com outra encomenda em produção (de.cur)");
        }
    }
}
