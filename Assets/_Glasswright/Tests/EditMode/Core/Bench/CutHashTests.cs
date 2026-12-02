using Glasswright.Core.Bench.Cuts;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D12 · hash das sementes dos cortes (HTML: bancada Q1, FNV-1a 32 bits sobre UTF-16).</summary>
    public sealed class CutHashTests
    {
        [TestCase("V01", 2960811038u)]
        [TestCase("B02", 491283175u)]
        [TestCase("", 2166136261u)]
        public void Fnv1a_Text_MatchesHtml(string text, uint expected) =>
            Assert.AreEqual(expected, CutHash.Fnv1a(text));

        [Test]
        public void ClassicSeed_V01Size48_MatchesHtml() =>
            Assert.AreEqual(2961156302u, CutHash.ClassicSeed("V01", 48));
    }
}
