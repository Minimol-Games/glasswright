using System.Collections.Generic;
using Glasswright.Core.Glass;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Glass
{
    /// <summary>B06 · vidro como recurso. Compara GlassRules com as funções NV.* do HTML (Golden/glass.json).</summary>
    public sealed class GlassRulesTests
    {
        private static IEnumerable<GoldenCase> RoundCases() => Golden.Cases("glass", "r1");
        private static IEnumerable<GoldenCase> FormatCases() => Golden.Cases("glass", "m2Txt");
        private static IEnumerable<GoldenCase> AreaCases() => Golden.Cases("glass", "vidArea");
        private static IEnumerable<GoldenCase> NeedCases() => Golden.Cases("glass", "vidNeed");
        private static IEnumerable<GoldenCase> CostCases() => Golden.Cases("glass", "vidCusto");

        [TestCaseSource(nameof(RoundCases))]
        public void RoundTenth_MatchesHtml(GoldenCase c)
        {
            Assert.AreEqual(c.Result.Value<double>(), GlassRules.RoundTenth(c.Args[0].Value<double>()));
        }

        [TestCaseSource(nameof(FormatCases))]
        public void FormatSquareMeters_PtBr_MatchesHtml(GoldenCase c)
        {
            Assert.AreEqual(c.Result.Value<string>(), GlassRules.FormatSquareMeters(c.Args[0].Value<double>(), ','));
        }

        [TestCaseSource(nameof(AreaCases))]
        public void WindowArea_MatchesHtml(GoldenCase c)
        {
            var (w, h) = HtmlData.OrderWindowSize(c.Args[0].Value<string>());
            Assert.AreEqual(c.Result.Value<double>(), GlassRules.WindowArea(w, h));
        }

        [TestCaseSource(nameof(NeedCases))]
        public void Need_MatchesHtml_InHtmlOrder(GoldenCase c)
        {
            var orderId = c.Args[0].Value<string>();
            var (w, h) = HtmlData.OrderWindowSize(orderId);
            var splitJson = HtmlData.House["VIDSPLIT"]![orderId];
            var split = splitJson == null ? null : HtmlData.Amounts(splitJson);

            var need = GlassRules.Need(GlassRules.WindowArea(w, h), split);

            AssertAmounts((JObject)c.Result, need);
        }

        [TestCaseSource(nameof(CostCases))]
        public void Cost_MatchesHtml(GoldenCase c)
        {
            var need = HtmlData.Amounts(c.Args[0]);
            Assert.AreEqual(c.Result.Value<int>(), GlassRules.Cost(need, HtmlData.FamilyPrices()));
        }

        [Test]
        public void Need_WithoutSplit_UsesDefaultSplit()
        {
            // HTML: NV.vidNeed — encomenda sem VIDSPLIT usa { az: .5, am: .3, cl: .2 }
            var need = GlassRules.Need(1.0, null);
            CollectionAssert.AreEqual(new[] { "az", "am", "cl" }, need.Families);
            Assert.AreEqual(0.5, need.Get("az"));
        }

        private static void AssertAmounts(JObject expected, GlassAmounts actual)
        {
            var families = new List<string>();
            foreach (var p in expected.Properties()) families.Add(p.Name);
            CollectionAssert.AreEqual(families, actual.Families, "ordem das famílias");
            foreach (var p in expected.Properties())
                Assert.AreEqual(p.Value.Value<double>(), actual.Get(p.Name), p.Name);
        }
    }
}
