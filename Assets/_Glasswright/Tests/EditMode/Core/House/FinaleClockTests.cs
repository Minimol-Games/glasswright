using Glasswright.Core.House;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>E13 · os tempos da cena final (HTML: NV.cenaFinal, 2200 + k · 2800 ms).</summary>
    public sealed class FinaleClockTests
    {
        [TestCase(0, 0)]
        [TestCase(2.19, 0)]
        [TestCase(2.2, 1)]
        [TestCase(5.01, 2)]
        [TestCase(16.3, 6)]
        [TestCase(60, 6)]
        public void LitWindows_OneEvery2800Ms(double time, int lit) => Assert.AreEqual(lit, FinaleClock.LitWindows(time, 6));

        [Test]
        public void BlueThenPhraseThenEnd()
        {
            Assert.IsFalse(FinaleClock.BlueIsLit(18.3, 6));
            Assert.IsTrue(FinaleClock.BlueIsLit(18.5, 6));
            Assert.IsFalse(FinaleClock.PhraseIsShown(18.9, 6));
            Assert.IsTrue(FinaleClock.PhraseIsShown(19.1, 6));
            Assert.IsFalse(FinaleClock.IsOver(23.1, 6));
            Assert.IsTrue(FinaleClock.IsOver(23.3, 6));
        }
    }
}
