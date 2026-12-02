using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D12 · o corte pronto para a bancada (HTML: B6): gerador + dados + ids + contorno, contra os dourados.</summary>
    public sealed class CutGeneratorTests
    {
        private static IEnumerable<GoldenCutCase> RegionCases() =>
            GoldenCuts.Cases("chumbo").Concat(GoldenCuts.Cases("estrutura"));

        [TestCaseSource(nameof(RegionCases))]
        public void Generate_LeadAndStructureGolden_MatchesHtml(GoldenCutCase c)
        {
            var cut = CutGenerator.Generate(HtmlWindows.Get(c.Window), CutKinds.FromHtmlId(c.Cut), c.Size);
            AssertMatches(c, cut);
            var panels = (JArray)c.Data["chumbos"];
            Assert.AreEqual(panels?.Count ?? 0, cut.Panels.Count, "painéis");
        }

        [TestCase("V01", 48)]
        [TestCase("B02", 108)]
        public void Generate_ClassicGolden_MatchesHtmlGeometry(string window, int size)
        {
            var c = GoldenCuts.Cases("classico").Single(x => x.Window == window && x.Size == size);
            var cut = CutGenerator.Generate(HtmlWindows.Get(window), CutKind.Classic, size);
            var expected = (JArray)c.Data["pecas"]!;
            Assert.AreEqual(expected.Count, cut.Pieces.Count);
            for (var i = 0; i < expected.Count; i++)
            {
                GoldenCuts.AssertPiece((JObject)expected[i], cut.Pieces[i].Piece, i);
                Assert.AreEqual((string)expected[i]["forma"], cut.Pieces[i].Traits.Shape switch
                {
                    PieceShape.Small => "pequenas", PieceShape.Elongated => "alongadas", _ => "largas",
                }, $"peça {i}: forma");
            }
            Assert.AreEqual((int)c.Data["info"]!["grade"]![0], cut.Classic.Columns);
        }

        [Test]
        public void Generate_PieceIds_FollowHtmlPattern()
        {
            var glass = HtmlWindows.Get("V01");
            Assert.AreEqual("V01-c48-0", CutGenerator.Generate(glass, CutKind.Classic, 48).Pieces[0].Id);
            Assert.AreEqual("V01-r31-5", CutGenerator.Generate(glass, CutKind.Radial, 31).Pieces[5].Id);
            Assert.AreEqual("V01-c-2", CutGenerator.Generate(glass, CutKind.Lead, 0).Pieces[2].Id, "chumbo também é c");
            var structure = CutGenerator.Generate(glass, CutKind.Structure, 0);
            Assert.AreEqual("V01-e-0", structure.Pieces[0].Id);
            Assert.AreEqual("V01-e-c3", structure.PanelIds[3]);
        }

        [Test]
        public void Generate_Outline_IsTheLargestPolygon()
        {
            var cut = CutGenerator.Generate(HtmlWindows.Get("V04"), CutKind.Radial, 60);
            foreach (var p in cut.Pieces)
            {
                var max = p.Piece.Polygons.Max(Polygons.Area);
                Assert.AreEqual(max, Polygons.Area(p.Outline), p.Id);
            }
        }

        [Test]
        public void Generate_Figures_OnlyMarksTheClassicCut()
        {
            var glass = HtmlWindows.Get("V01");
            Assert.IsTrue(CutGenerator.Generate(glass, CutKind.Classic, 48, HtmlFigures.Set).Figures);
            Assert.IsFalse(CutGenerator.Generate(glass, CutKind.Classic, 48).Figures);
            Assert.IsFalse(CutGenerator.Generate(glass, CutKind.Lead, 0, HtmlFigures.Set).Figures);
        }

        private static void AssertMatches(GoldenCutCase c, BenchCut cut)
        {
            var expected = (JArray)c.Data["pecas"]!;
            Assert.AreEqual(expected.Count, cut.Pieces.Count, "número de peças");
            for (var i = 0; i < expected.Count; i++)
            {
                var e = (JObject)expected[i];
                var p = cut.Pieces[i];
                GoldenCuts.AssertPiece(e, p.Piece, i);
                Assert.AreEqual((string)e["fam"], p.Traits.Family.HtmlId(), $"peça {i}: fam");
                Assert.AreEqual((double)e["cx"]!, p.Traits.Center.x, $"peça {i}: cx");
                Assert.AreEqual((double)e["cy"]!, p.Traits.Center.y, $"peça {i}: cy");
                CollectionAssert.AreEqual(((JArray)e["viz"]!).Select(v => (int)v), p.Traits.Neighbors, $"peça {i}: viz");
            }
        }
    }
}
