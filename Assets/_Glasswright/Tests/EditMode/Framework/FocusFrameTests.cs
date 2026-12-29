using Glasswright.Framework.Picking;
using NUnit.Framework;
using UnityEngine;

namespace Glasswright.Framework.Tests
{
    /// <summary>A06 · a moldura do foco das telas 3D (HTML: GWfocoForma).</summary>
    public sealed class FocusFrameTests
    {
        [Test]
        public void TryPlace_LeavesAGapAroundTheTarget()
        {
            Assert.IsTrue(FocusFrame.TryPlace(Rect.MinMaxRect(40, 50, 60, 70), out var f));
            AssertRect(39.4f, 49, 60.6f, 71, f);
        }

        [Test]
        public void TryPlace_StopsAtTheScreenEdges()
        {
            Assert.IsTrue(FocusFrame.TryPlace(Rect.MinMaxRect(-5, -5, 10, 20), out var f));
            AssertRect(0, 0, 10.6f, 21, f);
        }

        [Test]
        public void TryPlace_SmallOnOneSide_UsesTheSmallestFrame()
        {
            Assert.IsTrue(FocusFrame.TryPlace(Rect.MinMaxRect(20, 50, 40, 51), out var f));
            AssertRect(28.5f, 48.5f, 31.5f, 52.5f, f);
        }

        [TestCase(10, 10, 54, 20)]
        [TestCase(10, 10, 20, 54)]
        [TestCase(-20, 10, 0, 20)]
        [TestCase(100, 10, 120, 20)]
        [TestCase(10, 100, 20, 120)]
        public void TryPlace_TooBigOrOffScreen_HasNoFrame(float left, float top, float right, float bottom) =>
            Assert.IsFalse(FocusFrame.TryPlace(Rect.MinMaxRect(left, top, right, bottom), out _));

        private static void AssertRect(float left, float top, float right, float bottom, Rect r)
        {
            Assert.AreEqual(left, r.xMin, 1e-3);
            Assert.AreEqual(top, r.yMin, 1e-3);
            Assert.AreEqual(right, r.xMax, 1e-3);
            Assert.AreEqual(bottom, r.yMax, 1e-3);
        }
    }
}
