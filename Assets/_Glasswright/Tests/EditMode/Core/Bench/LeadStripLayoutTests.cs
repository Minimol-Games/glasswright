using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · caixa, escala e tamanho do sprite de cada tira de chumbo do corte de estrutura (HTML: a6 com tipo
    /// "chumbo") e o lugar dela na folha, contra Tests/Golden/lead-strips.json.
    /// </summary>
    public sealed class LeadStripLayoutTests
    {
        private static JObject GoldenFile => Golden.File("lead-strips");

        private static IEnumerable<string> Cases() => ((JObject)GoldenFile["cases"]!).Properties().Select(p => p.Name);

        public static LeadPanel PanelFrom(JToken strip) => new LeadPanel(((JArray)strip["lines"]!).Select(line =>
        {
            var f = line.Select(t => (double)t).ToArray();
            return Enumerable.Range(0, f.Length / 2).Select(i => new double2(f[2 * i], f[2 * i + 1])).ToArray();
        }).ToArray());

        [TestCaseSource(nameof(Cases))]
        public void ForLines_EveryStrip_MatchesA6(string name)
        {
            var c = (JObject)GoldenFile["cases"]![name]!;
            var glass = HtmlWindows.Get(name.Split('-')[0]);
            var q = (double)GoldenFile["quality"]!;
            var i = 0;
            foreach (var s in (JArray)c["strips"]!)
            {
                var l = PieceSpriteLayout.ForLines(glass, PanelFrom(s).Lines, q);
                var bb = ((JArray)s["bb"]!).Select(t => (double)t).ToArray();
                var where = $"{name} tira {i++}";
                Assert.AreEqual((double)c["k"]!, l.K, 1e-12, where);
                Assert.AreEqual(bb[0], l.X, 1e-9, where);
                Assert.AreEqual(bb[1], l.Y, 1e-9, where);
                Assert.AreEqual(bb[2], l.Width, 1e-9, where);
                Assert.AreEqual(bb[3], l.Height, 1e-9, where);
                Assert.AreEqual((int)s["W"]!, l.PixelWidth, where);
                Assert.AreEqual((int)s["H"]!, l.PixelHeight, where);
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void StructureCut_Panels_AreTheBenchStrips(string name)
        {
            // As linhas das tiras da mesa são as dos painéis do corte de estrutura do Core, na mesma ordem.
            var parts = name.Split('-');
            var cut = CutGenerator.Generate(HtmlWindows.Get(parts[0]), CutKind.Structure, int.Parse(parts[2]));
            var strips = (JArray)GoldenFile["cases"]![name]!["strips"]!;
            Assert.AreEqual(strips.Count, cut.Panels.Count);
            for (var i = 0; i < strips.Count; i++)
            {
                var expected = PanelFrom(strips[i]).Lines;
                Assert.AreEqual(expected.Count, cut.Panels[i].Lines.Count, $"tira {i}");
                for (var j = 0; j < expected.Count; j++)
                    CollectionAssert.AreEqual(expected[j], cut.Panels[i].Lines[j], $"tira {i} linha {j}");
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void Pack_GoldenStrips_MatchesTheSheetSlots(string name)
        {
            var c = (JObject)GoldenFile["cases"]![name]!;
            var sheet = (JObject)GoldenFile["sheet"]!;
            var strips = (JArray)c["strips"]!;
            var packed = PieceSpriteSheet.Pack(strips.Select(s => new int2((int)s["W"]!, (int)s["H"]!)).ToList(),
                (int)sheet["width"]!, (int)sheet["gap"]!);
            Assert.AreEqual((int)c["width"]!, packed.Size.x, "largura da folha");
            Assert.AreEqual((int)c["height"]!, packed.Size.y, "altura da folha");
            for (var i = 0; i < strips.Count; i++)
                Assert.AreEqual(new int2((int)strips[i]["slot"]![0]!, (int)strips[i]["slot"]![1]!), packed.Slots[i], $"tira {i}");
        }

        [Test]
        public void Pack_WiderThanTheSheet_StillGetsItsOwnRow()
        {
            var packed = PieceSpriteSheet.Pack(new[] { new int2(10, 5), new int2(50, 7), new int2(4, 4) }, 30, 2);
            CollectionAssert.AreEqual(new[] { new int2(0, 0), new int2(0, 7), new int2(0, 16) }, packed.Slots);
            Assert.AreEqual(new int2(50, 20), packed.Size);
        }
    }
}
