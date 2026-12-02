using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D12 · corte de estrutura (painéis de chumbo numa grade, depois as peças do corte de chumbo) contra os dourados
    /// do HTML (bancada B6 → Qs): grade, painéis com as polilinhas arredondadas a 0,1 px e peças.
    /// </summary>
    public sealed class StructureCutTests
    {
        private static IEnumerable<GoldenCutCase> Cases() => GoldenCuts.Cases("estrutura");

        [TestCaseSource(nameof(Cases))]
        public void Generate_GoldenCase_MatchesHtmlGeometry(GoldenCutCase c)
        {
            var result = StructureCut.Generate(HtmlWindows.Get(c.Window));

            var grid = (JArray)c.Data["info"]!["grade_chumbo"]!;
            Assert.AreEqual((int)grid[0], result.Columns, "colunas");
            Assert.AreEqual((int)grid[1], result.Rows, "linhas");

            var panels = (JArray)c.Data["chumbos"]!;
            Assert.AreEqual(panels.Count, result.Panels.Count, "número de painéis");
            for (var k = 0; k < panels.Count; k++)
            {
                var lines = (JArray)panels[k]["linhas"]!;
                var actual = result.Panels[k].Lines;
                Assert.AreEqual(lines.Count, actual.Count, $"painel {k}: linhas");
                for (var j = 0; j < lines.Count; j++)
                {
                    var pts = (JArray)lines[j];
                    Assert.AreEqual(pts.Count, actual[j].Length, $"painel {k}, linha {j}: pontos");
                    for (var q = 0; q < pts.Count; q++)
                    {
                        Assert.AreEqual((double)pts[q][0]!, actual[j][q].x, $"painel {k}, linha {j}, ponto {q}: x");
                        Assert.AreEqual((double)pts[q][1]!, actual[j][q].y, $"painel {k}, linha {j}, ponto {q}: y");
                    }
                }
            }

            var pieces = (JArray)c.Data["pecas"]!;
            Assert.AreEqual(pieces.Count, result.Pieces.Count, "número de peças");
            for (var i = 0; i < pieces.Count; i++)
                GoldenCuts.AssertPiece((JObject)pieces[i], result.Pieces[i], i);
        }

        [Test]
        public void Generate_AnyWindow_PiecesAreTheLeadCut()
        {
            var glass = HtmlWindows.Get("V04");
            var lead = LeadCut.Generate(glass);
            var pieces = StructureCut.Generate(glass).Pieces;
            Assert.AreEqual(lead.Count, pieces.Count);
            for (var i = 0; i < lead.Count; i++)
                CollectionAssert.AreEqual(lead[i].Regions, pieces[i].Regions);
        }

        [Test]
        public void Generate_AnyWindow_PanelsFitTheGridAndKeepLongLines()
        {
            var result = StructureCut.Generate(HtmlWindows.Get("V01"));
            Assert.LessOrEqual(result.Panels.Count, result.Columns * result.Rows);
            Assert.IsTrue(result.Panels.All(p => p.Lines.All(l => l.Length >= 2)));
        }

        [Test]
        public void Network_SharedBorders_AppearOnlyOnce()
        {
            var glass = HtmlWindows.Get("V01");
            var segments = StructureCut.Network(glass).SelectMany(c => c).ToList();
            var edges = glass.Regions.Sum(r => r.Points.Length) + glass.Silhouette.Length;
            Assert.Less(segments.Count, edges, "bordas entre regiões vizinhas não se repetem");
        }
    }
}
