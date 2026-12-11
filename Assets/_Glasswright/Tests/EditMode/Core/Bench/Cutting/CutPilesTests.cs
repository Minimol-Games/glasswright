using System.Linq;
using Glasswright.Core.Bench.Cutting;
using Glasswright.Core.Bench.Cuts;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench.Cutting
{
    /// <summary>D02 · os montes por cor nas laterais da mesa depois do corte (HTML: gw10_montes).</summary>
    public sealed class CutPilesTests
    {
        [Test]
        public void Arrange_LargestFirstToTheLeft_ThenTheSideWithLess()
        {
            // Vermelhos 500 vão à esquerda (0 ≤ 0); azuis 300: 500 > 0·1,15, à direita; amarelos 200: 500 > 345, à
            // direita. Na direita, pela ordem da mesa: amarelos em cima, azuis embaixo, a altura pela área.
            var piles = CutPiles.Arrange(new[]
            {
                (ColorFamily.Blues, 300.0), (ColorFamily.Reds, 500.0), (ColorFamily.Yellows, 200.0),
            });
            Assert.AreEqual(3, piles.Count);
            var reds = piles.Single(p => p.Family == ColorFamily.Reds);
            Assert.AreEqual(0, reds.Side);
            Assert.AreEqual(new double4(170, 330, 700, 960), reds.Rect);
            Assert.AreEqual(4242u, reds.Seed);

            var yellows = piles.Single(p => p.Family == ColorFamily.Yellows);
            Assert.AreEqual(1, yellows.Side);
            Assert.AreEqual(1220, yellows.Rect.x, 1e-9);
            Assert.AreEqual(130, yellows.Rect.y, 1e-9);
            Assert.AreEqual(1770, yellows.Rect.z, 1e-9);
            Assert.AreEqual(130 + 590 * 200 / 500.0, yellows.Rect.w, 1e-9);
            Assert.AreEqual(4242u + 31, yellows.Seed);

            var blues = piles.Single(p => p.Family == ColorFamily.Blues);
            Assert.AreEqual(1, blues.Side);
            Assert.AreEqual(yellows.Rect.w, blues.Rect.y, 1e-9);
            Assert.AreEqual(720, blues.Rect.w, 1e-9);
            Assert.AreEqual(4242u + 977 + 31, blues.Seed);
        }

        [Test]
        public void Arrange_CloseAreas_StayOnTheLeftWithin15Percent()
        {
            // 100 à esquerda; 90: 100 > 0, à direita; 20: 100 ≤ 90·1,15 = 103,5, à esquerda.
            var piles = CutPiles.Arrange(new[]
            {
                (ColorFamily.Greens, 100.0), (ColorFamily.Purples, 90.0), (ColorFamily.Neutrals, 20.0),
            });
            Assert.AreEqual(0, piles.Single(p => p.Family == ColorFamily.Greens).Side);
            Assert.AreEqual(1, piles.Single(p => p.Family == ColorFamily.Purples).Side);
            Assert.AreEqual(0, piles.Single(p => p.Family == ColorFamily.Neutrals).Side);
            // Na esquerda, verdes antes dos claros, e a semente conta a posição no lado.
            var greens = piles.Single(p => p.Family == ColorFamily.Greens);
            var clears = piles.Single(p => p.Family == ColorFamily.Neutrals);
            Assert.AreEqual(330 + 630 * 100 / 120.0, greens.Rect.w, 1e-9);
            Assert.AreEqual(greens.Rect.w, clears.Rect.y, 1e-9);
            Assert.AreEqual(4242u + 977, clears.Seed);
        }

        [Test]
        public void Arrange_Nothing_NoPiles()
        {
            Assert.IsEmpty(CutPiles.Arrange(new (ColorFamily, double)[0]));
        }
    }
}
