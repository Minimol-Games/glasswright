using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · a mesa no gamepad (HTML: laço do controle): gatilhos e analógico direito dão um "giro de roda" de 60 px
    /// a cada 0,09 s; o analógico esquerdo anda a 1250 px/s no máximo, com zona morta de 0,18 e curva 1,7.
    /// </summary>
    public sealed class TablePadTests
    {
        [Test]
        public void ZoomTick_HeldTrigger_RepeatsEveryNinetyMilliseconds()
        {
            var pad = new TablePad();
            var notch = TableCamera.WheelFactor(-60, false, false);
            Assert.AreEqual(notch, pad.ZoomTick(.016, 1, false), 1e-12, "o primeiro toque vale na hora");
            var fired = 0;
            for (var i = 0; i < 10; i++)
                if (pad.ZoomTick(.016, 1, false) != 1) fired++;
            // 10 quadros de 16 ms = 160 ms: mais um giro, quando o tempo passa de 90 ms (no 6º quadro).
            Assert.AreEqual(1, fired);
        }

        [Test]
        public void ZoomTick_ZoomOutAndInverted_FollowTheWheel()
        {
            Assert.AreEqual(TableCamera.WheelFactor(60, false, false), new TablePad().ZoomTick(.016, -1, false), 1e-12);
            Assert.AreEqual(TableCamera.WheelFactor(-60, false, true), new TablePad().ZoomTick(.016, 1, true), 1e-12);
        }

        [Test]
        public void ZoomTick_Released_DoesNotZoomButKeepsTheCooldown()
        {
            var pad = new TablePad();
            pad.ZoomTick(.016, 1, false);
            Assert.AreEqual(1, pad.ZoomTick(.016, 0, false));
            Assert.AreEqual(1, pad.ZoomTick(.016, 1, false), "ainda dentro dos 90 ms");
        }

        [Test]
        public void StickVelocity_InsideDeadZone_IsZero()
        {
            Assert.AreEqual(double2.zero, TablePad.StickVelocity(new double2(.1, .12)));
        }

        [Test]
        public void StickVelocity_FullTilt_IsTwelveHundredFiftyPixelsPerSecond()
        {
            var v = TablePad.StickVelocity(new double2(0, 1));
            Assert.AreEqual(0, v.x, 1e-12);
            Assert.AreEqual(1250, v.y, 1e-9);
            var d = TablePad.StickVelocity(new double2(.6, .8));
            Assert.AreEqual(1250, math.length(d), 1e-9);
        }

        [Test]
        public void StickVelocity_HalfTilt_FollowsTheCurve()
        {
            // HTML: ((n − 0,18) / (1 − 0,18))^1,7 · 1250 / n, vezes o eixo.
            var n = .5;
            var expected = math.pow((n - .18) / (1 - .18), 1.7) * 1250;
            Assert.AreEqual(expected, TablePad.StickVelocity(new double2(n, 0)).x, 1e-9);
        }
    }
}
