using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C11 · a pilha de cartas no canto da mesa do correio: até 4 folhas, sem contar a que está no centro.
    /// HTML: correio n.refreshPile (rest = max(0, de.mail.length − (n.sub > 0 ? 1 : 0)); pile[q].visible = q &lt; rest).
    /// O botão da carta aberta e a mensagem depois de guardá-la dependem do tipo e da encomenda em curso.
    /// HTML: correio rt verb (carta.btnAceitar, carta.btnGuardar, "Guardar na parede", "Ler e guardar") e o tap.
    /// </summary>
    public sealed class MailDeskTests
    {
        [TestCase(0, false, 0)]
        [TestCase(1, false, 1)]
        [TestCase(3, false, 3)]
        [TestCase(4, false, 4)]
        [TestCase(7, false, 4)]
        [TestCase(1, true, 0)]
        [TestCase(3, true, 2)]
        [TestCase(0, true, 0)]
        public void PileSheets_MailCount_ShowsAtMostFourWithoutTheOpenLetter(int mail, bool letterOut, int expected)
        {
            Assert.AreEqual(expected, MailDesk.PileSheets(mail, letterOut));
        }

        [TestCase("E01", "#b5653a")]
        [TestCase("E02", "#4f7a8a")]
        [TestCase("E05", "#7d5a7a")]
        [TestCase("E03", "#9a2a25")]
        [TestCase(null, "#9a2a25")]
        public void SealColor_FollowsTheSender(string order, string expected)
        {
            Assert.AreEqual(expected, MailDesk.SealColor(new MailItem { Kind = MailKind.Order, OrderId = order }));
        }

        private static HtmlContent C => HtmlContent.Instance;

        private static GameState Game()
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            return s;
        }

        private static GameState WithOrderInProduction(string orderId)
        {
            var s = Game();
            s.Orders[orderId] = OrderStage.Accepted;
            s.CurrentOrder = orderId;
            return s;
        }

        [TestCase(MailKind.Ada, MailKeepAction.ReadAndKeep)]
        [TestCase(MailKind.Letter, MailKeepAction.ReadAndKeep)]
        [TestCase(MailKind.Thanks, MailKeepAction.PutOnTheWall)]
        [TestCase(MailKind.Order, MailKeepAction.AcceptOrder)]
        public void KeepAction_NothingInProduction_IsTheHtmlVerb(MailKind kind, MailKeepAction expected)
        {
            var item = new MailItem { Kind = kind, OrderId = kind == MailKind.Order ? "E01" : null };

            Assert.AreEqual(expected, MailDesk.KeepAction(Game(), item));
        }

        [Test]
        public void KeepAction_OrderWithAnotherInProduction_GuardsIt()
        {
            // HTML: !NV.curAtiva() ? carta.btnAceitar : carta.btnGuardar.
            Assert.AreEqual(MailKeepAction.GuardOrder, MailDesk.KeepAction(WithOrderInProduction("E01"), MailItem.Order("E02")));
        }

        [Test]
        public void KeptMessage_Ada_GoesToTheNotebook()
        {
            Assert.AreEqual(MailKeptMessage.AdaInTheNotebook, MailDesk.KeptMessage(Game(), C, new MailItem { Kind = MailKind.Ada }));
        }

        [Test]
        public void KeptMessage_LooseLetter_GoesToTheNotebook()
        {
            Assert.AreEqual(MailKeptMessage.LetterInTheNotebook, MailDesk.KeptMessage(Game(), C, MailItem.LetterFrom("ada2")));
        }

        [Test]
        public void KeptMessage_Thanks_GoesOnTheWall()
        {
            var item = new MailItem { Kind = MailKind.Thanks, OrderId = "E01" };

            Assert.AreEqual(MailKeptMessage.ThanksOnTheWall, MailDesk.KeptMessage(Game(), C, item));
        }

        [Test]
        public void KeptMessage_OrderInTown_IsAcceptedAndMeasuredFirst()
        {
            // HTML: GWf 7a13a12f, "o primeiro passo é medir a janela".
            Assert.AreEqual(MailKeptMessage.OrderAccepted, MailDesk.KeptMessage(Game(), C, MailItem.Order("E01")));
        }

        [Test]
        public void KeptMessage_OrderByPost_IsAcceptedWithThePlan()
        {
            // HTML: NV.postal → GWf 25f50fdc, "a planta traz as medidas".
            Assert.IsFalse(C.IsCityOrder("E03"));
            Assert.AreEqual(MailKeptMessage.OrderAcceptedByPost, MailDesk.KeptMessage(Game(), C, MailItem.Order("E03")));
        }

        [Test]
        public void KeptMessage_OrderWithAnotherInProductionAndGlass_IsGuarded()
        {
            var s = WithOrderInProduction("E01");
            s.GlassMode = GlassMode.Off;

            Assert.AreEqual(MailKeptMessage.OrderGuarded, MailDesk.KeptMessage(s, C, MailItem.Order("E02")));
        }

        [Test]
        public void KeptMessage_OrderWithAnotherInProductionShortOfGlass_SaysWhatIsMissing()
        {
            // HTML: NV.vidOk falso → quadro.guardada (b84873f1) com a lista e a Glass Co. no mapa (fe19a097).
            var s = WithOrderInProduction("E01");
            s.GlassMode = GlassMode.On;
            GlassFlow.Init(s, C);
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);

            Assert.AreEqual(MailKeptMessage.OrderGuardedShortOfGlass, MailDesk.KeptMessage(s, C, MailItem.Order("E02")));
        }

        [Test]
        public void KeptMessage_TheOrderInProductionItself_IsAccepted()
        {
            // HTML: a guarda pede de.cur !== it.eid.
            Assert.AreEqual(MailKeptMessage.OrderAccepted, MailDesk.KeptMessage(WithOrderInProduction("E01"), C, MailItem.Order("E01")));
        }

        [TestCase(MailKind.Letter, 1, 1)]
        [TestCase(MailKind.Letter, 5, 4)]
        [TestCase(MailKind.Order, 5, 5)]
        [TestCase(MailKind.Thanks, 5, 5)]
        public void LetterDay_Kind_LooseLettersShowYesterday(MailKind kind, int today, int expected)
        {
            // HTML: NV.carta (ont = NV.dataTxt(max(1, dia − 1))); mailLetter enc e agr usam NV.dia().
            Assert.AreEqual(expected, MailDesk.LetterDay(kind, today));
        }

        [Test]
        public void BathNewsSent_AfterAGalleryShipment_IsTheOtherBody()
        {
            // HTML: NV.carta("bath") → de.galN > 0 ? corpo_se_despachou : corpo_se_nao_despachou.
            var s = Game();
            Assert.IsFalse(MailDesk.BathNewsSent(s));
            s.GalleryShipments = 1;
            Assert.IsTrue(MailDesk.BathNewsSent(s));
        }

        [Test]
        public void AcceptGlassNote_WithGlass_IsNone()
        {
            var s = Game();
            s.GlassMode = GlassMode.On;
            GlassFlow.Init(s, C);
            OrderFlow.Accept(s, C, "E01");
            Assert.AreEqual(AcceptGlassNote.None, MailDesk.AcceptGlassNote(s, C, "E01"));
        }

        [Test]
        public void AcceptGlassNote_ShortOfGlass_DependsOnTheGlassCo()
        {
            // HTML: NV.vidAvisoAceite → lojaAberta ? 12785023 : 7ba13645 com o lojaMotivo.
            var s = Game();
            s.GlassMode = GlassMode.On;
            GlassFlow.Init(s, C);
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            OrderFlow.Accept(s, C, "E01");
            Assert.AreEqual(AcceptGlassNote.ShortGlassCoClosed, MailDesk.AcceptGlassNote(s, C, "E01"));
            s.Orders["E02"] = OrderStage.Delivered;
            s.Day = 2;
            Assert.AreEqual(AcceptGlassNote.ShortBuyAtTheGlassCo, MailDesk.AcceptGlassNote(s, C, "E01"));
        }

        [Test]
        public void AcceptGlassNote_AnotherOrderWaitsForGlass_IsNone()
        {
            // HTML: só quando o vidAlvo é a própria encomenda aceita.
            var s = Game();
            s.GlassMode = GlassMode.On;
            GlassFlow.Init(s, C);
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            OrderFlow.Accept(s, C, "E01");
            Assert.AreEqual(AcceptGlassNote.None, MailDesk.AcceptGlassNote(s, C, "E02"));
        }

        [Test]
        public void OrderCard_GlassOff_HasNoGlassBlock_AndThePayPreview()
        {
            // HTML: NV.fichaLetter l1/l2 e vidLetter (md === "off" → nada).
            var s = Game();
            s.GlassMode = GlassMode.Off;
            var card = MailDesk.OrderCard(s, C, "E01");
            Assert.IsFalse(card.ByPost);
            Assert.AreEqual(30, card.PayPreview);
            Assert.AreEqual(OrderCardGlass.None, card.Glass);
        }

        [Test]
        public void OrderCard_GlassOn_HasEverythingOrSaysWhatIsShort()
        {
            var s = Game();
            s.GlassMode = GlassMode.On;
            GlassFlow.Init(s, C);
            Assert.AreEqual(OrderCardGlass.HasEverything, MailDesk.OrderCard(s, C, "E01").Glass, "HTML: carta.temTudo");
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            var card = MailDesk.OrderCard(s, C, "E01");
            Assert.AreEqual(OrderCardGlass.Needs, card.Glass);
            CollectionAssert.AreEqual(C.GlassNeed("E01").Families, card.Need.Families);
            Assert.AreEqual(card.Need.Count, card.Shortfall.Count);
        }

        [Test]
        public void OrderCard_Relaxed_AndByPost()
        {
            var s = Game();
            s.GlassMode = GlassMode.Relax;
            GlassFlow.Init(s, C);
            var card = MailDesk.OrderCard(s, C, "E03");
            Assert.IsTrue(card.ByPost, "HTML: NV.postal");
            Assert.AreEqual(OrderCardGlass.Relaxed, card.Glass);
        }

        [Test]
        public void ShortfallCost_OneFamily_IsTheGlassCoPrice()
        {
            // HTML: NV.vidCusto({k: falta}) = round(ceil(q·5)/5 · FAMPRECO): 0,3 m² de rubi → 0,4 · 100.
            Assert.AreEqual(40, MailDesk.ShortfallCost(C, "rb", 0.3));
        }

        [TestCase(MailKind.Ada, null, "adaCarta")]
        [TestCase(MailKind.Letter, null, "adaCarta")]
        [TestCase(MailKind.Order, "E03", "E03")]
        [TestCase(MailKind.Thanks, "E01", "E01")]
        public void PostmarkKey_ByKind_IsTheHtmlGWseloKey(MailKind kind, string orderId, string expected)
        {
            // HTML: drawLetter → GWselo(..., it.k === "ada" || it.k === "car" ? "adaCarta" : it.eid).
            Assert.AreEqual(expected, MailDesk.PostmarkKey(kind, orderId));
        }

        [TestCase(1, "AP 3 07")]
        [TestCase(3, "AP 5 07")]
        [TestCase(4, "AP 8 07")]
        public void PostmarkDate_Day_IsTheMonthAbbreviationDayAndYear(int day, string expected)
        {
            // HTML: GWcarimbo, "{ab} {n} 07" com abril → AP (dia 1 = qua 3/4, pula o fim de semana).
            Assert.AreEqual(expected, MailDesk.PostmarkDate(day));
        }

        [TestCase(MailKind.Order, "E02", LetterAttachment.DavyNote)]
        [TestCase(MailKind.Order, "E01", LetterAttachment.Sketch)]
        [TestCase(MailKind.Order, "E05", LetterAttachment.Sketch)]
        [TestCase(MailKind.Order, "E03", LetterAttachment.Plan)]
        [TestCase(MailKind.Order, "E09", LetterAttachment.Plan)]
        [TestCase(MailKind.Thanks, "E01", LetterAttachment.None)]
        [TestCase(MailKind.Ada, null, LetterAttachment.None)]
        public void Attachment_ByKindAndOrder_IsTheHtmlPaper(MailKind kind, string orderId, LetterAttachment expected)
        {
            // HTML: correio, n.att = E02 → drawDavy; NV.postal → planta; outra encomenda → drawSketch.
            Assert.AreEqual(expected, MailDesk.Attachment(C, kind, orderId));
        }
    }
}
