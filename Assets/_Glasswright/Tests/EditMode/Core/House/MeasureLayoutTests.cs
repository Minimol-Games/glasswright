using Glasswright.Core.House;
using Glasswright.Core.Tests.Support;
using Glasswright.Core.Windows;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C09 · onde cada instrumento corre na janela e a câmera da medição (HTML: lines e len em ln("medicao"), H.CAM.med).
    /// </summary>
    public sealed class MeasureLayoutTests
    {
        private static MeasureLayout Layout(string window, double sill) =>
            new MeasureLayout(HtmlContent.Instance.StainedGlassShape(window), new double2(-0.55, sill));

        private static void AreEqual(double x, double y, double2 p)
        {
            Assert.AreEqual(x, p.x, 1e-9);
            Assert.AreEqual(y, p.y, 1e-9);
        }

        [Test]
        public void Line_Rectangle_WidthNearTheSill_HeightInTheMiddle()
        {
            var m = Layout("V01", 1.05); // 0,9 × 0,72 m
            AreEqual(-1.0, 1.15, m.Line(DimensionKind.Width).Start);
            AreEqual(-0.1, 1.15, m.Line(DimensionKind.Width).End);
            AreEqual(-0.55, 1.05, m.Line(DimensionKind.Height).Start);
            AreEqual(-0.55, 1.77, m.Line(DimensionKind.Height).End);
        }

        [Test]
        public void Line_Arch_SpringRunsUpTheJamb_AndTheRiseStartsOnTheChord()
        {
            var shape = HtmlContent.Instance.StainedGlassShape("V02");
            var m = Layout("V02", 0.86);
            var spring = 0.86 + 0.99 * (1 - shape.SpringY / shape.Height);
            AreEqual(-0.94 + 0.02, 0.86, m.Line(DimensionKind.Spring).Start);
            AreEqual(-0.94 + 0.02, spring, m.Line(DimensionKind.Spring).End);
            AreEqual(-0.55, spring, m.Line(DimensionKind.Rise).Start);
            AreEqual(-0.55, 1.85, m.Line(DimensionKind.Rise).End);
        }

        [Test]
        public void Camera_FramesTheWindow()
        {
            var m = Layout("V01", 1.05);
            AreEqual(-0.55, 1.41, m.Center);
            // HTML: 2·atan((max(h, w·9/16) + 0,75) / 2 / 6,6), no mínimo 16.
            Assert.AreEqual(16, m.CameraFieldOfView, 1e-9);
            var tall = Layout("V05", 1.12);
            var h = HtmlContent.Instance.StainedGlassShape("V05").Height * 0.0015;
            Assert.AreEqual(math.max(16, math.degrees(2 * math.atan((h + 0.75) / 2 / 6.6))), tall.CameraFieldOfView, 1e-9);
        }
    }
}
