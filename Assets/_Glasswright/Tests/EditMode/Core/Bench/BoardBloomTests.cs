using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D13 · o bloom do vidro da mesa (HTML: ftq_bloom), contra Tests/Golden/piece-effects.json (bloom).</summary>
    public sealed class BoardBloomTests
    {
        private static JObject Bloom => (JObject)Golden.File("piece-effects")["bloom"]!;

        private static IEnumerable<TestCaseData> Alphas() =>
            ((JArray)Bloom["alphas"]!).Select((a, i) => new TestCaseData(i));

        [TestCaseSource(nameof(Alphas))]
        public void Alpha_GoldenInput_MatchesFtqBloom(int index)
        {
            var a = Bloom["alphas"]![index]!;
            double? pulse = a["pulse"]!.Type == JTokenType.Null ? null : (double)a["pulse"]!;
            Assert.AreEqual((double)a["alpha"]!, BoardBloom.Alpha((double)a["luz"]!, (string)a["glass"]!, pulse), 1e-9);
        }

        [Test]
        public void Size_GoldenCase_IsAThirdOfTheGlassLayer()
        {
            // A camada do vidro é a arte das peças no lugar: ceil(W · k) × ceil(H · k).
            var name = (string)Bloom["case"]!;
            var k = (double)Golden.File("piece-effects")["cases"]![name]!["k"]!;
            var glass = HtmlWindows.Get(name.Split('-')[0]);
            var layer = new int2((int)math.ceil(glass.Width * k), (int)math.ceil(glass.Height * k));
            Assert.AreEqual(new int2((int)Bloom["size"]![0]!, (int)Bloom["size"]![1]!), BoardBloom.Size(layer));
        }

        [Test]
        public void Size_TinyLayer_KeepsEightPixels()
        {
            Assert.AreEqual(new int2(8, 8), BoardBloom.Size(new int2(10, 20)));
        }

        [Test]
        public void Alpha_UnknownGlass_UsesFactorOne()
        {
            Assert.AreEqual(BoardBloom.Alpha(.5, "catedral", null), BoardBloom.Alpha(.5, "vitral-novo", null), 1e-12);
            Assert.AreEqual(.6, BoardBloom.Alpha(2, "joia", 0), 1e-12, "teto de 0,6");
        }
    }
}
