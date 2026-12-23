using System.Collections.Generic;
using Glasswright.Core.Economy;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Economy
{
    /// <summary>B05 · pagamento. Compara PaymentRules com f.pagamento (A0) e f.pagamentoPedido (Xa) da bancada.</summary>
    public sealed class PaymentRulesTests
    {
        private static IEnumerable<GoldenCase> OrderCases() => Golden.Cases("payment", "pagamento");
        private static IEnumerable<GoldenCase> SkipCleaningCases() => Golden.Cases("payment", "pagamentoSemLimpeza");
        private static IEnumerable<GoldenCase> RequestCases() => Golden.Cases("payment", "pagamentoPedido");

        private static OrderTerms Terms(string orderId)
        {
            var o = HtmlData.Orders[orderId]!;
            return new OrderTerms(
                letterCoins: o["moedas"]!.Value<int>(),
                level: o["nivel"]!.Value<int>(),
                dirtySheets: o["sujas"]!.Value<int>(),
                partialPercent: o["parcial"]!.Value<int>());
        }

        [TestCaseSource(nameof(OrderCases))]
        public void OrderPayment_FreshGame_MatchesHtml(GoldenCase c) => AssertPayment(c, skipCleaning: false);

        [TestCaseSource(nameof(SkipCleaningCases))]
        public void OrderPayment_HouseDoesTheCleaning_PaysNoDirtySheets(GoldenCase c) => AssertPayment(c, skipCleaning: true);

        private static void AssertPayment(GoldenCase c, bool skipCleaning)
        {
            var terms = Terms(c.Args[0].Value<string>());
            var piecesArg = c.Args[1];

            // f.pagamento sem peças, num jogo novo: o registro da encomenda já existe com o tamanho nominal (M2.tamanho)
            // e escala real, então a conta usa esse tamanho, com o desconto de restauro parcial.
            var nominalSize = HtmlData.Orders[c.Args[0].Value<string>()]!["tamanho"]!.Value<int>();
            var payment = piecesArg.Type == JTokenType.Null
                ? PaymentRules.QuotePayment(terms, tablePieces: null, recordSize: nominalSize, shortScale: false, skipCleaning)
                : PaymentRules.OrderPayment(terms, piecesArg.Value<int>(), PaymentRules.DirtySheets(terms, skipCleaning));

            var r = (JObject)c.Result;
            var parts = (JObject)r["partes"]!;
            Assert.AreEqual(r["total"]!.Value<int>(), payment.Total, "total");
            Assert.AreEqual(parts["carta"]!.Value<int>(), payment.Letter, "carta");
            Assert.AreEqual(parts["pecas"]!.Value<int>(), payment.Pieces, "peças");
            Assert.AreEqual(parts["sujas"]!.Value<int>(), payment.Dirty, "sujas");
            Assert.AreEqual(parts["nivel"]!.Value<int>(), payment.Level, "nível");
            Assert.AreEqual(r["n"]!.Value<int>(), payment.PieceCount, "n");
        }

        [Test]
        public void QuotePayment_WithTablePiecesAndHouseCleaning_PaysNoDirtySheets()
        {
            // HTML: f.pagamento, r.pecas != null → A0({...t, parcial: 0}, r.pecas, s), s = 0 com a limpeza "pular".
            var terms = new OrderTerms(60, 1, 3, 25);
            Assert.AreEqual(15, PaymentRules.QuotePayment(terms, 108, 108, false).Dirty);
            Assert.AreEqual(0, PaymentRules.QuotePayment(terms, 108, 108, false, skipCleaning: true).Dirty);
        }

        [TestCaseSource(nameof(RequestCases))]
        public void RequestPayment_MatchesHtml(GoldenCase c)
        {
            int? size = c.Args[0].Type == JTokenType.Null ? (int?)null : c.Args[0].Value<int>();
            Assert.AreEqual(c.Result.Value<int>(), PaymentRules.RequestPayment(size));
        }

        [Test]
        public void QuotePayment_WithTablePieces_IgnoresPartialRestoration()
        {
            // HTML: f.pagamento — com peças na mesa, A0({...t, parcial: 0}, r.pecas)
            var terms = new OrderTerms(70, 3, 0, 25);
            var quote = PaymentRules.QuotePayment(terms, tablePieces: 108, recordSize: 108, shortScale: false);
            Assert.AreEqual(PaymentRules.OrderPayment(terms.WithoutPartial(), 108, 0).Total, quote.Total);
        }

        [Test]
        public void QuotePayment_WithoutRecordOrShortScale_EstimatesFromLetter()
        {
            // HTML: f.pagamento — sem tamanho real, Math.round((moedas || 60) × 1,6)
            var terms = new OrderTerms(30, 1, 0, 0);
            Assert.AreEqual(48, PaymentRules.QuotePayment(terms, null, null, false).PieceCount);
            Assert.AreEqual(48, PaymentRules.QuotePayment(terms, null, 30, shortScale: true).PieceCount);
            Assert.AreEqual(96, PaymentRules.QuotePayment(new OrderTerms(0, 1, 0, 0), null, null, false).PieceCount);
        }

        [Test]
        public void OrderPayment_PartsAlwaysSumToTotal()
        {
            var p = PaymentRules.OrderPayment(new OrderTerms(70, 3, 0, 25), 49, 0);
            Assert.AreEqual(p.Total, p.Letter + p.Pieces + p.Dirty + p.Level);
            Assert.AreEqual(0, p.Total % 5);
        }

        // HTML: NV.pagaPrev(eid) = f.pagamento(eid, Z2.v10.alvo || M2.tamanho).total, lido do jogo no dia 1.
        [TestCase("E01", 30)]
        [TestCase("E02", 60)]
        [TestCase("E03", 50)]
        [TestCase("E05", 95)]
        [TestCase("E06", 70)]
        [TestCase("E09", 85)]
        [TestCase("E04", 65)]
        [TestCase("E07", 65)]
        [TestCase("E08", 15)]
        [TestCase("E10", 80)]
        [TestCase("E11", 40)]
        [TestCase("E12", 65)]
        public void PreviewPayment_TheCardPieces_IsTheHtmlPagaPrev(string orderId, int expected)
        {
            var c = Glasswright.Core.Tests.Support.HtmlContent.Instance;
            Assert.AreEqual(expected, PaymentRules.PreviewPayment(c.Terms(orderId), c.CardPieces(orderId)).Total);
        }
    }
}
