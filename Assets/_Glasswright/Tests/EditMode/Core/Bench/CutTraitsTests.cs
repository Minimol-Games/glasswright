using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D12 · dados de cada peça (família, borda, detalhe, regiões, centro, vizinhas, chumbo, área e forma) contra os
    /// dourados do HTML (bancada B6 → Ws/qa + _7). Chumbo e estrutura vêm da geometria e batem exatamente. Clássico
    /// e radial vêm da rasterização, que o porte refaz por conta própria; a comparação é por taxa de acerto em todos
    /// os dourados do corte, com tolerância em regs (±0,02) e viz (no máximo uma vizinha a mais ou a menos).
    /// </summary>
    public sealed class CutTraitsTests
    {
        private static IEnumerable<GoldenCutCase> LeadCases() => GoldenCuts.Cases("chumbo");
        private static IEnumerable<GoldenCutCase> StructureCases() => GoldenCuts.Cases("estrutura");

        [TestCaseSource(nameof(LeadCases))]
        public void FromRegions_LeadGoldenCase_MatchesHtml(GoldenCutCase c)
        {
            var glass = HtmlWindows.Get(c.Window);
            AssertExact(c, LeadCut.Generate(glass), glass);
        }

        [TestCaseSource(nameof(StructureCases))]
        public void FromRegions_StructureGoldenCase_MatchesHtml(GoldenCutCase c)
        {
            var glass = HtmlWindows.Get(c.Window);
            AssertExact(c, StructureCut.Generate(glass).Pieces, glass);
        }

        /// <summary>Taxa mínima de acerto por campo, em todos os dourados do clássico ou do radial.</summary>
        private static readonly Dictionary<string, double> MinAgreement = new Dictionary<string, double>
        {
            ["area"] = 1, ["forma"] = 1, ["cx"] = .999, ["cy"] = .999, ["borda"] = .995, ["fam"] = .99,
            ["detalhe"] = .995, ["regs"] = .95, ["viz"] = .99, ["chumbo"] = .93,
        };

        [TestCase("classico")]
        [TestCase("radial")]
        public void FromRaster_GoldenCut_AgreesWithHtml(string cut)
        {
            var ok = MinAgreement.Keys.ToDictionary(k => k, _ => 0);
            var total = 0;
            foreach (var c in GoldenCuts.Cases(cut))
            {
                var glass = HtmlWindows.Get(c.Window);
                var pieces = cut == "classico"
                    ? ClassicCut.Generate(glass, c.Size).Pieces
                    : RadialCut.Generate(glass, c.Size).Pieces;
                var traits = CutTraits.FromRaster(glass, pieces);
                var expected = (JArray)c.Data["pecas"]!;
                Assert.AreEqual(expected.Count, traits.Count, $"{c}: número de peças");
                for (var i = 0; i < expected.Count; i++)
                {
                    total++;
                    var e = (JObject)expected[i];
                    var t = traits[i];
                    Count(ok, "area", AreaClose((double)e["area"]!, t.Area));
                    Count(ok, "forma", (string)e["forma"] == ShapeId(t.Shape));
                    Count(ok, "cx", (double)e["cx"]! == t.Center.x);
                    Count(ok, "cy", (double)e["cy"]! == t.Center.y);
                    Count(ok, "borda", (bool)e["borda"]! == t.TouchesBorder);
                    Count(ok, "fam", (string)e["fam"] == t.Family.HtmlId());
                    Count(ok, "detalhe", (bool)e["detalhe"]! == t.HasDetail);
                    Count(ok, "regs", SharesClose((JArray)e["regs"]!, t.RegionShares, .02));
                    Count(ok, "viz", NeighborDiff((JArray)e["viz"]!, t.Neighbors) <= 1);
                    Count(ok, "chumbo", (bool)e["chumbo"]! == t.HeavyLead);
                }
            }
            Assert.Greater(total, 0);
            foreach (var kv in MinAgreement)
            {
                var rate = (double)ok[kv.Key] / total;
                Assert.GreaterOrEqual(rate, kv.Value, $"{cut} · {kv.Key}: {rate:P2} de acerto em {total} peças");
            }
        }

        [Test]
        public void FromRaster_SameInput_IsDeterministic()
        {
            var glass = HtmlWindows.Get("V04");
            var pieces = ClassicCut.Generate(glass, 36).Pieces;
            var a = CutTraits.FromRaster(glass, pieces);
            var b = CutTraits.FromRaster(glass, pieces);
            for (var i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Family, b[i].Family);
                CollectionAssert.AreEqual(a[i].Neighbors, b[i].Neighbors);
                CollectionAssert.AreEqual(a[i].RegionShares, b[i].RegionShares);
                Assert.AreEqual(a[i].HeavyLead, b[i].HeavyLead);
            }
        }

        [Test]
        public void FromRaster_Neighbors_AreSymmetric()
        {
            var glass = HtmlWindows.Get("V07");
            var traits = CutTraits.FromRaster(glass, RadialCut.Generate(glass, 60).Pieces);
            for (var i = 0; i < traits.Count; i++)
                foreach (var j in traits[i].Neighbors)
                    CollectionAssert.Contains(traits[j].Neighbors, i, $"{i} ↔ {j}");
        }

        private static void AssertExact(GoldenCutCase c, IReadOnlyList<CutPiece> pieces, StainedGlass glass)
        {
            var traits = CutTraits.FromRegions(glass, pieces);
            var expected = (JArray)c.Data["pecas"]!;
            Assert.AreEqual(expected.Count, traits.Count, "número de peças");
            for (var i = 0; i < expected.Count; i++)
            {
                var e = (JObject)expected[i];
                var t = traits[i];
                Assert.IsTrue(AreaClose((double)e["area"]!, t.Area), $"peça {i}: area {t.Area}");
                Assert.AreEqual((string)e["forma"], ShapeId(t.Shape), $"peça {i}: forma");
                Assert.AreEqual((string)e["fam"], t.Family.HtmlId(), $"peça {i}: fam");
                Assert.AreEqual((bool)e["borda"]!, t.TouchesBorder, $"peça {i}: borda");
                Assert.AreEqual((bool)e["detalhe"]!, t.HasDetail, $"peça {i}: detalhe");
                Assert.IsTrue(SharesClose((JArray)e["regs"]!, t.RegionShares, 0), $"peça {i}: regs");
                Assert.AreEqual((double)e["cx"]!, t.Center.x, $"peça {i}: cx");
                Assert.AreEqual((double)e["cy"]!, t.Center.y, $"peça {i}: cy");
                CollectionAssert.AreEqual(((JArray)e["viz"]!).Select(v => (int)v), t.Neighbors, $"peça {i}: viz");
                Assert.AreEqual((bool)e["chumbo"]!, t.HeavyLead, $"peça {i}: chumbo");
            }
        }

        private static void Count(Dictionary<string, int> ok, string field, bool match)
        {
            if (match) ok[field]++;
        }

        /// <summary>
        /// Área igual a menos de 1e-9 relativo: o double.Parse do Mono nem sempre arredonda o último dígito de números
        /// longos do JSON (1499.7200000000003) como o do .NET.
        /// </summary>
        private static bool AreaClose(double expected, double actual) =>
            Math.Abs(expected - actual) <= 1e-9 * Math.Max(1, Math.Abs(expected));

        private static string ShapeId(PieceShape shape) =>
            shape == PieceShape.Small ? "pequenas" : shape == PieceShape.Elongated ? "alongadas" : "largas";

        /// <summary>Mesmas regiões, na mesma ordem quando a tolerância é 0, e frações a até <paramref name="tol"/>.</summary>
        private static bool SharesClose(JArray expected, IReadOnlyList<(int Region, double Share)> actual, double tol)
        {
            var e = expected.Select(x => ((int)x[0]!, (double)x[1]!)).ToList();
            if (tol == 0) return e.SequenceEqual(actual.Select(a => (a.Region, a.Share)));
            var keys = e.Select(x => x.Item1).Union(actual.Select(a => a.Region));
            return keys.All(k =>
                Math.Abs(e.FirstOrDefault(x => x.Item1 == k).Item2 - actual.FirstOrDefault(a => a.Region == k).Share) <= tol);
        }

        /// <summary>Quantas vizinhas estão numa lista e não na outra.</summary>
        private static int NeighborDiff(JArray expected, IReadOnlyList<int> actual)
        {
            var e = new HashSet<int>(expected.Select(x => (int)x));
            var a = new HashSet<int>(actual);
            return e.Count + a.Count - 2 * e.Intersect(a).Count();
        }
    }
}
