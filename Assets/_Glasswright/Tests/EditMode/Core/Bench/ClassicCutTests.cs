using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D12 · corte clássico (grade com abas) contra os dourados do HTML (bancada B6 → qs), sem e com as peças
    /// figurativas (opção mesa.figuras, ftq_figurasAplicar). Confere a grade, o número de peças e a geometria de cada
    /// peça: polígonos, célula, abas, bordas retas e figura.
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

        private static IEnumerable<GoldenCutCase> FigureCases() =>
            GoldenCuts.Cases("classico").Where(c => c.Data["figuras"] != null);

        [TestCaseSource(nameof(FigureCases))]
        public void Generate_WithFigures_MatchesHtmlGeometry(GoldenCutCase c)
        {
            var result = ClassicCut.Generate(HtmlWindows.Get(c.Window), c.Size, HtmlFigures.Set);

            // O golden guarda só as peças que as figuras mudam ({ i, ...peça }); as outras são as do corte sem figuras.
            var expected = ((JArray)c.Data["pecas"]!).Cast<JObject>().ToList();
            foreach (var t in ((JArray)c.Data["figuras"]!["trocadas"]!).Cast<JObject>())
                expected[(int)t["i"]!] = t;
            Assert.AreEqual(expected.Count, result.Pieces.Count, "número de peças");
            for (var i = 0; i < expected.Count; i++)
                AssertPiece(expected[i], result.Pieces[i], i);
            Assert.IsTrue(result.Pieces.Any(p => p.Figure != null), "pelo menos uma figura");
        }

        [Test]
        public void Generate_FiguresOnSmallGrid_LeavesCutUnchanged()
        {
            // Grades com menos de 4 colunas ou linhas não têm bloco 2×2 com vizinhança inteira. HTML: ftq_figurasAplicar.
            var glass = HtmlWindows.Get("V01");
            var plain = ClassicCut.Generate(glass, 9);
            Assume.That(plain.Columns < 4 || plain.Rows < 4);
            var withFigures = ClassicCut.Generate(glass, 9, HtmlFigures.Set);
            Assert.AreEqual(plain.Pieces.Count, withFigures.Pieces.Count);
            Assert.IsTrue(withFigures.Pieces.All(p => p.Figure == null));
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
            Assert.AreEqual((int?)e["abas"], p.Tabs, $"peça {i}: abas");
            Assert.AreEqual((int)e["retos"]!, p.StraightEdges, $"peça {i}: bordas retas");
            Assert.AreEqual((string)e["figura"], p.Figure, $"peça {i}: figura");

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
