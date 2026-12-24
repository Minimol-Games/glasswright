using Glasswright.Core.House;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C10 · o cordão de massa. Os números saíram do código do próprio HTML (H.puttyDep, H.puttyFrac, H.puttyCov e
    /// H.puttyQual), rodado no Node com double.
    /// </summary>
    public sealed class PuttyBeadTests
    {
        private const double Tolerance = 1e-6;

        private static void Ring(PuttyBead bead, int ring, double amount, double roughness)
        {
            Assert.AreEqual(amount, bead.Amount[ring], Tolerance, $"massa do anel {ring}");
            Assert.AreEqual(roughness, bead.Roughness[ring], Tolerance, $"rugosidade do anel {ring}");
        }

        [Test]
        public void Deposit_QuarterTurn_FeathersFourRingsAtTheEnds()
        {
            var bead = new PuttyBead();
            bead.Deposit(0, 0.25, 1, 0.25);
            Ring(bead, 0, 1, 0.25);
            Ring(bead, 96, 1, 0.25);
            Ring(bead, 98, 0.5, 0.25);
            Ring(bead, 100, 0, 0);
            Ring(bead, 382, 0.5, 0.25);
            Assert.AreEqual(0.26482928240740744, bead.Coverage, Tolerance);
            Assert.AreEqual(0.2604166666666667, bead.Quality, Tolerance);
        }

        [Test]
        public void Deposit_AcrossTheStart_WrapsAround()
        {
            var bead = new PuttyBead();
            bead.Deposit(0.95, 1.03, 0.52, 0.72);
            Ring(bead, 0, 0.52, 0.72);
            Ring(bead, 10, 0.52, 0.72);
            Ring(bead, 382, 0.52, 0.72);
            Ring(bead, 50, 0, 0);
            Assert.AreEqual(0.09152981111111118, bead.Coverage, Tolerance);
        }

        [Test]
        public void Deposit_SecondPassBackwards_ThickensAndSmooths()
        {
            var bead = new PuttyBead();
            bead.Deposit(0.95, 1.03, 0.52, 0.72);
            bead.Deposit(0.03, -0.05, 1.12, 0.7);
            Ring(bead, 0, 1.12, 0.35);
            Assert.AreEqual(0.09498942962962964, bead.Coverage, Tolerance);
            Assert.AreEqual(0.09135774, bead.Quality, Tolerance);
        }

        [Test]
        public void Fill_Half_IsSmoothUpToTheMiddle()
        {
            var bead = new PuttyBead();
            bead.Fill(0.5);
            Ring(bead, 100, 1, 0);
            Ring(bead, 382, 0, 0);
            Assert.AreEqual(0.4993248456790123, bead.Coverage, Tolerance);
            bead.Fill(1);
            Assert.AreEqual(1, bead.Quality, Tolerance);
        }

        [Test]
        public void Settle_ClosesTheGaps_AndLowersTheBead()
        {
            var bead = new PuttyBead();
            bead.Deposit(0, 0.25, 0.52, 0.72);
            Assert.AreEqual(0.8, bead.Height);
            bead.Settle();
            Ring(bead, 0, 1, 0);
            Ring(bead, 200, 1, 0);
            Assert.AreEqual(1, bead.Coverage, Tolerance);
            Assert.AreEqual(0.66, bead.Height, "HTML: H.pFlat = 0.66");
        }
    }
}
