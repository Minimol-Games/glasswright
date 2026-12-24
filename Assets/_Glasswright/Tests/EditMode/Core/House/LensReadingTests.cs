using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C09 · o que a lupa da medição mostra (HTML: B0 e GWlupaVara).</summary>
    public sealed class LensReadingTests
    {
        private static MeasureSession Session(string window)
        {
            var s = new MeasureSession(new GameState(), HtmlContent.Instance.StainedGlassShape(window));
            s.Attach();
            return s;
        }

        [Test]
        public void Far_ShowsEightCentimetersAndNoEdge()
        {
            var s = Session("V01"); // 90 cm
            s.Pull(0.5);
            var lens = LensReading.Of(s);
            Assert.AreEqual(1, lens.Zoom);
            Assert.AreEqual(37, lens.FirstTick);
            Assert.AreEqual(45, lens.LastTick);
            Assert.AreEqual(250, lens.XOf(45), 1e-9, "a marca de latão");
            Assert.AreEqual(220, lens.XOf(44), 1e-9);
            Assert.IsFalse(lens.HasEdge);
        }

        [Test]
        public void Near_ZoomsAndShowsTheWoodEdge()
        {
            var s = Session("V01");
            s.Pull(s.PositionOf(87));
            var lens = LensReading.Of(s);
            Assert.AreEqual(1.3, lens.Zoom, "HTML: z = 1,3 a menos de 6 cm");
            Assert.IsTrue(lens.HasEdge);
            Assert.AreEqual(250 + 3 * 39, lens.EdgeX, 1e-6);
            Assert.IsFalse(lens.StoneEdge);
            Assert.IsFalse(lens.Touching);
        }

        [Test]
        public void AtTheEdge_Touches()
        {
            var s = Session("V01");
            s.Pull(1);
            Assert.IsTrue(LensReading.Of(s).Touching);
            Assert.AreEqual(90, LensReading.Of(s).RoundedReading);
        }

        [Test]
        public void AfterAFarReading_ShowsThePencilMark_UntilTheNextDimension()
        {
            var s = Session("V01");
            s.Pull(s.PositionOf(85));
            s.Release(500, false);
            var lens = LensReading.Of(s);
            Assert.IsTrue(lens.HasMiss, "HTML: n.GWrisco");
            Assert.IsTrue(lens.MissShort);
            Assert.AreEqual(lens.XOf(85), lens.MissX, 1e-9);
            s.Pull(1);
            s.Release(500, false);
            Assert.IsFalse(LensReading.Of(s).HasMiss);
        }

        [Test]
        public void Compass_NeverZoomsNorShowsTheEdge()
        {
            var s = Session("V05");
            for (var i = 0; i < 3; i++)
            {
                s.Attach();
                s.Pull(1);
                s.Release(500, false);
            }
            s.Attach();
            s.Pull(s.TargetPosition);
            var lens = LensReading.Of(s);
            Assert.AreEqual(1, lens.Zoom);
            Assert.IsFalse(lens.HasEdge);
            Assert.IsTrue(lens.Touching);
        }

        [Test]
        public void Done_KeepsTheLastInstrumentAtTheRealSize()
        {
            var s = Session("V01");
            s.MeasureAll();
            Assert.AreEqual(1, s.Position, 1e-9, "HTML: vis(d, kReal(d), rl), sem n.place() na última");
            Assert.AreEqual(72, LensReading.Of(s).RoundedReading);
        }
    }
}
