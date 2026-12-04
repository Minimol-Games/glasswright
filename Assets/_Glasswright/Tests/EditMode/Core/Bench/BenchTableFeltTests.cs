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
    /// D13 · os feltros sob as colunas das tiras de chumbo do corte de estrutura (HTML: _feltroSob), contra os do
    /// golden bench-lead.json, tirados da mesa do HTML com a mesma semente.
    /// </summary>
    public sealed class BenchTableFeltTests
    {
        [Test]
        public void Felts_StructureCut_MatchTheHtml()
        {
            var c = (JObject)((JArray)Golden.File("bench-lead")["cases"]!).First();
            var glass = HtmlWindows.Get((string)c["window"]);
            var cut = CutGenerator.Generate(glass, CutKind.Structure, (int)c["size"]!);
            var table = new BenchTable(glass, cut, new TableSetup { Seed = 11, Rotation = true, Flips = true });
            var expected = (JArray)c["felts"]!;
            Assert.AreEqual(expected.Count, table.Felts.Count);
            for (var k = 0; k < expected.Count; k++)
            {
                var e = (JArray)expected[k];
                var f = table.Felts[k];
                Assert.AreEqual((double)e[0]!, f.x, 1e-6, $"feltro {k}: x");
                Assert.AreEqual((double)e[1]!, f.y, 1e-6, $"feltro {k}: y");
                Assert.AreEqual((double)e[2]!, f.z, 1e-6, $"feltro {k}: largura");
                Assert.AreEqual((double)e[3]!, f.w, 1e-6, $"feltro {k}: altura");
            }
        }
    }
}
