using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D04 · clique duplo e giro pela roda (HTML: dblclick, wheel com ultGiro 160 ms).</summary>
    public sealed class PieceClickTimingTests
    {
        [Test]
        public void Click_SecondWithinTimeAndDistance_IsDouble()
        {
            var t = new PieceClickTiming();
            Assert.IsFalse(t.Click(1, new double2(100, 100)));
            Assert.IsTrue(t.Click(1.4, new double2(103, 101)));
        }

        [Test]
        public void Click_TooLateOrTooFar_IsSingle()
        {
            var t = new PieceClickTiming();
            t.Click(1, new double2(100, 100));
            Assert.IsFalse(t.Click(1.6, new double2(100, 100)), "tarde");
            Assert.IsFalse(t.Click(1.7, new double2(110, 100)), "longe");
        }

        [Test]
        public void Click_ThirdInARow_StartsANewPair()
        {
            var t = new PieceClickTiming();
            t.Click(1, double2.zero);
            Assert.IsTrue(t.Click(1.1, double2.zero));
            Assert.IsFalse(t.Click(1.2, double2.zero));
            Assert.IsTrue(t.Click(1.3, double2.zero));
        }

        [Test]
        public void WheelRotate_Within160Ms_OnlyOnce()
        {
            var t = new PieceClickTiming();
            Assert.IsTrue(t.WheelRotate(1));
            Assert.IsFalse(t.WheelRotate(1.15));
            Assert.IsTrue(t.WheelRotate(1.17));
        }

        [Test]
        public void WheelRotate_AfterNewGrab_RotatesAtOnce()
        {
            var t = new PieceClickTiming();
            t.WheelRotate(1);
            t.NewGrab();
            Assert.IsTrue(t.WheelRotate(1.05));
        }
    }
}
