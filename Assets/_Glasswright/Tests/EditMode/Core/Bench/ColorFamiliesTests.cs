using Glasswright.Core.Bench.Cuts;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D12 · família de cor pelo HSL (HTML: bancada Na).</summary>
    public sealed class ColorFamiliesTests
    {
        [TestCase("#ff0000", ColorFamily.Reds)]
        [TestCase("#ffff00", ColorFamily.Yellows)]
        [TestCase("#808000", ColorFamily.Neutrals)] // amarelo escuro (luminosidade ≤ 0,32)
        [TestCase("#00ff00", ColorFamily.Greens)]
        [TestCase("#0000ff", ColorFamily.Blues)]
        [TestCase("#800080", ColorFamily.Purples)]
        [TestCase("#ffffff", ColorFamily.Neutrals)]
        [TestCase("#808080", ColorFamily.Neutrals)] // sem saturação
        [TestCase("#abc", ColorFamily.Blues)] // forma curta
        public void Of_Color_ReturnsHtmlFamily(string color, ColorFamily expected)
        {
            Assert.AreEqual(expected, ColorFamilies.Of(color));
        }

        [Test]
        public void HtmlId_RoundTrips()
        {
            foreach (ColorFamily f in System.Enum.GetValues(typeof(ColorFamily)))
                Assert.AreEqual(f, ColorFamilies.FromHtmlId(f.HtmlId()));
            Assert.AreEqual("vermelhos", ColorFamily.Reds.HtmlId());
            Assert.AreEqual("neutros", ColorFamily.Neutrals.HtmlId());
        }
    }
}
