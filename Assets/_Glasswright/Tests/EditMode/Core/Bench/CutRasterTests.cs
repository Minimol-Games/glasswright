using Glasswright.Core.Bench.Cuts;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D12 · rasterizador que imita o canvas do HTML (qa): rótulos de pixel inteiro e alfa.</summary>
    public sealed class CutRasterTests
    {
        private static readonly double2[] Square =
        {
            new double2(10.5, 10.5), new double2(20.5, 10.5), new double2(20.5, 20.5), new double2(10.5, 20.5),
        };

        [Test]
        public void Labels_SquareOnHalfPixels_FillsInteriorAndLeavesEdgesOut()
        {
            var raster = new CutRaster(32, 32, 1);
            var label = raster.Labels(new[] { new[] { Square } });
            // Deslocado 2 px: o quadrado vai de 12,5 a 22,5. Miolo de 13 a 21 cheio; beira pela metade fica de fora.
            Assert.AreEqual(1, label[15 * 32 + 15]);
            Assert.AreEqual(1, label[13 * 32 + 13]);
            Assert.AreEqual(1, label[21 * 32 + 21]);
            Assert.AreEqual(0, label[12 * 32 + 15], "beira de cima, meio pixel");
            Assert.AreEqual(0, label[15 * 32 + 22], "beira da direita, meio pixel");
            Assert.AreEqual(0, label[5 * 32 + 5], "fora");
        }

        [Test]
        public void Labels_LaterShapeOverEarlier_WinsWhereItCoversFully()
        {
            var raster = new CutRaster(32, 32, 1);
            var big = new[] { new double2(0, 0), new double2(28, 0), new double2(28, 28), new double2(0, 28) };
            var label = raster.Labels(new[] { new[] { big }, new[] { Square } });
            Assert.AreEqual(2, label[15 * 32 + 15]);
            Assert.AreEqual(1, label[5 * 32 + 5]);
            Assert.AreEqual(0, label[12 * 32 + 15], "mistura das duas cores na beira");
        }

        [Test]
        public void Alpha_StrokeAndFill_CoverTheirArea()
        {
            var raster = new CutRaster(32, 32, 1);
            var stroke = new PaintStroke(4, new[] { new double2(2, 25), new double2(26, 25) });
            var alpha = raster.Alpha(new[] { Square }, new[] { stroke });
            Assert.AreEqual(255, alpha[15 * 32 + 15], "preenchido");
            Assert.Greater(alpha[27 * 32 + 15], 100, "no traço (espessura 6)");
            Assert.AreEqual(0, alpha[5 * 32 + 5], "fora");
        }
    }
}
