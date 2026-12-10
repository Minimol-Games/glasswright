using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cutting;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench.Cutting
{
    /// <summary>D02 · os moldes arrumados na folha da mesa de corte (HTML: gw10_mesaCorte, emp).</summary>
    public sealed class SheetLayoutTests
    {
        private static IEnumerable<TestCaseData> Layouts() =>
            ((JArray)Golden.File("cutting")["layouts"]!).Select((l, i) =>
                new TestCaseData((JObject)l).SetName($"Arrange_Golden_{i}_{((JArray)l["pieces"]!).Count}"));

        [TestCaseSource(nameof(Layouts))]
        public void Arrange_SyntheticPatterns_MatchTheHtml(JObject golden)
        {
            var patterns = ((JArray)golden["pieces"]!).Select((p, i) =>
            {
                var b = (JArray)p["bounds"]!;
                return new CutPattern(i, ColorFamily.Blues, (double)p["area"],
                    new double4((double)b[0], (double)b[1], (double)b[2], (double)b[3]));
            });
            var layout = SheetLayout.Arrange(patterns);
            Assert.AreEqual((double)golden["scale"], layout.Scale, 1e-12);
            Assert.AreEqual((double)golden["usage"], layout.Usage, 1e-12);
            Assert.AreEqual((double)golden["height"], layout.Height, 1e-9);
            Assert.AreEqual((int)golden["count"], layout.Count);
            Assert.AreEqual((int)golden["preCut"], layout.PreCut);
            Assert.AreEqual((int)golden["total"], layout.Total);
            var items = (JArray)golden["items"]!;
            for (var i = 0; i < items.Count; i++)
            {
                var spot = layout.Spots[i];
                Assert.AreEqual((int)items[i]["piece"], spot.Pattern.Piece, $"molde {i}");
                Assert.AreEqual((double)items[i]["x"], spot.X, 1e-9);
                Assert.AreEqual((double)items[i]["y"], spot.Y, 1e-9);
                Assert.AreEqual((double)items[i]["w"], spot.Width, 1e-9);
                Assert.AreEqual((double)items[i]["h"], spot.Height, 1e-9);
            }
        }

        [Test]
        public void Sheet_IsTheHtmlRect()
        {
            var golden = Golden.File("cutting")["sheet"]!;
            Assert.AreEqual(new double4((double)golden["x"], (double)golden["y"], (double)golden["w"], (double)golden["h"]),
                SheetLayout.Sheet);
        }
    }
}
