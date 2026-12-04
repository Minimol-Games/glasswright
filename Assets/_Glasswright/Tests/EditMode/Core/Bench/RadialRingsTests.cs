using Glasswright.Core.Bench.Table;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · os anéis do corte radial na mesa (HTML: desenhar e _desenharFundo): o contorno dos anéis que não são o ativo
    /// e o anel ativo pulsando em dourado.
    /// </summary>
    public sealed class RadialRingsTests
    {
        [Test]
        public void Pulse_ReducedMotion_Half()
        {
            Assert.AreEqual(.5, RadialRings.Pulse(0, true), 1e-12);
            Assert.AreEqual(.5, RadialRings.Pulse(3.7, true), 1e-12);
        }

        [TestCase(0, .5)]
        [TestCase(1, .5 + .5 * 0.80849640381958)]
        [TestCase(2.5, .5 + .5 * -0.70554032557039)]
        public void Pulse_Sine2_2(double time, double expected) =>
            Assert.AreEqual(expected, RadialRings.Pulse(time, false), 1e-9);

        [Test]
        public void Alphas_HalfPulse_MatchTheHtml()
        {
            // HTML: rgba(255,214,120, ,1 + ,08·m) e rgba(214,150,40, ,55 + ,25·m).
            Assert.AreEqual(.14, RadialRings.FillAlpha(.5), 1e-12);
            Assert.AreEqual(.675, RadialRings.StrokeAlpha(.5), 1e-12);
            Assert.AreEqual(.18, RadialRings.FillAlpha(1), 1e-12);
            Assert.AreEqual(.8, RadialRings.StrokeAlpha(1), 1e-12);
        }

        [Test]
        public void Widths_MatchTheHtml()
        {
            Assert.AreEqual(1, RadialRings.OutlineWidth);
            Assert.AreEqual(2.5, RadialRings.ActiveWidth);
            Assert.AreEqual(.28, RadialRings.OutlineAlpha);
        }
    }
}
