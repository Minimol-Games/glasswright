using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · o chumbo do corte de chumbo dos desenhos da v10 (HTML: gw10_ativo e gw10_chumbo): só nos desenhos da v10 no
    /// corte de chumbo, com g = largura_chumbo·s e os brilhos com no mínimo ,6 px.
    /// </summary>
    public sealed class V10LeadTests
    {
        [TestCase("V01", CutKind.Lead, true)]
        [TestCase("V05", CutKind.Lead, true)]
        [TestCase("V01", CutKind.Classic, false)]
        [TestCase("V01", CutKind.Structure, false)]
        [TestCase("V04", CutKind.Lead, false)]
        [TestCase("V10", CutKind.Lead, false)]
        public void IsActive_V10DesignInTheLeadCut(string window, CutKind cut, bool expected) =>
            Assert.AreEqual(expected, V10Lead.IsActive(HtmlWindows.Get(window), cut));

        [Test]
        public void Width_LeadWidthTimesTheTableScale()
        {
            var glass = HtmlWindows.Get("V01");
            Assert.AreEqual(glass.LeadWidth * 1.25, V10Lead.Width(glass, 1.25), 1e-12);
        }

        [TestCase(2, .14, .6)]
        [TestCase(5, .14, .7)]
        [TestCase(1, .3, .6)]
        [TestCase(4, .3, 1.2)]
        public void Highlight_AtLeast06(double width, double factor, double expected) =>
            Assert.AreEqual(expected, V10Lead.Highlight(width, factor), 1e-12);
    }
}
