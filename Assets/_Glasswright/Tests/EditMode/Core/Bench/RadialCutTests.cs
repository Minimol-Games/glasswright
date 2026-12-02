using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D12 · corte radial (miolo e anéis de setores) contra os dourados do HTML (bancada B6 → Ha). Confere o info
    /// (centro, semieixos, raios, peças por anel, meia-lua) e a geometria de cada peça: polígonos e anel.
    /// </summary>
    public sealed class RadialCutTests
    {
        private static IEnumerable<GoldenCutCase> Cases() => GoldenCuts.Cases("radial");

        [TestCaseSource(nameof(Cases))]
        public void Generate_GoldenCase_MatchesHtmlGeometry(GoldenCutCase c)
        {
            var result = RadialCut.Generate(HtmlWindows.Get(c.Window), c.Size);

            var info = (JObject)c.Data["info"]!;
            Assert.AreEqual((double)info["centro"]![0]!, result.Center.x, "centro x");
            Assert.AreEqual((double)info["centro"]![1]!, result.Center.y, "centro y");
            Assert.AreEqual((double)info["semi_eixos"]![0]!, result.SemiAxes.x, "semieixo x");
            Assert.AreEqual((double)info["semi_eixos"]![1]!, result.SemiAxes.y, "semieixo y");
            CollectionAssert.AreEqual(info["raios_norm"]!.Select(v => (double)v).ToArray(), result.NormalizedRadii, "raios");
            CollectionAssert.AreEqual(info["aneis"]!.Select(v => (int)v).ToArray(), result.Rings, "peças por anel");
            Assert.AreEqual((bool)info["meio"]!, result.Half, "meia-lua");

            var expected = (JArray)c.Data["pecas"]!;
            Assert.AreEqual(expected.Count, result.Pieces.Count, "número de peças");
            for (var i = 0; i < expected.Count; i++)
                GoldenCuts.AssertPiece((JObject)expected[i], result.Pieces[i], i);
        }

        [TestCase(9, false, new[] { 1, 3, 5 })]
        [TestCase(31, false, new[] { 1, 5, 10, 15 })]
        public void RingCounts_Target_SplitsIntoRings(int target, bool half, int[] expected)
        {
            // HTML: Os(e, meio). O miolo é sempre 1; cada anel tem pelo menos 3 setores (2 na meia-lua).
            CollectionAssert.AreEqual(expected, RadialCut.RingCounts(target, half));
        }

        [Test]
        public void RingCounts_HalfMoon_KeepsAtLeastTwoSectors()
        {
            var counts = RadialCut.RingCounts(9, true);
            Assert.AreEqual(1, counts[0]);
            Assert.IsTrue(counts.Skip(1).All(n => n >= 2));
        }

        [Test]
        public void Generate_SameInput_IsDeterministic()
        {
            var glass = HtmlWindows.Get("V10");
            var a = RadialCut.Generate(glass, 60);
            var b = RadialCut.Generate(glass, 60);
            Assert.AreEqual(a.Pieces.Count, b.Pieces.Count);
            for (var i = 0; i < a.Pieces.Count; i++)
                CollectionAssert.AreEqual(a.Pieces[i].Polygons[0], b.Pieces[i].Polygons[0]);
        }
    }
}
