using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// B13 · discos do catálogo por correspondência (Anjo Escrevente). HTML: NV.discosInit, discoPedir, discoChegaDia,
    /// discoChega (chamado por diaAvanca) e discoAbrir (app.js L20812–20890). Na demo vendem-se padaria, sala e biblioteca.
    /// </summary>
    public sealed class RecordsFlowTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState Game(int coins = 100)
        {
            var s = NewGameFactory.Create(C);
            s.Coins = coins;
            return s;
        }

        [Test]
        public void NewGame_OwnsOnlyTheHouseRecord()
        {
            CollectionAssert.AreEqual(new[] { "oficina" }, Game().OwnedRecords);
        }

        [Test]
        public void Order_PaysAndSetsArrivalTwoAgendaDaysLater()
        {
            var s = Game(100);

            Assert.AreEqual(RecordOrderResult.Ordered, RecordsFlow.Order(s, C, new[] { "padaria", "biblioteca" }));

            Assert.AreEqual(100 - 15 - 20, s.Coins);
            Assert.AreEqual(2, s.OrderedRecords.Count);
            Assert.AreEqual(RecordsFlow.ArrivalDay(s, C, 1), s.OrderedRecords[0].ArrivalDay);
            Assert.AreEqual(3, s.OrderedRecords[0].ArrivalDay); // dia 1 + prazo de 2 pela agenda (saltos de 1)
        }

        [Test]
        public void Order_FiltersOwnedRepeatedAndNotForSale()
        {
            // HTML: discoPedir — só discos à venda na demo, sem repetir, sem os que já tem ou pediu
            var s = Game(100);
            Assert.AreEqual(RecordOrderResult.Nothing, RecordsFlow.Order(s, C, new[] { "oficina", "capela", "inexistente" }));
            RecordsFlow.Order(s, C, new[] { "padaria" });
            Assert.AreEqual(RecordOrderResult.Nothing, RecordsFlow.Order(s, C, new[] { "padaria", "padaria" }));
        }

        [Test]
        public void Order_WithoutCoins_IsRefused()
        {
            var s = Game(10);
            Assert.AreEqual(RecordOrderResult.NotEnoughCoins, RecordsFlow.Order(s, C, new[] { "padaria" }));
            Assert.AreEqual(10, s.Coins);
        }

        [Test]
        public void NewDay_OnArrivalDay_BringsRecordMail()
        {
            var s = Game(100);
            s.Mail.Clear();
            RecordsFlow.Order(s, C, new[] { "sala" });

            DayFlow.NewDay(s, C);
            Assert.IsFalse(s.Mail.Any(m => m.Kind == MailKind.Record), "dia 2: ainda não");

            DayFlow.NewDay(s, C);
            var mail = s.Mail.Single(m => m.Kind == MailKind.Record);
            CollectionAssert.AreEqual(new[] { "sala" }, mail.RecordIds);
            Assert.IsTrue(s.OrderedRecords[0].Mailed);
        }

        [Test]
        public void Open_AddsToCabinetAndClearsTheOrder()
        {
            var s = Game(100);
            RecordsFlow.Order(s, C, new[] { "sala" });

            RecordsFlow.Open(s, new[] { "sala" });

            CollectionAssert.Contains(s.OwnedRecords, "sala");
            Assert.AreEqual(0, s.OrderedRecords.Count);
        }
    }
}
