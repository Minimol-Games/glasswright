using System.Linq;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C01, E12 · virar a folha (HTML: NV.virarLiberado, NV.aCaminho, NV.cartaNova, NV.virarPrev).</summary>
    public sealed class DayTurnTests
    {
        private static readonly HtmlContent C = HtmlContent.Instance;

        [Test]
        public void Unlocked_OnlyAfterTheFirstDeliveryOrDay()
        {
            var s = new GameState();
            Assert.IsFalse(DayTurn.Unlocked(s), "dia 1, batida 0, nada entregue");
            s.Orders["E01"] = OrderStage.Delivered;
            Assert.IsTrue(DayTurn.Unlocked(s));
            Assert.IsTrue(DayTurn.Unlocked(new GameState { Day = 2 }));
            Assert.IsTrue(DayTurn.Unlocked(new GameState { Beat = 1 }));
        }

        [Test]
        public void Arriving_GlassPackageRecordsByDayAndPayments_InTheHtmlOrder()
        {
            var s = new GameState { Day = 3, Beat = 2 };
            s.Pending.Add(new PendingPayment { OrderId = "E01" });
            s.Pending.Add(new PendingPayment { OrderId = "E02", Mailed = true });
            s.Pending.Add(new PendingPayment { OrderId = "E05", RecordsOnly = true });
            s.OrderedRecords.Add(new RecordOrder { RecordId = "n2", ArrivalDay = 5 });
            s.OrderedRecords.Add(new RecordOrder { RecordId = "n1", ArrivalDay = 4 });
            s.OrderedRecords.Add(new RecordOrder { RecordId = "n3", ArrivalDay = 4 });
            s.OrderedRecords.Add(new RecordOrder { RecordId = "n4", ArrivalDay = 3, Mailed = true });
            s.Package.Add("lupa");
            s.Glass = new GlassState { Ordered = new GlassAmounts().Set("az", 0.4) };

            var got = DayTurn.Arriving(s, C).Select(q => $"{q.Kind}:{q.Day}:{q.OrderId}").ToArray();
            CollectionAssert.AreEqual(new[] { "Glass:0:", "Package:4:", "Record:4:", "Record:5:", "Payment:0:E01" }, got);
        }

        [Test]
        public void Preview_LettersThenCartBlock()
        {
            var s = new GameState { Day = 2, Beat = 1 };
            s.Glass = new GlassState { Cargo = new GlassAmounts().Set("az", 0.4) };
            Assert.AreEqual(DayTurnKind.Cart, DayTurn.Preview(s, C).Kind);
            s.Mail.Add(new MailItem { Kind = MailKind.Payment });
            Assert.AreEqual(DayTurnKind.Letters, DayTurn.Preview(s, C).Kind, "as cartas vêm antes da charrete");
        }

        [Test]
        public void Preview_OpenOrderWithNothingComing_IsNothing_WithTheTableNote()
        {
            var s = new GameState { Day = 2, Beat = 1, CurrentOrder = "E02", Panels = PanelsLocation.Table };
            s.Orders["E02"] = OrderStage.Built;
            var p = DayTurn.Preview(s, C);
            Assert.AreEqual(DayTurnKind.Nothing, p.Kind);
            Assert.AreEqual("E02", p.OrderId);
            Assert.IsTrue(p.OnTheTable, "HTML: acrescimo_mesa");

            s.Pending.Add(new PendingPayment { OrderId = "E01" });
            p = DayTurn.Preview(s, C);
            Assert.AreEqual(DayTurnKind.Ok, p.Kind);
            Assert.AreEqual(DayTurnMessage.OnTheWay, p.Message);
        }

        [Test]
        public void Preview_NoOpenOrder_NewLetterOnAFreeDay_OrNoLetterAtTheEnd()
        {
            var s = new GameState { Day = 3, Beat = 2 }; // batida 2 é dia livre
            Assert.AreEqual(DayTurnMessage.NewLetter, DayTurn.Preview(s, C).Message);
            s.Pending.Add(new PendingPayment { OrderId = "E02" });
            Assert.AreEqual(DayTurnMessage.NewLetterWithItems, DayTurn.Preview(s, C).Message);

            var end = new GameState { Day = 10, Beat = C.Agenda.Count - 1 };
            Assert.AreEqual(DayTurnMessage.NoLetter, DayTurn.Preview(end, C).Message);
            end.Package.Add("lupa");
            Assert.AreEqual(DayTurnMessage.OnTheWay, DayTurn.Preview(end, C).Message);
        }

        [Test]
        public void Preview_RecordAfterTheNextMorning_GoesToLater()
        {
            var s = new GameState { Day = 3, Beat = 2 };
            s.OrderedRecords.Add(new RecordOrder { RecordId = "n1", ArrivalDay = 4 });
            s.OrderedRecords.Add(new RecordOrder { RecordId = "n2", ArrivalDay = 6 });
            var p = DayTurn.Preview(s, C);
            Assert.AreEqual(new[] { 4 }, p.Items.Select(q => q.Day).ToArray());
            Assert.AreEqual(new[] { 6 }, p.Later.Select(q => q.Day).ToArray());
        }
    }
}
