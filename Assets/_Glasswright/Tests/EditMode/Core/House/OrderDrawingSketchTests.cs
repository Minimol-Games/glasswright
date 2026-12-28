using Glasswright.Core.House;
using Glasswright.Core.Tests.Support;
using Glasswright.Core.Windows;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C01 · as medidas do desenho da encomenda (HTML: O0).</summary>
    public sealed class OrderDrawingSketchTests
    {
        [Test]
        public void Wide_FillsSeventyPercentOfTheWidth()
        {
            var s = new OrderDrawingSketch(HtmlContent.Instance.StainedGlassShape("V01")); // 600 × 480
            Assert.AreEqual(57, s.Lines.Window.x, 1e-9);
            Assert.AreEqual(108.6, s.Lines.Window.y, 1e-9);
            Assert.AreEqual(266, s.Lines.Window.z, 1e-9);
            Assert.AreEqual(212.8, s.Lines.Window.w, 1e-9);
            var height = s.Lines.Line(s.Dimensions[1], true);
            Assert.AreEqual(323 + 1.3 * 16, height.From.x, 1e-9, "HTML: colX = bx + bw + 1,3u, u = 16");
            Assert.AreEqual(30.4, s.FigureX, 1e-9);
            Assert.AreEqual(321.4, s.FigureBase, 1e-9);
            Assert.AreEqual(221.4, s.FigureHeight, 1e-9, "HTML: a figura para em 0,2 da altura");
        }

        [Test]
        public void Tall_FigureKeepsTheScaleOfTheWindow()
        {
            // 100 × 300 cm.
            var s = new OrderDrawingSketch(new WindowShape(667, 2000, "retangular", 0));
            Assert.AreEqual(320, s.Lines.Window.w, 1e-9);
            Assert.AreEqual(170 * 320 / 300.0, s.FigureHeight, 1e-9);
        }

        [Test]
        public void Arch_HasTheSpringingInsideTheWindow()
        {
            var shape = HtmlContent.Instance.StainedGlassShape("V05");
            var s = new OrderDrawingSketch(shape);
            var w = s.Lines.Window;
            Assert.IsTrue(s.Lines.Arched);
            Assert.AreEqual(w.y + shape.SpringY * w.w / shape.Height, s.Lines.SpringY, 1e-9);
            Assert.AreEqual(4, s.Dimensions.Count, "largura, nascente, flecha e raio");
        }

        [Test]
        public void Round_HasNoFigure()
        {
            Assert.AreEqual(0, new OrderDrawingSketch(new WindowShape(600, 600, "oculo", 0)).FigureHeight);
        }
    }
}
