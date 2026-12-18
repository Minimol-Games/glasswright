using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D10 · o rótulo do girar (HTML: A5.desenhar com this.o.rotulo()).</summary>
    public sealed class GestureLabelTests
    {
        [Test]
        public void FixedText_GamepadShowsTheShoulders_KeyboardUsesTheKeyText()
        {
            Assert.AreEqual("LB · RB", GestureLabel.FixedText(true));
            Assert.IsNull(GestureLabel.FixedText(false));
            Assert.AreEqual("R", GestureLabel.RotateKey);
        }

        [Test]
        public void Scale_IsScreenPixelsPerTablePixel()
        {
            Assert.AreEqual(1.5, GestureLabel.Scale(new double2(10, 20), new double2(160, 20)), 1e-9);
            Assert.AreEqual(.5, GestureLabel.Scale(new double2(0, 0), new double2(0, 50)), 1e-9);
        }
    }
}
