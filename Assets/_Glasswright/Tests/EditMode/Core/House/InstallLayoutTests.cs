using Glasswright.Core.House;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C10 · a posição dos painéis, das barras e da câmera da instalação. HTML: Ze.cuts, H.panels, H.bars e H.CAM.close.
    /// </summary>
    public sealed class InstallLayoutTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static InstallLayout Of(string orderId, double sill) =>
            new InstallLayout(C.StainedGlassShape(C.OrderStainedGlass(orderId)), new double2(-0.55, sill));

        [TestCase("E01", 1.05)]
        [TestCase("E02", 0.86)]
        [TestCase("E05", 1.12)]
        public void Panels_StackFromTheSillToTheTop(string orderId, double sill)
        {
            var l = Of(orderId, sill);
            Assert.AreEqual(sill, l.Placed(0).y, 1e-9, "o de baixo apoia no peitoril");
            Assert.AreEqual(sill + l.Height, l.Placed(l.PanelCount - 1).y + l.PanelHeight, 1e-9);
            Assert.AreEqual(l.PanelCount - 1, l.BarCount, "uma barra em cada emenda");
            for (var i = 0; i < l.BarCount; i++) Assert.AreEqual(l.Placed(i + 1).y, l.Bar(i).y, 1e-9);
        }

        [Test]
        public void Leaning_EachPanelBehindTheOther()
        {
            var l = Of("E01", 1.05);
            Assert.AreEqual(0.55, l.Leaning(0).x, 1e-9);
            Assert.AreEqual(0.85, l.Leaning(1).x, 1e-9);
            Assert.AreEqual(0.47, l.Leaning(1).z, 1e-9, "0,32 do HTML mais 15 cm, à frente do lambri");
        }

        [Test]
        public void RevealCamera_StepsBack_AndLooksBelowTheWindow()
        {
            // HTML: cy = 1,05 + 0,36; pos (0,3; 1,56; 5,288) e tgt (−0,5; 0,6; 0), com lerp(−0,12) e −0,1.
            var l = Of("E01", 1.05);
            Assert.AreEqual(0.72, l.Height, 1e-9);
            Assert.AreEqual(0.3 + 0.8 * 0.12, l.RevealCamera.x, 1e-9);
            Assert.AreEqual(1.56 + 0.96 * 0.12 - 0.1, l.RevealCamera.y, 1e-9);
            Assert.AreEqual(5.288 * 1.12, l.RevealCamera.z, 1e-9);
            Assert.AreEqual(0.65, l.RevealTarget.y, 1e-9, "nunca abaixo de 0,6 mais 0,05");
        }

        [Test]
        public void CloseCamera_FramesTheWindow_WithAFloorOf24Degrees()
        {
            var l = Of("E01", 1.05);
            Assert.AreEqual(0.2, l.CloseCamera.x, 1e-9);
            Assert.AreEqual(l.Center.y, l.CloseCamera.y, 1e-9);
            var big = math.max(l.Height, l.Width * 9 / 16);
            Assert.AreEqual(math.max(24, math.degrees(2 * math.atan((big + 1.1) / 8))), l.CloseFieldOfView, 1e-9);
        }
    }
}
