using Glasswright.Core.Bench.Table;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D13 · a caixa de vidros do corte de estrutura: a tampa some e sobe com K2 ao abrir (HTML: _desenharCaixaVidros).</summary>
    public sealed class GlassBoxTests
    {
        [TestCase(0, 0)]
        [TestCase(.25, .0625)]
        [TestCase(.5, .5)]
        [TestCase(.75, .9375)]
        [TestCase(1, 1)]
        public void Ease_K2_MatchesTheHtml(double t, double expected) =>
            Assert.AreEqual(expected, GlassBox.Ease(t), 1e-12);

        [Test]
        public void Lid_Closed_OpaqueAndInPlace()
        {
            Assert.AreEqual(1, GlassBox.LidAlpha(0), 1e-12);
            Assert.AreEqual(0, GlassBox.LidLift(0), 1e-12);
        }

        [Test]
        public void Lid_HalfOpen_HalfFadedAndLifted20()
        {
            Assert.AreEqual(.5, GlassBox.LidAlpha(.5), 1e-12);
            Assert.AreEqual(20, GlassBox.LidLift(.5), 1e-12);
        }

        [Test]
        public void Rect_IsTheHtmlBox() =>
            Assert.AreEqual(new Unity.Mathematics.double4(1396, 380, 300, 300), GlassBox.Rect);
    }
}
