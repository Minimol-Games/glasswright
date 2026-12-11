using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · a tela lógica de 1920 × 1080 dentro da janela: inteira, centrada, com faixas onde a proporção não é 16:9
    /// (o palco do HTML, escalado para caber).
    /// </summary>
    public sealed class TableViewportTests
    {
        [Test]
        public void Fit_SixteenByNine_FillsTheWindow()
        {
            var v = TableViewport.Fit(1920, 1080);
            Assert.AreEqual(new double4(0, 0, 1, 1), v.Rect);
            Assert.AreEqual(1, v.Scale, 1e-12);
        }

        [Test]
        public void Fit_SteamDeck_HasBarsAboveAndBelow()
        {
            // 1280 × 800 (16:10): a tela lógica ocupa 1280 × 720, com 40 px em cima e embaixo.
            var v = TableViewport.Fit(1280, 800);
            Assert.AreEqual(0, v.Rect.x, 1e-12);
            Assert.AreEqual(40.0 / 800, v.Rect.y, 1e-12);
            Assert.AreEqual(1, v.Rect.z, 1e-12);
            Assert.AreEqual(720.0 / 800, v.Rect.w, 1e-12);
            Assert.AreEqual(1280.0 / 1920, v.Scale, 1e-12);
        }

        [Test]
        public void Fit_UltraWide_HasBarsOnTheSides()
        {
            var v = TableViewport.Fit(2560, 1080);
            Assert.AreEqual(320.0 / 2560, v.Rect.x, 1e-12);
            Assert.AreEqual(0, v.Rect.y, 1e-12);
            Assert.AreEqual(1920.0 / 2560, v.Rect.z, 1e-12);
            Assert.AreEqual(1, v.Rect.w, 1e-12);
        }

        [Test]
        public void ToLogical_WindowPixel_IsTheLogicalPointWithYDown()
        {
            // O pixel da janela tem y para cima (Input System); a tela lógica tem y para baixo, como o canvas.
            var v = TableViewport.Fit(1280, 800);
            Assert.AreEqual(new double2(0, 0), v.ToLogical(new double2(0, 760)));
            Assert.AreEqual(new double2(1920, 1080), v.ToLogical(new double2(1280, 40)));
            Assert.AreEqual(new double2(960, 540), v.ToLogical(new double2(640, 400)));
        }

        [Test]
        public void ToPixel_LogicalPoint_IsTheWindowPixelWithYUp()
        {
            // O inverso do ToLogical: os rótulos da solda vão da mesa à janela.
            var v = TableViewport.Fit(1280, 800);
            Assert.AreEqual(new double2(0, 760), v.ToPixel(new double2(0, 0)));
            Assert.AreEqual(new double2(1280, 40), v.ToPixel(new double2(1920, 1080)));
            Assert.AreEqual(new double2(640, 400), v.ToPixel(new double2(960, 540)));
        }

        [Test]
        public void Contains_PointerOnTheBars_IsOutside()
        {
            var v = TableViewport.Fit(1280, 800);
            Assert.IsTrue(v.Contains(new double2(640, 400)));
            Assert.IsFalse(v.Contains(new double2(640, 20)));
            Assert.IsFalse(v.Contains(new double2(640, 790)));
        }
    }
}
