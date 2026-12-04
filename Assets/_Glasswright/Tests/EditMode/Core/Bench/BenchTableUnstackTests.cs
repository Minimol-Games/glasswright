using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D04 · desempilhar a peça solta em cima de outra (HTML: C7.desempilhar, _mascara(peça, 6)), contra o golden
    /// bench-unstack.json.
    /// </summary>
    public sealed class BenchTableUnstackTests
    {
        public static IEnumerable<TestCaseData> Cases(string prefix) =>
            ((JArray)Golden.File("bench-unstack")["cases"]!).Select(c => new TestCaseData((string)c["name"])
                .SetName(prefix + "_" + (string)c["name"] + "_MatchesHtml"));

        public static IEnumerable<TestCaseData> UnstackCases() => Cases("Unstack");
        public static IEnumerable<TestCaseData> MaskCases() => Cases("Mask");

        private static JObject Case(string name) =>
            (JObject)((JArray)Golden.File("bench-unstack")["cases"]!).First(c => (string)c["name"] == name);

        /// <summary>A mesa do caso, com a peça de cima sobre a de baixo como no extrator.</summary>
        private static (BenchTable table, TablePiece top) Setup(JObject c)
        {
            var glass = HtmlWindows.Get((string)c["window"]);
            var kind = (string)c["cut"];
            var size = BenchSizeRules.TableSize(kind, (int)c["size"]!, false) ?? 0;
            var cut = CutGenerator.Generate(glass, CutKinds.FromHtmlId(kind), size, HtmlFigures.Set);
            var table = new BenchTable(glass, cut, new TableSetup
            {
                Seed = (uint)c["seed"]!, Rotation = true, Flips = true, ReducedMotion = true,
            });
            table.FinishMotion();
            var under = table.Pieces[(int)c["under"]!];
            foreach (var p in (JArray)c["pile"]!)
            {
                var k = table.Pieces[(int)p[0]!];
                table.MoveTo(k, under.Position + new double2((double)p[1]!, (double)p[2]!));
                table.BringToFront(k);
            }

            var top = table.Pieces[(int)c["top"]!];
            var off = (JArray)c["offset"]!;
            table.MoveTo(top, under.Position + new double2((double)off[0]!, (double)off[1]!));
            table.BringToFront(top);
            return (table, top);
        }

        [TestCaseSource(nameof(UnstackCases))]
        public void Unstack(string name)
        {
            var c = Case(name);
            var (table, top) = Setup(c);
            var moved = table.Unstack(top);
            Assert.AreEqual((bool)c["moved"]!, moved, "moveu");
            if (!moved) return;
            var to = (JArray)c["to"]!;
            Assert.AreEqual((double)to[0]!, top.Position.x, 1e-6, "x");
            Assert.AreEqual((double)to[1]!, top.Position.y, 1e-6, "y");
            Assert.AreEqual((double)c["dur"]!, top.Move!.Value.Duration, 1e-9, "duração");
        }

        [Test]
        public void Drop_OnTopOfAnotherWithoutSnapping_Unstacks()
        {
            // HTML: A6 chama desempilhar na peça solta que não encaixou.
            var c = Case("v04-em-cima");
            var (table, top) = Setup(c);
            table.Grab(top, top.Position);
            Assert.IsFalse(table.Drop(), "encaixou");
            var to = (JArray)c["to"]!;
            Assert.AreEqual((double)to[0]!, top.Position.x, 1e-6, "x");
            Assert.AreEqual((double)to[1]!, top.Position.y, 1e-6, "y");
        }

        [TestCaseSource(nameof(MaskCases))]
        public void Mask(string name)
        {
            var c = Case(name);
            var (table, _) = Setup(c);
            var errors = new List<string>();
            foreach (var kv in (JObject)c["masks"]!)
            {
                var piece = table.Pieces[int.Parse(kv.Key)];
                var flat = ((JArray)kv.Value!).Select(v => (int)v).ToArray();
                var expected = new HashSet<int2>();
                for (var k = 0; k < flat.Length; k += 2) expected.Add(new int2(flat[k], flat[k + 1]));
                var actual = new HashSet<int2>(TablePieceMask.Cells(piece, table.BoardScale, 6));
                var diff = new HashSet<int2>(expected);
                diff.SymmetricExceptWith(actual);
                // O canvas cobre a borda com o antisserrilhado do navegador: só células da borda divergem, até 4% no vidro
                // e 10% no traço fino do chumbo (Docs/desvios.md, D04).
                var limit = math.max(2, expected.Count / (piece.IsLead ? 10 : 25));
                if (diff.Count > limit)
                    errors.Add($"peça {kv.Key}: {diff.Count} de {expected.Count} células diferentes (limite {limit}): " +
                        string.Join(" ", diff.Take(8).Select(d => $"({d.x},{d.y}){(expected.Contains(d) ? "-" : "+")}")));
            }

            Assert.IsEmpty(errors, string.Join("\n", errors));
        }
    }
}
