using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D12 · corte clássico (grade com abas), sem figuras, contra os dourados do HTML (bancada B6 → qs).
    /// Confere a grade, o número de peças e a geometria de cada peça: polígonos, célula, abas e bordas retas.
    /// </summary>
    public sealed class ClassicCutTests
    {
        /// <summary>Os polígonos saem arredondados a 0,1 (Ra/Y1); a tolerância só absorve a leitura do JSON.</summary>
        private const double Tolerance = 1e-6;

        private static IEnumerable<GoldenCutCase> Cases() => GoldenCuts.Cases("classico");

        [TestCaseSource(nameof(Cases))]
        public void Generate_GoldenCase_MatchesHtmlGeometry(GoldenCutCase c)
        {
            var result = ClassicCut.Generate(HtmlWindows.Get(c.Window), c.Size);

            var grid = (JArray)c.Data["info"]!["grade"]!;
            Assert.AreEqual((int)grid[0]!, result.Columns, "colunas");
            Assert.AreEqual((int)grid[1]!, result.Rows, "linhas");

            var expected = (JArray)c.Data["pecas"]!;
            Assert.AreEqual(expected.Count, result.Pieces.Count, "número de peças");
            for (var i = 0; i < expected.Count; i++)
                AssertPiece((JObject)expected[i], result.Pieces[i], i);
        }

        [Test]
        public void Generate_SameInput_IsDeterministic()
        {
            var glass = HtmlWindows.Get("V01");
            var a = ClassicCut.Generate(glass, 48);
            var b = ClassicCut.Generate(glass, 48);
            Assert.AreEqual(a.Pieces.Count, b.Pieces.Count);
            for (var i = 0; i < a.Pieces.Count; i++)
                CollectionAssert.AreEqual(a.Pieces[i].Polygons[0], b.Pieces[i].Polygons[0]);
        }

        private static void AssertPiece(JObject e, CutPiece p, int i)
        {
            Assert.AreEqual((int)e["celula"]!, p.Cell, $"peça {i}: célula");
            Assert.AreEqual((int)e["abas"]!, p.Tabs, $"peça {i}: abas");
            Assert.AreEqual((int)e["retos"]!, p.StraightEdges, $"peça {i}: bordas retas");

            var polys = (JArray)e["polys"]!;
            Assert.AreEqual(polys.Count, p.Polygons.Count, $"peça {i}: polígonos");
            for (var k = 0; k < polys.Count; k++)
            {
                var flat = polys[k].Select(v => (double)v).ToArray();
                var pts = p.Polygons[k];
                Assert.AreEqual(flat.Length / 2, pts.Length, $"peça {i}: pontos do polígono {k}");
                for (var j = 0; j < pts.Length; j++)
                {
                    Assert.AreEqual(flat[2 * j], pts[j].x, Tolerance, $"peça {i}: x do ponto {j}");
                    Assert.AreEqual(flat[2 * j + 1], pts[j].y, Tolerance, $"peça {i}: y do ponto {j}");
                }
            }
        }
    }
}
