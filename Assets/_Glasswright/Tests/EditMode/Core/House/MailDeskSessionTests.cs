using System.Collections.Generic;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C11 · a mesa do correio, uma carta por vez: a primeira da fila vai ao centro, a carta abre com um gesto e
    /// "Ler e guardar" a lê e traz a próxima; sem cartas, o correio do dia está lido.
    /// HTML: correio n.sub (0 → 1 → 2 → 0, 3 no fim), kindObj, n.next, n.done1, n.finish.
    /// </summary>
    public sealed class MailDeskSessionTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState Game(params MailItem[] mail)
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            s.Mail.AddRange(mail);
            return s;
        }

        [TestCase(MailKind.Ada, MailDeskObject.Letter)]
        [TestCase(MailKind.Order, MailDeskObject.Letter)]
        [TestCase(MailKind.Thanks, MailDeskObject.Letter)]
        [TestCase(MailKind.Letter, MailDeskObject.Letter)]
        [TestCase(MailKind.Payment, MailDeskObject.Bundle)]
        [TestCase(MailKind.Package, MailDeskObject.Bundle)]
        [TestCase(MailKind.Record, MailDeskObject.Bundle)]
        [TestCase(MailKind.Postcard, MailDeskObject.Postcard)]
        public void ObjectFor_Kind_IsTheHtmlKindObj(MailKind kind, MailDeskObject expected)
        {
            // HTML: kindObj = pag, pres, disco → g (barbante); postal → S; o resto → l (carta com lacre).
            Assert.AreEqual(expected, MailDesk.ObjectFor(kind));
        }

        [Test]
        public void Next_WithMail_PutsTheFirstOnTheCentre()
        {
            var ada = new MailItem { Kind = MailKind.Ada };
            var s = Game(ada, MailItem.LetterFrom("ada2"));
            var desk = new MailDeskSession(s, C);

            desk.Next();

            Assert.AreEqual(MailDeskStep.Ready, desk.Step);
            Assert.AreSame(ada, desk.Current);
            Assert.AreEqual(MailDeskObject.Letter, desk.CurrentObject);
            Assert.AreEqual(1, desk.PileSheets, "a do centro sai da pilha");
        }

        [Test]
        public void Next_EmptyDesk_FinishesTheMail()
        {
            var s = Game();
            s.MailDone = false;
            var desk = new MailDeskSession(s, C);

            desk.Next();

            Assert.AreEqual(MailDeskStep.Done, desk.Step);
            Assert.IsNull(desk.Current);
            Assert.IsTrue(s.MailDone);
        }

        [Test]
        public void Open_ALetterOnTheCentre_OpensIt()
        {
            var desk = new MailDeskSession(Game(new MailItem { Kind = MailKind.Ada }), C);
            desk.Next();

            Assert.IsTrue(desk.Open());
            Assert.AreEqual(MailDeskStep.Open, desk.Step);
        }

        [Test]
        public void Open_BeforeTheLetterArrives_DoesNothing()
        {
            var desk = new MailDeskSession(Game(new MailItem { Kind = MailKind.Ada }), C);

            Assert.IsFalse(desk.Open());
            Assert.AreEqual(MailDeskStep.Waiting, desk.Step);
        }

        [Test]
        public void Keep_TheOpenAdaLetter_ReadsItAndBringsTheNext()
        {
            // HTML: tap de "Ler e guardar" → de.ftue = 1, bilhete "carta", done1 → n.next.
            var ada = new MailItem { Kind = MailKind.Ada };
            var s = Game(ada, MailItem.LetterFrom("ada2"));
            var desk = new MailDeskSession(s, C);
            desk.Next();
            desk.Open();

            var read = desk.Keep();

            Assert.AreSame(ada, read);
            Assert.AreEqual(1, s.Ftue);
            Assert.AreEqual(MailDeskStep.Ready, desk.Step, "a próxima vem ao centro");
            Assert.AreEqual(MailKind.Letter, desk.Current.Kind);
        }

        [Test]
        public void Keep_ALetterNotYetOpen_DoesNothing()
        {
            var s = Game(new MailItem { Kind = MailKind.Ada });
            var desk = new MailDeskSession(s, C);
            desk.Next();

            Assert.IsNull(desk.Keep());
            Assert.AreEqual(0, s.Ftue);
            Assert.AreEqual(MailDeskStep.Ready, desk.Step);
        }

        [Test]
        public void Keep_TheLastLetter_FinishesTheMail()
        {
            var s = Game(MailItem.LetterFrom("ada2"));
            var desk = new MailDeskSession(s, C);
            desk.Next();
            desk.Open();

            desk.Keep();

            Assert.AreEqual(MailDeskStep.Done, desk.Step);
            Assert.IsNull(desk.Current);
            Assert.IsTrue(s.MailDone);
            Assert.AreEqual(0, desk.PileSheets);
        }

        [TestCase(MailKind.Package)]
        [TestCase(MailKind.Record)]
        public void Bundle_APackageOrRecord_PullsTheStringBeforeItIsKept(MailKind kind)
        {
            // HTML: rt "Puxar o barbante" vale para pag, pres e disco; o banner "Guardar" faz o done1.
            var s = Game(new MailItem { Kind = kind, Package = new List<string> { "L05" }, RecordIds = new List<string> { "padaria" } });
            var desk = new MailDeskSession(s, C);
            desk.Next();

            Assert.IsNull(desk.Keep(), "o barbante vem antes");
            Assert.IsTrue(desk.Open());
            Assert.IsNotNull(desk.Keep());
            Assert.AreEqual(MailDeskStep.Done, desk.Step);
        }

        [Test]
        public void Keep_TheAdaLetter_LeavesItsMessage()
        {
            var desk = new MailDeskSession(Game(new MailItem { Kind = MailKind.Ada }), C);
            desk.Next();
            Assert.AreEqual(MailKeepAction.ReadAndKeep, desk.CurrentKeep);
            desk.Open();

            desk.Keep();

            Assert.AreEqual(MailKeptMessage.AdaInTheNotebook, desk.LastMessage);
            Assert.AreEqual("", desk.LastOrderId ?? "");
        }

        [Test]
        public void Keep_AnOrderLetter_AcceptsItAndKeepsTheOrderForTheMessage()
        {
            var s = Game(MailItem.Order("E01"));
            s.Orders["E01"] = OrderStage.Letter;
            var desk = new MailDeskSession(s, C);
            desk.Next();
            Assert.AreEqual(MailKeepAction.AcceptOrder, desk.CurrentKeep);
            desk.Open();

            desk.Keep();

            Assert.AreEqual(MailKeptMessage.OrderAccepted, desk.LastMessage);
            Assert.AreEqual("E01", desk.LastOrderId);
            Assert.AreEqual(OrderStage.Accepted, s.Orders["E01"]);
        }

        private static MailDeskSession OpenOrderWhileE01IsInProgress(GameState s, string orderId)
        {
            s.Orders["E01"] = OrderStage.Accepted;
            s.CurrentOrder = "E01";
            s.Orders[orderId] = OrderStage.Letter;
            var desk = new MailDeskSession(s, C);
            desk.Next();
            desk.Open();
            return desk;
        }

        [Test]
        public void Keep_E03GuardedTheFirstTime_BringsAdasGlassNoteOnce()
        {
            // HTML: tap de "Guardar" da enc com outra em curso: it.eid === "E03" && !de.vid.seen.e03 →
            // seen.e03 = 1, Bt(4.5, NV.vidAda("ada.vidroE03")), e o vidAda espera mais 0,4 s.
            var s = Game(MailItem.Order("E03"), MailItem.Order("E03"));
            var desk = OpenOrderWhileE01IsInProgress(s, "E03");

            desk.Keep();

            Assert.AreEqual(4.9, desk.AdaGlassNoteDelay, 1e-9);
            Assert.IsTrue(s.Glass.Seen.Contains("e03"));

            desk.Open();
            desk.Keep();
            Assert.AreEqual(0, desk.AdaGlassNoteDelay, "só na primeira vez");
        }

        [Test]
        public void Keep_AnotherOrderGuarded_HasNoAdaNote()
        {
            var s = Game(MailItem.Order("E02"));
            var desk = OpenOrderWhileE01IsInProgress(s, "E02");

            desk.Keep();

            Assert.AreEqual(0, desk.AdaGlassNoteDelay);
            Assert.IsFalse(s.Glass.Seen.Contains("e03"));
        }

        [Test]
        public void Keep_E03Accepted_HasNoAdaNote()
        {
            // A E03 é por correio: o aceite usa a frase do NV.postal e não chama o NV.vidAvisoAceite.
            var s = Game(MailItem.Order("E03"));
            s.Orders["E03"] = OrderStage.Letter;
            var desk = new MailDeskSession(s, C);
            desk.Next();
            desk.Open();

            desk.Keep();

            Assert.AreEqual(MailKeptMessage.OrderAcceptedByPost, desk.LastMessage);
            Assert.AreEqual(0, desk.AdaGlassNoteDelay);
        }

        [Test]
        public void Postcard_FlipsBeforeItIsKept_AndGoesToTheNotebook()
        {
            // HTML: rt "Virar o postal" (n.sub 1 → 2) e "Guardar o postal" → n.done1(f15494a7), de.bil "postal".
            var s = Game(new MailItem { Kind = MailKind.Postcard });
            var desk = new MailDeskSession(s, C);
            desk.Next();
            Assert.AreEqual(MailDeskObject.Postcard, desk.CurrentObject);

            Assert.IsNull(desk.Keep(), "o postal se vira antes de guardar");
            Assert.IsTrue(desk.Open());
            Assert.AreEqual(MailDeskStep.Open, desk.Step);

            Assert.IsNotNull(desk.Keep());
            Assert.AreEqual(MailKeptMessage.PostcardInTheNotebook, desk.LastMessage);
            Assert.IsTrue(s.Notes.Contains("postal"));
            Assert.AreEqual(MailDeskStep.Done, desk.Step);
        }

        [TestCase(Glasswright.Core.Options.PlayStyle.Cozy, true)]
        [TestCase(Glasswright.Core.Options.PlayStyle.Workshop, false)]
        public void PostcardMentionsGifts_OnlyInTheCozyStyle(Glasswright.Core.Options.PlayStyle style, bool gifts)
        {
            // HTML: NV.ftue("postal.texto")(NV.X.f.s.presetBase === "aconchego").
            var s = Game();
            s.PlayStyle = style;
            Assert.AreEqual(gifts, MailDesk.PostcardMentionsGifts(s));
        }

        [Test]
        public void PaymentBundle_PullsTheStringBeforeTheCoinsGoToTheTin()
        {
            // HTML: rt "Puxar o barbante" (n.sub 1 → 2,5, Oe.banner) e "Guardar na lata" (de.coins += pd.total, done1).
            var s = Game(new MailItem { Kind = MailKind.Payment, OrderId = "E01" });
            s.Pending.Add(new PendingPayment { OrderId = "E01", Total = 85, Mailed = true });
            var desk = new MailDeskSession(s, C);
            desk.Next();

            Assert.IsNull(desk.Keep(), "o barbante vem antes");
            Assert.IsTrue(desk.Open());
            Assert.AreEqual(0, s.Coins);
            Assert.IsNotNull(desk.Keep());
            Assert.AreEqual(85, s.Coins);
        }

        [Test]
        public void PaymentBannerFor_SumsThePaidOrders_AndOnlyTheClientsHaveANote()
        {
            var s = Game();
            s.Pending.Add(new PendingPayment { OrderId = "E01", Total = 85 });
            s.Pending.Add(new PendingPayment { OrderId = "G1", Total = 180, Gallery = true });
            s.Pending.Add(new PendingPayment { OrderId = "E02", Total = 120 });
            var b = MailDesk.PaymentBannerFor(s, new MailItem { Kind = MailKind.Payment, OrderIds = new List<string> { "E01", "G1" } });

            Assert.AreEqual(265, b.Total);
            CollectionAssert.AreEqual(new[] { "E01", "G1" }, b.OrderIds);
            CollectionAssert.AreEqual(new[] { new KeyValuePair<string, int>("E01", 85) }, b.Receipts);
            Assert.IsFalse(b.GalleryVoucher);
            Assert.IsTrue(MailDesk.PaymentBannerFor(s, new MailItem { Kind = MailKind.Payment, OrderId = "G1" }).GalleryVoucher);
            Assert.IsNull(MailDesk.PaymentBannerFor(s, new MailItem { Kind = MailKind.Package }));
        }

        [TestCase(MailKind.Ada, MailDeskHint.RunTheSpatula, MailDeskHint.ReadCalmly)]
        [TestCase(MailKind.Letter, MailDeskHint.RunTheSpatula, MailDeskHint.ReadCalmly)]
        [TestCase(MailKind.Thanks, MailDeskHint.RunTheSpatula, MailDeskHint.ThanksToTheWall)]
        [TestCase(MailKind.Postcard, MailDeskHint.TurnThePostcard, MailDeskHint.PostcardToTheNotebook)]
        [TestCase(MailKind.Payment, MailDeskHint.PullTheString, MailDeskHint.ShillingsToTheTin)]
        [TestCase(MailKind.Package, MailDeskHint.PackagePullTheString, MailDeskHint.PackageFromGlassCo)]
        [TestCase(MailKind.Record, MailDeskHint.RecordPullTheString, MailDeskHint.RecordCaption)]
        public void Hint_FollowsTheItemAndTheStep(MailKind kind, MailDeskHint ready, MailDeskHint open)
        {
            // HTML: correio hint(n), n.sub 1 e 2.
            var desk = new MailDeskSession(Game(new MailItem { Kind = kind, OrderId = "E01" }), C);
            Assert.AreEqual(MailDeskHint.None, desk.Hint, "nada no centro ainda");
            desk.Next();
            Assert.AreEqual(ready, desk.Hint);
            Assert.IsTrue(desk.Open());
            Assert.AreEqual(open, desk.Hint);
        }

        [Test]
        public void Hint_AnOrderLetterShortOfGlass_SaysSo()
        {
            var s = Game(MailItem.Order("E01"));
            var expected = GlassFlow.HasGlassFor(s, C, "E01") ? MailDeskHint.ReadCalmly : MailDeskHint.ReadCalmlyShortOfGlass;
            Assert.AreEqual(expected, MailDesk.HintFor(s, C, MailDeskStep.Open, s.Mail[0]));
            s.Glass.Stock = new Glasswright.Core.Glass.GlassAmounts();
            Assert.AreEqual(MailDeskHint.ReadCalmlyShortOfGlass, MailDesk.HintFor(s, C, MailDeskStep.Open, s.Mail[0]));
        }

        [Test]
        public void Hint_TheEmptyDesk_SaysWhetherThePileHasMore()
        {
            var s = Game();
            Assert.AreEqual(MailDeskHint.NothingMoreToday, MailDesk.HintFor(s, C, MailDeskStep.Done, null));
            s.Mail.Add(new MailItem { Kind = MailKind.Ada });
            Assert.AreEqual(MailDeskHint.StillMailInThePile, MailDesk.HintFor(s, C, MailDeskStep.Done, null));
        }
    }
}
