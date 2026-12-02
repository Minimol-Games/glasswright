using Glasswright.Core.Bench.Cuts;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D12 · gerador pseudoaleatório dos cortes (HTML: bancada C2, mulberry32). Valores de referência tirados
    /// da própria função do HTML no Node.
    /// </summary>
    public sealed class CutRandomTests
    {
        [Test]
        public void Next_SeedFromV01Size48_MatchesHtmlSequence()
        {
            var r = new CutRandom(2961156302u);
            Assert.AreEqual(0.3422158423345536, r.Next(), 0);
            Assert.AreEqual(0.9253451228141785, r.Next(), 0);
            Assert.AreEqual(373737333, r.NextInt(1 << 30));
            Assert.AreEqual(0.007409656941890719, r.Between(-0.06, 0.06), 1e-18);
        }

        [Test]
        public void Next_SeedZero_UsesHtmlFallbackSeed()
        {
            var r = new CutRandom(0u);
            Assert.AreEqual(0.3588899802416563, r.Next(), 0);
            Assert.AreEqual(0.10590326134115458, r.Next(), 0);
        }
    }
}
