using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D12 · corte de chumbo (peças pelo chumbo do desenho) contra os dourados do HTML (bancada B6 → Ja): número de
    /// peças, ordem e polígonos de cada uma (as regiões do desenho que a formam).
    /// </summary>
    public sealed class LeadCutTests
    {
        private static IEnumerable<GoldenCutCase> Cases() => GoldenCuts.Cases("chumbo");

        [TestCaseSource(nameof(Cases))]
        public void Generate_GoldenCase_MatchesHtmlGeometry(GoldenCutCase c)
        {
            var pieces = LeadCut.Generate(HtmlWindows.Get(c.Window));

            var expected = (JArray)c.Data["pecas"]!;
            Assert.AreEqual(expected.Count, pieces.Count, "número de peças");
            for (var i = 0; i < expected.Count; i++)
                GoldenCuts.AssertPiece((JObject)expected[i], pieces[i], i);
        }

        [Test]
        public void Generate_FixedWindow_HasOnePiecePerRegion()
        {
            var glass = HtmlWindows.Get("V01");
            Assume.That(glass.OnePiecePerRegion);
            var pieces = LeadCut.Generate(glass);
            Assert.AreEqual(glass.Regions.Count, pieces.Count);
            CollectionAssert.AreEquivalent(Enumerable.Range(0, glass.Regions.Count), pieces.Select(p => p.Regions.Single()));
        }

        [Test]
        public void Generate_MergedWindow_UsesEveryRegionOnce()
        {
            var glass = HtmlWindows.Get("V04");
            Assume.That(!glass.OnePiecePerRegion);
            var pieces = LeadCut.Generate(glass);
            Assert.Less(pieces.Count, glass.Regions.Count, "regiões pequenas se juntam");
            CollectionAssert.AreEquivalent(Enumerable.Range(0, glass.Regions.Count), pieces.SelectMany(p => p.Regions));
        }

        [Test]
        public void Adjacency_PairsAreOrderedAndShareLead()
        {
            var pairs = LeadCut.Adjacency(HtmlWindows.Get("V04"));
            Assert.IsNotEmpty(pairs);
            Assert.IsTrue(pairs.All(p => p.I < p.J && p.Lead > 1.5));
        }
    }
}
