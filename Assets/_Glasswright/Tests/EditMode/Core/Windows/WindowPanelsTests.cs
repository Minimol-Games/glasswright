using Glasswright.Core.Windows;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Windows
{
    /// <summary>C10, C13 · quantos painéis o vitral tem (HTML: Ze.cuts, np = h ≤ 0,62 ? 1 : h ≤ 1,3 ? 2 : 3).</summary>
    public sealed class WindowPanelsTests
    {
        [TestCase(400, 1)] // 0,60 m
        [TestCase(413, 1)] // 0,6195 m
        [TestCase(414, 2)] // 0,621 m
        [TestCase(866, 2)] // 1,299 m
        [TestCase(867, 3)] // 1,3005 m
        [TestCase(1400, 3)]
        public void Count_ByHeightInMeters_SplitsAt062And13(int heightPx, int panels)
        {
            Assert.AreEqual(panels, WindowPanels.Count(heightPx));
        }
    }
}
