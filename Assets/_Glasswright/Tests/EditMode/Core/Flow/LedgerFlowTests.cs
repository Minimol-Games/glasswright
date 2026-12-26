using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// B15 · livro-caixa: cada entrada e saída da lata com dia, motivo, valor e saldo; até 60 linhas; "Acerto da lata"
    /// quando a lata e o livro saem de passo. HTML: GWL8 CX (L18672): ini, add e olha (motivo inferido).
    /// </summary>
    public sealed class LedgerFlowTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState Game()
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            GlassFlow.Init(s, C);
            return s;
        }

        private static void AssertLine(LedgerEntry e, int day, LedgerReason reason, int amount, int balance)
        {
            Assert.AreEqual(day, e.Day, "dia");
            Assert.AreEqual(reason, e.Reason, "motivo");
            Assert.AreEqual(amount, e.Amount, "valor");
            Assert.AreEqual(balance, e.Balance, "saldo");
        }

        [Test]
        public void Record_FirstLineWithCoinsAlreadyInTheTin_OpensWithAdasTin()
        {
            var s = Game();
            s.Coins = 40 + 30;

            LedgerFlow.Record(s, 30, LedgerReason.Voucher);

            Assert.AreEqual(2, s.Ledger.Count);
            AssertLine(s.Ledger[0], 1, LedgerReason.AdaTin, 40, 40);
            AssertLine(s.Ledger[1], 1, LedgerReason.Voucher, 30, 70);
        }

        [Test]
        public void Record_FirstLineAfterDayOne_OpensWithThePreviousBalance()
        {
            var s = Game();
            s.Day = 4;
            s.Coins = 100 - 15;

            LedgerFlow.Record(s, -15, LedgerReason.Purchase);

            AssertLine(s.Ledger[0], 4, LedgerReason.PreviousBalance, 100, 100);
            AssertLine(s.Ledger[1], 4, LedgerReason.Purchase, -15, 85);
        }

        [Test]
        public void Record_EmptyTin_HasNoOpeningLine()
        {
            var s = Game();
            s.Coins = 30;

            LedgerFlow.Record(s, 30, LedgerReason.Voucher);

            Assert.AreEqual(1, s.Ledger.Count);
            AssertLine(s.Ledger[0], 1, LedgerReason.Voucher, 30, 30);
        }

        [Test]
        public void Record_TinOutOfStepWithTheBook_AddsATinAdjustmentFirst()
        {
            var s = Game();
            s.Coins = 30;
            LedgerFlow.Record(s, 30, LedgerReason.Voucher);
            s.Coins = 50; // mudou sem passar pelo livro
            s.Coins += 20;

            LedgerFlow.Record(s, 20, LedgerReason.Voucher);

            Assert.AreEqual(3, s.Ledger.Count);
            AssertLine(s.Ledger[1], 1, LedgerReason.TinAdjustment, 20, 50);
            AssertLine(s.Ledger[2], 1, LedgerReason.Voucher, 20, 70);
        }

        [Test]
        public void Record_KeepsOnlyTheLastSixtyLines()
        {
            var s = Game();
            for (var i = 1; i <= 70; i++)
            {
                s.Coins += i;
                LedgerFlow.Record(s, i, LedgerReason.Voucher);
            }

            Assert.AreEqual(LedgerFlow.MaxEntries, s.Ledger.Count);
            Assert.AreEqual(11, s.Ledger[0].Amount);
            Assert.AreEqual(s.Coins, s.Ledger.Last().Balance);
        }

        [Test]
        public void ReadPayment_OrderPayment_NamesTheOrders()
        {
            var s = Game();
            s.Pending.Add(new PendingPayment { OrderId = "E01", Total = 30, Mailed = true });
            s.Pending.Add(new PendingPayment { OrderId = "E02", Total = 45, Mailed = true });
            s.Mail.Add(new MailItem { Kind = MailKind.Payment, OrderId = "E01", OrderIds = new List<string> { "E01", "E02" } });

            MailFlow.ReadNext(s, C);

            Assert.AreEqual(1, s.Ledger.Count);
            AssertLine(s.Ledger[0], 1, LedgerReason.OrderPayment, 75, 75);
            CollectionAssert.AreEqual(new[] { "E01", "E02" }, s.Ledger[0].Ids);
        }

        [Test]
        public void ReadPayment_GalleryVoucher_IsThePembrokeVoucher()
        {
            var s = Game();
            s.Pending.Add(new PendingPayment { OrderId = "GAL1", Gallery = true, Total = 110, Mailed = true });
            s.Mail.Add(new MailItem { Kind = MailKind.Payment, Gallery = true, OrderId = "GAL1", OrderIds = new List<string> { "GAL1" } });

            MailFlow.ReadNext(s, C);

            AssertLine(s.Ledger.Single(), 1, LedgerReason.GalleryVoucher, 110, 110);
        }

        [Test]
        public void GlassCoBuy_OneLinePerSheetAndTool()
        {
            // HTML: GWL8 pay — CX.add por folha ("nome, q m²") e por ferramenta.
            var s = Game();
            s.Coins = 500;
            var lines = new[] { GlassCoLine.Glass("az", 1.2, 4), GlassCoLine.Tool("L04") };
            var glassPrice = GlassCoFlow.LinePrice(C, lines[0]);

            GlassCoFlow.Buy(s, C, lines);

            Assert.AreEqual(3, s.Ledger.Count);
            AssertLine(s.Ledger[0], 1, LedgerReason.AdaTin, 500, 500);
            AssertLine(s.Ledger[1], 1, LedgerReason.Glass, -glassPrice, 500 - glassPrice);
            Assert.AreEqual("az", s.Ledger[1].Family);
            Assert.AreEqual(4, s.Ledger[1].Sheet, "o livro-caixa diz o nome da folha");
            Assert.AreEqual(1.2, s.Ledger[1].SquareMeters, 1e-9);
            AssertLine(s.Ledger[2], 1, LedgerReason.Tool, -C.ToolPrice("L04"), s.Coins);
            CollectionAssert.AreEqual(new[] { "L04" }, s.Ledger[2].Ids);
        }

        [Test]
        public void RecordsOrder_OneLineNamingEachRecord()
        {
            var s = Game();
            s.Coins = 100;

            RecordsFlow.Order(s, C, new[] { "padaria", "biblioteca" });

            AssertLine(s.Ledger[1], 1, LedgerReason.Records, -35, 65);
            CollectionAssert.AreEqual(new[] { "padaria", "biblioteca" }, s.Ledger[1].Ids);
        }

        [Test]
        public void GalleryQuickOrder_IsAPurchase()
        {
            var s = Game();
            s.Coins = 100;

            var cost = GalleryFlow.QuickOrder(s, C, new GlassAmounts().Set("az", 0.3));

            AssertLine(s.Ledger.Last(), 1, LedgerReason.Purchase, -cost, 100 - cost);
        }

        [Test]
        public void Demo_EveryCoinGoesThroughTheBook()
        {
            var s = ScriptedPlayer.PlayDemo(C, new System.Text.StringBuilder());

            Assert.IsNotEmpty(s.Ledger);
            Assert.AreEqual(s.Coins, s.Ledger.Last().Balance);
            Assert.IsFalse(s.Ledger.Any(e => e.Reason == LedgerReason.TinAdjustment), "a demo nunca sai de passo");
            for (var i = 1; i < s.Ledger.Count; i++)
                Assert.AreEqual(s.Ledger[i - 1].Balance + s.Ledger[i].Amount, s.Ledger[i].Balance, "linha " + i);
            // As seis encomendas pagas aparecem pelo nome.
            var paid = s.Ledger.Where(e => e.Reason == LedgerReason.OrderPayment).SelectMany(e => e.Ids).ToList();
            CollectionAssert.AreEquivalent(C.OrderSequence, paid);
        }
    }
}
