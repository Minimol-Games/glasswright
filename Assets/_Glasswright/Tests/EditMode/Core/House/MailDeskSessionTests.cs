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

        [Test]
        public void Keep_ABundleOnTheCentre_ReadsItAtOnce()
        {
            // Por enquanto o barbante e o postal não têm gesto: guardar lê direto (desvio da fatia, C11).
            var s = Game(new MailItem { Kind = MailKind.Postcard });
            var desk = new MailDeskSession(s, C);
            desk.Next();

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
    }
}
