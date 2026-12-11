using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cutting;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench.Cutting
{
    /// <summary>D02 · as folhas da mesa de corte (HTML: GW10_OPC, gw10_cor, gw10_aplicarFolhas).</summary>
    public sealed class SheetOptionsTests
    {
        private static IEnumerable<TestCaseData> Colors() =>
            ((JArray)Golden.File("cutting")["colors"]!).Select((c, i) => new TestCaseData(
                (string)c["hex"], (int)c["option"], (string)c["family"], (string)c["color"]).SetName($"Color_Golden_{i}"));

        [TestCaseSource(nameof(Colors))]
        public void Color_RegionColorsOfTheV10_MatchGw10Cor(string hex, int option, string family, string expected)
        {
            Assert.AreEqual(expected, SheetOptions.Color(hex, option, ColorFamilies.FromHtmlId(family)));
        }

        [Test]
        public void All_MatchGw10Opc()
        {
            var golden = (JArray)Golden.File("cutting")["options"]!;
            Assert.AreEqual(golden.Count, SheetOptions.All.Count);
            for (var i = 0; i < golden.Count; i++)
            {
                var o = SheetOptions.All[i];
                Assert.AreEqual((string)golden[i]["id"], o.Id);
                Assert.AreEqual((string)golden[i]["glass"], o.Glass);
                Assert.AreEqual((double)golden[i]["dh"], o.HueShift);
                Assert.AreEqual((double)golden[i]["ds"], o.SaturationScale);
                Assert.AreEqual((double)golden[i]["dl"], o.LightnessShift);
            }
        }

        [TestCase("catedral", 0, "catedral")]
        [TestCase("catedral", 1, "opalescente")]
        [TestCase("martelado", 1, "opalescente")]
        [TestCase("catedral", 2, "martelado")]
        [TestCase("pintado", 1, "pintado")]
        [TestCase("joia", 2, "joia")]
        [TestCase("joia", 0, "joia")]
        public void Glass_FollowsTheSheetButKeepsPaintedAndJewel(string glass, int option, string expected)
        {
            // HTML: r.vidro = o.vidro && !["pintado","joia"].includes(r._vid0) ? o.vidro : r._vid0.
            Assert.AreEqual(expected, SheetOptions.Glass(glass, option));
        }

        [Test]
        public void FamilyOrder_IsTheTableOrder()
        {
            // HTML: ordem = amarelos, vermelhos, roxos, azuis, verdes, neutros.
            CollectionAssert.AreEqual(new[] { "amarelos", "vermelhos", "roxos", "azuis", "verdes", "neutros" },
                SheetOptions.FamilyOrder.Select(f => f.HtmlId()));
        }
    }
}
