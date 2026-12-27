using System.Linq;
using Glasswright.Core.Bench.Tools;
using Glasswright.Core.House;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench.Tools
{
    /// <summary>E05, E08 · as peças e as legendas das demonstrações contra o HTML (Golden/tool-demos.json).</summary>
    public sealed class ToolDemoTests
    {
        private static JObject GoldenFile => Golden.File("tool-demos");

        [Test]
        public void Pieces_MatchTheHtml()
        {
            var expected = (JArray)GoldenFile["pieces"]!;
            Assert.AreEqual(expected.Count, ToolDemo.Pieces.Count);
            for (var i = 0; i < expected.Count; i++)
            {
                var e = expected[i];
                var p = ToolDemo.Pieces[i];
                for (var k = 0; k < 4; k++)
                {
                    Assert.AreEqual((double)e["poly"]![k]![0]!, p.Polygon[k].x, 1e-9, $"peça {i}");
                    Assert.AreEqual((double)e["poly"]![k]![1]!, p.Polygon[k].y, 1e-9, $"peça {i}");
                }
                Assert.AreEqual((double)e["hx"]!, p.Home.x, 1e-9);
                Assert.AreEqual((double)e["hy"]!, p.Home.y, 1e-9);
                Assert.AreEqual((int)e["col"]!, p.Color);
                Assert.AreEqual((int)e["kind"]!, p.Kind);
                Assert.AreEqual((bool)e["lead"]!, p.Lead);
                Assert.AreEqual((double)e["sx"]!, p.Scatter.x, 1e-9);
                Assert.AreEqual((double)e["sy"]!, p.Scatter.y, 1e-9);
                Assert.AreEqual((double)e["rot"]!, p.Rotation, 1e-9);
            }
        }

        [TestCase("lupa")]
        [TestCase("pano")]
        [TestCase("cor")]
        [TestCase("forma")]
        [TestCase("local")]
        [TestCase("luz")]
        [TestCase("chumbo")]
        [TestCase("contra")]
        [TestCase("borda")]
        [TestCase("ref")]
        [TestCase("panoc")]
        [TestCase("espalhar")]
        [TestCase("montes")]
        [TestCase("ferro")]
        public void Caption_ThroughTheLoop_MatchesTheHtml(string demo)
        {
            var expected = GoldenFile["captions"]![demo]!.Select(v => (int)v).ToArray();
            CollectionAssert.AreEqual(expected, expected.Select((_, i) => ToolDemo.Caption(demo, i / (double)expected.Length)));
        }

        [Test]
        public void At_StartsOverEveryLoop()
        {
            Assert.AreEqual(0, ToolDemo.At(0));
            Assert.AreEqual(.5, ToolDemo.At(2.6), 1e-9);
            Assert.AreEqual(.25, ToolDemo.At(5.2 + 1.3), 1e-9);
        }

        [Test]
        public void EveryToolAndCard_HasADemo()
        {
            foreach (var tool in ToolShelf.All) Assert.IsNotNull(ToolDemo.OfTool(tool), tool);
            foreach (var card in ToolCards.Order) Assert.IsNotNull(GoldenFile["captions"]![ToolCards.Get(card).Demo], card);
        }
    }
}
