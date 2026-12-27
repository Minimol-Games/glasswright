using System.Collections.Generic;
using Glasswright.Core.Characters;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Characters
{
    /// <summary>F01 · o piscar dos personagens (HTML: GWRET.montaFull, blink).</summary>
    public sealed class BlinkClockTests
    {
        private static BlinkClock Clock(params double[] draws)
        {
            var queue = new Queue<double>(draws);
            var clock = new BlinkClock(() => queue.Dequeue());
            clock.Start(0);
            return clock;
        }

        [Test]
        public void IsClosed_FirstBlink_ComesAfter1200msPlusTheDraw_AndLasts120ms()
        {
            var clock = Clock(0.4, 0.9, 0);
            Assert.IsFalse(clock.IsClosed(2.19));
            Assert.IsTrue(clock.IsClosed(2.2));
            Assert.IsTrue(clock.IsClosed(2.31));
            Assert.IsFalse(clock.IsClosed(2.33));
            Assert.IsFalse(clock.IsClosed(2.5), "sem a segunda piscada");
        }

        [Test]
        public void IsClosed_Bust_BlinksFirstAfter1500msPlusTheDraw()
        {
            var draws = new Queue<double>(new[] { 0.4, 0.9, 0 });
            var clock = new BlinkClock(() => draws.Dequeue());
            clock.Start(0, BlinkClock.FirstBlinkBust);
            Assert.IsFalse(clock.IsClosed(2.49));
            Assert.IsTrue(clock.IsClosed(2.5));
        }

        [Test]
        public void IsClosed_OneInFour_BlinksAgain160msLater()
        {
            var clock = Clock(0, 0.24, 0);
            Assert.IsTrue(clock.IsClosed(1.2));
            Assert.IsFalse(clock.IsClosed(1.4));
            Assert.IsTrue(clock.IsClosed(1.49));
            Assert.IsTrue(clock.IsClosed(1.58));
            Assert.IsFalse(clock.IsClosed(1.6));
        }

        [Test]
        public void IsClosed_NextBlink_ComesThreeToSixSecondsAfterTheLast()
        {
            var clock = Clock(0, 0.9, 0.5, 0.9, 0);
            Assert.IsTrue(clock.IsClosed(1.2));
            Assert.IsFalse(clock.IsClosed(5.69));
            Assert.IsTrue(clock.IsClosed(5.7), "3 + 0,5 × 3");
        }
    }
}
