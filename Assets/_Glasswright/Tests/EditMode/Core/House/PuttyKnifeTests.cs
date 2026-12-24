using Glasswright.Core.House;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C10 · a faca da massa: a mão com o mouse e a tecla segurada. A volta inteira foi comparada com o n.fx do HTML,
    /// rodado no Node. HTML: n.GWm e n.hM.prog.
    /// </summary>
    public sealed class PuttyKnifeTests
    {
        private const double Frame = 1 / 60.0;

        [Test]
        public void Follow_OneTurnIn2500ms_MatchesTheHtmlFrameByFrame()
        {
            var bead = new PuttyBead();
            var knife = new PuttyKnife(bead);
            var t = 0.0;
            var frames = 0;
            // No HTML medido a faca já estava presa no 0 antes do primeiro passo.
            knife.Follow(0, 0, 400, Frame);
            while (bead.Coverage < InstallSession.EnoughCoverage && frames < 2000)
            {
                frames++;
                t += Frame / 2.5;
                knife.Follow(t % 1, 0, 400, Frame);
            }
            Assert.AreEqual(147, frames);
            Assert.AreEqual(0.9609446939099351, knife.Position, 1e-6);
            Assert.AreEqual(0.4, knife.Speed, 1e-6);
            Assert.AreEqual(0.8986623748845465, bead.Quality, 1e-6);
            Assert.AreEqual(1.063411, bead.Amount[1], 1e-6);
            Assert.AreEqual(0.151665, bead.Roughness[98], 1e-6);
        }

        [Test]
        public void Follow_FarFromTheEdge_DoesNotGrab_ButKeepsWithMoreSlack()
        {
            var knife = new PuttyKnife(new PuttyBead());
            // Janela de 400 px: pega a 60, segura até 120.
            knife.Follow(0.1, 61, 400, Frame);
            Assert.IsFalse(knife.Attached);
            knife.Follow(0.1, 59, 400, Frame);
            Assert.IsTrue(knife.Attached);
            knife.Follow(0.1, 119, 400, Frame);
            Assert.IsTrue(knife.Attached);
            Assert.AreEqual(0, knife.Lifts);
            knife.Follow(0.1, 121, 400, Frame);
            Assert.IsFalse(knife.Attached);
            Assert.AreEqual(1, knife.Lifts, "largar no meio conta");
            knife.Release();
            Assert.AreEqual(1, knife.Lifts, "soltar já solto não conta");
        }

        [Test]
        public void GrabAndKeepDistance_SmallWindow_HaveAFloor()
        {
            Assert.AreEqual(44, PuttyKnife.GrabDistance(100));
            Assert.AreEqual(84, PuttyKnife.KeepDistance(100));
        }

        [Test]
        public void Follow_CuttingThroughTheMiddle_RepositionsWithoutPutty()
        {
            var bead = new PuttyBead();
            var knife = new PuttyKnife(bead);
            knife.Follow(0, 0, 400, Frame);
            knife.Follow(0.45, 0, 400, Frame);
            Assert.AreEqual(0.45, knife.Position, 1e-9);
            Assert.AreEqual(0, bead.Coverage);
        }

        [Test]
        public void Follow_Backwards_CrossesTheStart()
        {
            var knife = new PuttyKnife(new PuttyBead());
            knife.Follow(0.02, 0, 400, Frame);
            knife.Follow(0.98, 0, 400, Frame);
            Assert.AreEqual(-1, knife.Direction);
            Assert.Less(knife.Position, 0.02);
        }

        [TestCase(0.0, 1.12, 0.7)]
        [TestCase(0.3, 1.0, 0.22)]
        [TestCase(0.6, 0.76, 0.47)]
        [TestCase(0.9, 0.52, 0.72)]
        [TestCase(2.0, 0.52, 0.72)]
        public void AmountAndLumps_BySpeed(double speed, double amount, double lumps)
        {
            Assert.AreEqual(amount, PuttyKnife.AmountAt(speed), 1e-9);
            Assert.AreEqual(lumps, PuttyKnife.LumpsAt(speed), 1e-9);
        }

        [Test]
        public void Hold_StopsAtEachQuarter_UntilReleased()
        {
            var bead = new PuttyBead();
            var knife = new PuttyKnife(bead);
            Assert.AreEqual(0.2, knife.Hold(0.2), 1e-9);
            knife.ReleaseHold();
            Assert.AreEqual(0.25, knife.Hold(0.6), 1e-9, "soltar antes do canto não libera o próximo");
            for (var quarter = 2; quarter <= 4; quarter++)
            {
                knife.ReleaseHold();
                Assert.AreEqual(quarter * 0.25, knife.Hold(1.08), 1e-9);
            }
            Assert.AreEqual(1, bead.Quality, 1e-9);
        }
    }
}
