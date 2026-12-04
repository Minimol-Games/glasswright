using System.Linq;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D13 · o grão do verso da peça (HTML: qn) contra Tests/Golden/piece-sprites.json, com a mesma semente.</summary>
    public sealed class PieceBackNoiseTests
    {
        private static JObject Noise => (JObject)Golden.File("piece-sprites")["noise"]!;

        [Test]
        public void Generate_GoldenSeed_MatchesQn()
        {
            Assert.AreEqual((int)Golden.File("piece-sprites")["noiseSeed"]!, (int)PieceBackNoise.Seed);
            var n = PieceBackNoise.Generate(PieceBackNoise.Seed);
            Assert.AreEqual((int)Noise["size"]!, PieceBackNoise.Size);
            Assert.AreEqual(PieceBackNoise.Size * PieceBackNoise.Size, n.Length);

            Assert.AreEqual((int)Noise["opaque"]!, n.Count(t => t.Alpha > 0), "pixels com grão");
            Assert.AreEqual((long)Noise["graySum"]!, n.Sum(t => (long)t.Gray), "soma do cinza");
            var first = (JArray)Noise["first"]!;
            for (var i = 0; i < first.Count; i++)
            {
                Assert.AreEqual((int)first[i][0]!, n[i].Gray, $"cinza {i}");
                Assert.AreEqual((int)first[i][1]!, n[i].Alpha, $"alfa {i}");
            }
        }

        [Test]
        public void Generate_AnySeed_StaysInTheQnRanges()
        {
            var n = PieceBackNoise.Generate(42);
            Assert.IsTrue(n.All(t => t.Gray >= 200 && t.Gray <= 254), "cinza entre 200 e 254");
            Assert.IsTrue(n.All(t => t.Alpha == 0 || t.Alpha == 60), "alfa 0 ou 60");
        }
    }
}
