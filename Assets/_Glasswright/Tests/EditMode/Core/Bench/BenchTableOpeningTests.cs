using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D01 · a abertura da mesa com restauro parcial e peças sujas (HTML: new C7, _inicial), contra o golden
    /// bench-opening.json: a região das peças que já vêm no lugar cresce pelas vizinhas a partir de uma peça sorteada,
    /// sem a do motivo escondido; as sujas são as primeiras das não fixas embaralhadas, as do meio antes das da borda;
    /// tudo com a semente da encomenda, e o espalhar com a sementeMesa.
    /// </summary>
    public sealed class BenchTableOpeningTests
    {
        private const double Tolerance = 1e-6;

        public static IEnumerable<TestCaseData> Cases() =>
            ((JArray)Golden.File("bench-opening")["cases"]!).Select(c => new TestCaseData((string)c["name"])
                .SetName("Open_" + (string)c["name"] + "_MatchesHtml"));

        private static JObject Case(string name) =>
            (JObject)((JArray)Golden.File("bench-opening")["cases"]!).First(c => (string)c["name"] == name);

        private static BenchTable Table(JObject c)
        {
            var glass = HtmlWindows.Get((string)c["window"]);
            var kind = (string)c["cut"];
            // HTML: it() corta no tamanho da mesa (a3), com as peças figurativas do padrão.
            var size = BenchSizeRules.TableSize(kind, (int)c["size"]!, false) ?? 0;
            var cut = CutGenerator.Generate(glass, CutKinds.FromHtmlId(kind), size, HtmlFigures.Set);
            return new BenchTable(glass, cut, new TableSetup
            {
                Seed = (uint)c["tableSeed"]!,
                PieceSeed = (uint)c["seed"]!,
                PartialPercent = (int)c["partial"]!,
                DirtyCount = (int)c["dirty"]!,
                ReducedMotion = true,
            });
        }

        [TestCaseSource(nameof(Cases))]
        public void Open(string name)
        {
            var c = Case(name);
            var table = Table(c);
            var expected = (JArray)c["pieces"]!;
            Assert.AreEqual(expected.Count, table.Pieces.Count, "peças");

            var fixedPieces = ((JArray)c["fixed"]!).Select(t => (int)t).ToList();
            CollectionAssert.AreEqual(fixedPieces, table.Pieces.Where(p => p.Fixed).Select(p => p.Shape.Index).ToList(),
                "no lugar");
            Assert.IsTrue(table.Pieces.Where(p => p.Fixed).All(p => p.Placed), "as que vêm no lugar estão encaixadas");
            var dirty = ((JArray)c["dirtyPieces"]!).Select(t => (int)t).ToList();
            CollectionAssert.AreEqual(dirty, table.Pieces.Where(p => p.Dirty).Select(p => p.Shape.Index).ToList(),
                "sujas");

            for (var i = 0; i < expected.Count; i++)
            {
                var row = (JArray)expected[i];
                var p = table.Pieces[i];
                var at = $"peça {i}";
                Assert.AreEqual((double)row[0]!, p.Position.x, Tolerance, at + " x");
                Assert.AreEqual((double)row[1]!, p.Position.y, Tolerance, at + " y");
                Assert.AreEqual((int)row[2]!, p.Rotation, at + " giro");
                Assert.AreEqual((int)row[3]! == 1, p.Back, at + " verso");
                Assert.AreEqual((int)row[4]!, p.Z, at + " z");
            }
        }

        [Test]
        public void Open_NoPartialNoDirt_NothingFixedNorDirty()
        {
            var glass = HtmlWindows.Get("V04");
            var table = new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, PieceSeed = 7, ReducedMotion = true });
            Assert.IsFalse(table.Pieces.Any(p => p.Fixed || p.Dirty));
        }

        [Test]
        public void TableSeedFor_SeedXorTheHtmlConstant()
        {
            // HTML: aceitar, sementeMesa = (semente ^ 1540483477) >>> 0.
            Assert.AreEqual(1540483477u ^ 7u, TableSetup.TableSeedFor(7));
            Assert.AreEqual(4000000000u ^ 1540483477u, TableSetup.TableSeedFor(4000000000));
        }
    }
}
