using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Economy;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Economy
{
    /// <summary>B14 · títulos. Compara TitleRules com f.titulo (Golden/titles.json). Nomes ficam com a localização.</summary>
    public sealed class TitleRulesTests
    {
        private static IEnumerable<GoldenCase> Cases() => Golden.Cases("titles", "titulo");

        private static int[] Thresholds() =>
            HtmlData.Load("pt-BR/catalog.json")["titulos"]!.Select(t => t["pontos"]!.Value<int>()).ToArray();

        [TestCaseSource(nameof(Cases))]
        public void TitleFor_MatchesHtml(GoldenCase c)
        {
            var thresholds = Thresholds();
            var prestige = c.Args[0].Value<int>();
            var r = (JObject)c.Result;

            var current = TitleRules.CurrentTitleIndex(prestige, thresholds);
            var next = TitleRules.NextTitleIndex(prestige, thresholds);

            Assert.AreEqual(r["pontos"]!.Value<int>(), thresholds[current], "título atual");
            if (r["prox"]!.Type == JTokenType.Null) Assert.AreEqual(-1, next, "sem próximo");
            else Assert.AreEqual(r["prox"]!["pontos"]!.Value<int>(), thresholds[next], "próximo título");
        }
    }
}
