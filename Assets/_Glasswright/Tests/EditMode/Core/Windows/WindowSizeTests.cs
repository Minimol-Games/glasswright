using Glasswright.Core.Tests.Support;
using Glasswright.Core.Windows;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Windows
{
    /// <summary>A medida do vão (HTML: NV.cm, NV.geo, NV.redondo, NV.arcoNome, NV.dimTxt). C01, C09.</summary>
    public sealed class WindowSizeTests
    {
        [TestCase("V01", 90, 72, false, ArchKind.None)]
        [TestCase("V02", 78, 99, false, ArchKind.Round)]
        [TestCase("V04", 63, 117, false, ArchKind.Round)]
        [TestCase("V05", 57, 123, false, ArchKind.Pointed)]
        [TestCase("V06", 114, 57, false, ArchKind.None)]
        [TestCase("V09", 90, 90, true, ArchKind.None)]
        [TestCase("V10", 108, 108, true, ArchKind.None)]
        [TestCase("B02", 105, 78, false, ArchKind.Segmental)]
        public void Of_TheDemoWindows_AsTheHtmlWritesThem(string id, int w, int h, bool round, ArchKind arch)
        {
            var s = WindowSize.Of(HtmlContent.Instance.StainedGlassShape(id));
            Assert.AreEqual(w, s.Width);
            Assert.AreEqual(h, s.Height);
            Assert.AreEqual(round, s.Round);
            Assert.AreEqual(arch, s.Arch);
        }

        [Test]
        public void FromSilhouette_SpringIsTheTopOfTheLeftEdge_OnlyForArches()
        {
            var sil = new[] { (0.0, 660.0), (0.0, 260.0), (260.0, 0.0), (520.0, 260.0), (520.0, 660.0) };
            Assert.AreEqual(260, WindowShape.FromSilhouette(520, 660, "arco", sil).SpringY);
            Assert.AreEqual(0, WindowShape.FromSilhouette(520, 660, "retangular", sil).SpringY);
        }

        [Test]
        public void Of_FlightJustUnderHalfTheWidth_IsStillARoundArch()
        {
            // HTML: f >= w/2 - 2,5 → arco pleno. w = 78; ys = 240 → f = 36 ≥ 36,5? não; ys = 245 → f = 37 ≥ 36,5.
            Assert.AreEqual(ArchKind.Segmental, WindowSize.Of(new WindowShape(520, 660, "arco", 240)).Arch);
            Assert.AreEqual(ArchKind.Round, WindowSize.Of(new WindowShape(520, 660, "arco", 245)).Arch);
        }
    }
}
