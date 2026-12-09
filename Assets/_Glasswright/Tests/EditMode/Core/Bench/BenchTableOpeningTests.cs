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

        // D03 · recomeçar o vitral mantém a sujeira (HTML: sujeiraAtual no za, sujeiraMantida no gr).
        private static BenchTable DirtyTable(uint tableSeed, IReadOnlyDictionary<int, string> kept = null)
        {
            var c = Case("v02-chumbo-sujas-10");
            var glass = HtmlWindows.Get((string)c["window"]);
            var size = BenchSizeRules.TableSize((string)c["cut"], (int)c["size"]!, false) ?? 0;
            var cut = CutGenerator.Generate(glass, CutKinds.FromHtmlId((string)c["cut"]), size, HtmlFigures.Set);
            return new BenchTable(glass, cut, new TableSetup
            {
                Seed = tableSeed,
                PieceSeed = (uint)c["seed"]!,
                DirtyCount = (int)c["dirty"]!,
                ReducedMotion = true,
                KeptDirt = kept,
            });
        }

        // Uma limpa de vez, uma esfregada pela metade e o resto como chegou.
        private static BenchTable WorkedTable(out TablePiece cleaned, out TablePiece rubbed)
        {
            var table = DirtyTable((uint)Case("v02-chumbo-sujas-10")["tableSeed"]!);
            var dirty = table.Pieces.Where(p => p.Dirty).ToList();
            cleaned = dirty[0];
            cleaned.Dirt.CleanAll();
            rubbed = dirty[1];
            for (var u = .05; u < .5; u += .03)
                rubbed.Dirt.Rub(u, .5, .2, .2, .03, 0, 1);
            return table;
        }

        [Test]
        public void CurrentDirt_WorkedTable_TextPerDirtyPieceAndNullWhenClean()
        {
            var table = WorkedTable(out var cleaned, out var rubbed);
            var current = table.CurrentDirt();

            CollectionAssert.AreEquivalent(table.Pieces.Where(p => p.Dirty).Select(p => p.Shape.Index), current.Keys,
                "só as peças que chegaram sujas");
            Assert.IsNull(current[cleaned.Shape.Index], "a limpa vai como 0 (null)");
            Assert.AreEqual(rubbed.Dirt.ToText(), current[rubbed.Shape.Index], "a esfregada vai em texto");
            Assert.Less(rubbed.Dirt.CleanFraction(), .999, "a esfregada ainda está suja");
        }

        [Test]
        public void Open_KeptDirt_SameDirtyPiecesKeepTheirMask()
        {
            var before = WorkedTable(out var cleaned, out var rubbed);
            var kept = before.CurrentDirt();

            var after = DirtyTable(12345, kept);

            CollectionAssert.AreEqual(before.Pieces.Where(p => p.Dirty).Select(p => p.Shape.Index),
                after.Pieces.Where(p => p.Dirty).Select(p => p.Shape.Index), "a semente da encomenda escolhe as mesmas");
            Assert.IsTrue(after.Pieces[cleaned.Shape.Index].Dirt.Clean, "a limpa continua limpa");
            Assert.AreEqual(rubbed.Dirt.ToText(), after.Pieces[rubbed.Shape.Index].Dirt.ToText(), "a esfregada");
            Assert.IsFalse(after.Pieces[rubbed.Shape.Index].Dirt.Clean);
            foreach (var p in before.Pieces.Where(p => p.Dirty && p != cleaned && p != rubbed))
                Assert.AreEqual(p.Dirt.ToText(), after.Pieces[p.Shape.Index].Dirt.ToText(), "intocada " + p.Shape.Index);
        }

        [Test]
        public void Open_KeptDirtAllClean_NoDirtyPieceLeft()
        {
            var before = DirtyTable(1);
            foreach (var p in before.Pieces.Where(p => p.Dirty)) p.Dirt.CleanAll();

            var after = DirtyTable(2, before.CurrentDirt());

            Assert.IsTrue(after.Pieces.Where(p => p.Dirty).All(p => p.Dirt.Clean));
            var cleaning = new TableCleaning(after, new TableCloth(after));
            cleaning.Open(null);
            Assert.AreEqual(BenchStage.Assemble, cleaning.Stage, "sem sujas, a mesa recomeça no montar");
        }

        [Test]
        public void Open_KeptDirtForAPieceThatIsNotDirty_Ignored()
        {
            var clean = DirtyTable(1).Pieces.First(p => !p.Dirty && !p.IsLead).Shape.Index;
            var after = DirtyTable(2, new Dictionary<int, string> { [clean] = null, [9999] = null });
            Assert.IsFalse(after.Pieces[clean].Dirty, "HTML: só A.suja recebe a sujeira mantida");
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
