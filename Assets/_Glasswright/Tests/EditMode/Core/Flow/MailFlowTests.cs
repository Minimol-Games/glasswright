using System.Collections.Generic;
using Glasswright.Core.Economy;
using Glasswright.Core.Flow;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// C11/B05 · ler o correio da manhã: cada tipo de carta tem o seu efeito e sai da fila. HTML: tela "correio"
    /// (app.js L10476–10490 e o barbante do pagamento L10538–10600, done1 L10345) e NV.cartaLida.
    /// </summary>
    public sealed class MailFlowTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState Game()
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            return s;
        }

        [Test]
        public void AdaLetter_StartsTheTutorial_AndThePostmanBringsTheFirstOrder()
        {
            // HTML: correio (ada → ftue = 1, bilhete "carta") e o carteiro (L15469: com ftue === 1, NV.arrive("E01"))
            var s = NewGameFactory.Create(C);
            MailFlow.ReadNext(s, C);
            Assert.AreEqual(1, s.Ftue);
            CollectionAssert.Contains(s.Notes, "carta");
            Assert.AreEqual(0, s.Mail.Count, "a carta da Lucy só vem com o Sr. Pell");
            Assert.IsTrue(MailFlow.FirstPostmanDue(s));
            Assert.IsTrue(MailFlow.FirstPostman(s, C));
            Assert.AreEqual(2, s.Ftue);
            Assert.IsFalse(s.MailDone);
            Assert.IsFalse(MailFlow.FirstPostman(s, C), "ele só se apresenta uma vez");
            Assert.AreEqual(1, s.Mail.Count);
            Assert.AreEqual(MailKind.Order, s.Mail[0].Kind);
            Assert.AreEqual("E01", s.Mail[0].OrderId);
            Assert.AreEqual(OrderStage.Letter, s.Orders["E01"]);
        }

        [Test]
        public void OrderLetter_IsAccepted()
        {
            var s = Game();
            OrderFlow.Arrive(s, C, "E01");
            MailFlow.ReadNext(s, C);
            Assert.AreEqual("E01", s.CurrentOrder);
            Assert.AreEqual(OrderStage.Accepted, s.Orders["E01"]);
        }

        [Test]
        public void OrderLetter_WithAnotherOrderInProduction_IsGuarded()
        {
            var s = Game();
            OrderFlow.Arrive(s, C, "E01");
            MailFlow.ReadNext(s, C);
            s.Mail.Add(MailItem.Order("E02"));
            s.Orders["E02"] = OrderStage.Letter;

            MailFlow.ReadNext(s, C);

            CollectionAssert.Contains(s.Glass.Guarded, "E02");
            Assert.AreEqual("E01", s.CurrentOrder);
        }

        [Test]
        public void Payment_PutsTheTotalInTheTinAndKeepsTheReceipt()
        {
            var s = Game();
            s.Coins = 5;
            s.Pending.Add(new PendingPayment { OrderId = "E01", Total = 30, Mailed = true, Parts = new OrderPayment(30, 12, 18, 0, 0, 48) });
            s.Mail.Add(new MailItem { Kind = MailKind.Payment, OrderId = "E01", OrderIds = new List<string> { "E01" } });

            MailFlow.ReadNext(s, C);

            Assert.AreEqual(35, s.Coins);
            Assert.AreEqual(0, s.Pending.Count);
            Assert.AreEqual(30, s.Receipts["E01"]);
            Assert.AreEqual(18, s.ReceiptParts["E01"].Pieces, "E07: o caderno mostra as partes do recibo");
        }

        [Test]
        public void LooseLetter_IsKeptWithTheDayItWasRead()
        {
            var s = Game();
            s.Day = 3;
            s.Mail.Add(MailItem.LetterFrom("lucy"));

            MailFlow.ReadNext(s, C);

            Assert.AreEqual("lucy", s.KeptLetters[0].LetterId, "E07: o caderno guarda as cartas avulsas");
            Assert.AreEqual(3, s.KeptLetters[0].Day);
        }

        [Test]
        public void GalleryVoucher_PaysButKeepsNoReceipt()
        {
            var s = Game();
            s.Pending.Add(new PendingPayment { OrderId = "GAL1", Gallery = true, Total = 110, Mailed = true });
            s.Mail.Add(new MailItem { Kind = MailKind.Payment, Gallery = true, OrderId = "GAL1", OrderIds = new List<string> { "GAL1" } });

            MailFlow.ReadNext(s, C);

            Assert.AreEqual(110, s.Coins);
            Assert.IsFalse(s.Receipts.ContainsKey("GAL1"));
        }

        [Test]
        public void Thanks_GoesToTheWallAsALetter()
        {
            var s = Game();
            s.Mail.Add(new MailItem { Kind = MailKind.Thanks, OrderId = "E03" });
            MailFlow.ReadNext(s, C);
            Assert.AreEqual(1, s.Wall.Count);
            Assert.IsFalse(s.Wall[0].IsPhoto);
            Assert.AreEqual("E03", s.Wall[0].OrderId);
        }

        [Test]
        public void HaleCard_OpensTheAccountView_AndPembrokeUnlocksTheGallery()
        {
            var s = Game();
            s.Mail.Add(MailItem.LetterFrom("hale"));
            s.Mail.Add(MailItem.LetterFrom("pembroke"));
            MailFlow.ReadNext(s, C);
            Assert.IsTrue(s.HaleCardRead);
            MailFlow.ReadNext(s, C);
            Assert.IsTrue(s.GalleryUnlocked);
        }

        [Test]
        public void Package_MarksNewTools()
        {
            var s = Game();
            s.PackagesMailed.Add("L04");
            s.Mail.Add(new MailItem { Kind = MailKind.Package, OrderIds = new List<string>(), Package = new List<string> { "L04" } });
            MailFlow.ReadNext(s, C);
            CollectionAssert.Contains(s.NewTools, "L04");
            Assert.AreEqual(0, s.PackagesMailed.Count);
        }

        [Test]
        public void Records_GoToTheCabinet()
        {
            var s = Game();
            s.OrderedRecords.Add(new RecordOrder { RecordId = "sala", ArrivalDay = 1, Mailed = true });
            s.Mail.Add(new MailItem { Kind = MailKind.Record, RecordIds = new List<string> { "sala" } });
            MailFlow.ReadNext(s, C);
            CollectionAssert.Contains(s.OwnedRecords, "sala");
        }

        [Test]
        public void Postcard_IsKeptInTheNotebook()
        {
            var s = Game();
            s.Mail.Add(new MailItem { Kind = MailKind.Postcard });
            MailFlow.ReadNext(s, C);
            CollectionAssert.Contains(s.Notes, "postal");
        }

        [Test]
        public void Finish_EmptyDesk_MarksTheMailDone()
        {
            // HTML: correio n.finish → de.mailDone = !0.
            var s = Game();
            s.MailDone = false;

            MailFlow.Finish(s);

            Assert.IsTrue(s.MailDone);
        }
    }
}
