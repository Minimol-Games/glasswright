using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Glass;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Glass
{
    /// <summary>B09 · galeria de Bath. Compara GalleryRules com NV.gal* e f.galValor (Golden/gallery.json).</summary>
    public sealed class GalleryRulesTests
    {
        // Nomes PT dos tamanhos, na ordem das categorias (NV.galTamNome); a tradução fica com a localização.
        private static readonly string[] SizeNamesPt =
            { "Bandeira", "Meia janela", "Janela", "Janela larga", "Janela grande", "Vitral de igreja" };

        private static IEnumerable<GoldenCase> AreaCases() => Golden.Cases("gallery", "galArea");
        private static IEnumerable<GoldenCase> SizeCases() => Golden.Cases("gallery", "galTamNome");
        private static IEnumerable<GoldenCase> NeedCases() => Golden.Cases("gallery", "galNeed");
        private static IEnumerable<GoldenCase> ValueCases() => Golden.Cases("gallery", "galValor");

        [TestCaseSource(nameof(AreaCases))]
        public void Area_MatchesHtml(GoldenCase c)
        {
            Assert.AreEqual(c.Result.Value<double>(), GalleryRules.Area(c.Args[0].Value<int>()));
        }

        [TestCaseSource(nameof(SizeCases))]
        public void SizeCategory_MatchesHtmlName(GoldenCase c)
        {
            Assert.AreEqual(c.Result.Value<string>(), SizeNamesPt[GalleryRules.SizeCategory(c.Args[0].Value<int>())]);
        }

        [TestCaseSource(nameof(NeedCases))]
        public void Need_MatchesHtml(GoldenCase c)
        {
            var stainedGlass = c.Args[0].Value<string>();
            var need = GalleryRules.Need(c.Args[1].Value<int>(), SplitFor(stainedGlass));

            var expected = (JObject)c.Result;
            CollectionAssert.AreEqual(expected.Properties().Select(p => p.Name).ToList(), need.Families);
            foreach (var p in expected.Properties()) Assert.AreEqual(p.Value.Value<double>(), need.Get(p.Name), p.Name);
        }

        [TestCaseSource(nameof(ValueCases))]
        public void SaleValue_MatchesHtml(GoldenCase c)
        {
            var pieces = c.Args[2].Value<int>();
            var classic = c.Args[1].Value<string>() == "classico";
            var r = (JObject)c.Result;

            Assert.AreEqual(r["estreia"]!.Value<int>(), GalleryRules.SaleValue(pieces, classic, alreadySold: false, designShown: false), "estreia");
            Assert.AreEqual(r["exposto"]!.Value<int>(), GalleryRules.SaleValue(pieces, classic, alreadySold: false, designShown: true), "já exposto");
            Assert.AreEqual(r["copia"]!.Value<int>(), GalleryRules.SaleValue(pieces, classic, alreadySold: true, designShown: false), "cópia");
        }

        /// <summary>HTML: NV.galSplit — a repartição da primeira encomenda (na ordem do VIDSPLIT) com esse vitral.</summary>
        private static GlassAmounts SplitFor(string stainedGlass)
        {
            foreach (var p in ((JObject)HtmlData.House["VIDSPLIT"]!).Properties())
            {
                var order = HtmlData.Orders[p.Name];
                if (order != null && order["vitral"]!.Value<string>()!.ToUpperInvariant() == stainedGlass.ToUpperInvariant())
                    return HtmlData.Amounts(p.Value);
            }
            return null;
        }
    }
}
