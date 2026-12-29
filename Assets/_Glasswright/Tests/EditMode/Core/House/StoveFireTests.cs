using Glasswright.Core.House;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C02 · a brasa que respira e o vapor da chaleira. HTML: me.ovenL e GWchaleira.</summary>
    public sealed class StoveFireTests
    {
        [Test]
        public void Breath_GoesFromHalfToSixtyEightHundredths()
        {
            Assert.AreEqual(StoveFire.RestLight, StoveFire.Breath(0), 1e-9);
            Assert.AreEqual(0.68, StoveFire.Breath(System.Math.PI / 2 / 1.3), 1e-9);
            Assert.AreEqual(0.5, StoveFire.Breath(System.Math.PI * 1.5 / 1.3), 1e-9);
        }

        [TestCase(0, 0)]
        [TestCase(0.8, 0.0625)]
        [TestCase(1.6, 0.5)]
        [TestCase(3.2, 1)]
        [TestCase(9, 1)]
        public void Progress_FollowsTheHtmlCurve(double seconds, double expected) =>
            Assert.AreEqual(expected, StoveFire.Progress(seconds), 1e-9);

        [Test]
        public void Puffs_RiseOneAfterTheOther_AndFade()
        {
            Assert.AreEqual(0.7, StoveFire.PuffAge(0.5, 0), 1e-9);
            Assert.AreEqual(0.1, StoveFire.PuffAge(0.5, 6), 1e-9);
            Assert.AreEqual(0, StoveFire.PuffAge(0.05, 3), 1e-9, "ainda não saiu");
            Assert.AreEqual(1, StoveFire.PuffAge(1, 0), 1e-9, "já sumiu");
            Assert.AreEqual(0.35, StoveFire.PuffRise(0.5), 1e-9);
            Assert.AreEqual(1.4, StoveFire.PuffScale(0.5), 1e-9);
            Assert.AreEqual(0.5, StoveFire.PuffOpacity(0.5), 1e-9);
            Assert.AreEqual(0, StoveFire.PuffOpacity(1), 1e-9);
        }

        [Test]
        public void BoilLight_PeaksInTheMiddle()
        {
            Assert.AreEqual(0, StoveFire.BoilLight(0), 1e-9);
            Assert.AreEqual(0.5, StoveFire.BoilLight(0.5), 1e-9);
            Assert.AreEqual(0, StoveFire.BoilLight(1), 1e-9);
        }
    }
}
