using Glasswright.Core.House;
using Glasswright.Core.Tests.Support;
using Glasswright.Core.Windows;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C09 · o croqui da ficha (HTML: GWcroqui e GWcotasDraw).</summary>
    public sealed class DimensionSketchTests
    {
        private const double U = 620 / 26.0;

        private static WindowShape Shape(string window) => HtmlContent.Instance.StainedGlassShape(window);

        [Test]
        public void Rectangle_FitsTheRoomLeftForTheDimensions()
        {
            var shape = Shape("V01"); // 600 × 480
            var s = new DimensionSketch(shape, null);
            Assert.AreEqual(440, s.CanvasHeight);
            var scale = (440 - 6.2 * U) / 480;
            Assert.AreEqual(480 * scale, s.Window.w, 1e-9, "HTML: bhMax manda");
            Assert.AreEqual(1.6 * U, s.Window.y, 1e-9);
            Assert.AreEqual(2 * U + (620 - 7.2 * U - 600 * scale) / 2, s.Window.x, 1e-9, "centrada na largura");
            var dims = WindowDimensions.Of(shape);
            var w = s.Line(dims[0], false);
            Assert.IsFalse(w.Vertical);
            Assert.AreEqual(s.Window.y + s.Window.w + 1.2 * U, w.From.y, 1e-9);
            Assert.AreEqual(s.Window.z, w.To.x - w.From.x, 1e-9);
            var h = s.Line(dims[1], false);
            Assert.IsTrue(h.Vertical);
            Assert.AreEqual(s.Window.x + s.Window.z + 1.3 * U, h.From.x, 1e-9);
        }

        [Test]
        public void Arch_SpringAndRiseMeetAtTheSpringing()
        {
            var shape = Shape("V05");
            var s = new DimensionSketch(shape, null);
            Assert.AreEqual(600, s.CanvasHeight);
            var dims = WindowDimensions.Of(shape);
            Assert.AreEqual(s.SpringY, s.Line(dims[1], false).To.y, 1e-9);
            Assert.AreEqual(s.SpringY, s.Line(dims[2], false).From.y, 1e-9);
            Assert.AreEqual(s.Window.y, s.Line(dims[2], false).To.y, 1e-9);
        }

        [Test]
        public void Radius_GoesToTheMiddle_ThenToTheMeasuredCenter()
        {
            var shape = Shape("V05");
            var s = new DimensionSketch(shape, null);
            var r = WindowDimensions.Of(shape)[3];
            Assert.AreEqual(s.Window.x + s.Window.z / 2, s.Line(r, false).To.x, 1e-9);
            Assert.AreEqual(s.Window.x + r.Real / 0.15 * s.Window.z / shape.Width, s.Line(r, true).To.x, 1e-9);
        }

        [Test]
        public void ArchRadius_SegmentalFromTheChordAndTheRise()
        {
            // 100 cm de corda e 30 de flecha: (50² + 30²) / (2 · 30) = 56,7.
            Assert.AreEqual(57, WindowDimensions.ArchRadius(new WindowShape(667, 800, "arco", 200)));
            Assert.AreEqual(57, WindowDimensions.ArchRadius(Shape("V05")), "HTML: \"ogiva · raio 57\"");
            Assert.AreEqual(0, WindowDimensions.ArchRadius(Shape("V01")));
        }
    }
}
