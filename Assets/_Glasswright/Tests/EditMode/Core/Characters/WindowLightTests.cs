using System.Linq;
using Glasswright.Core.Characters;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Characters
{
    /// <summary>F01 · a cor do vitral aos pés do cliente (HTML: GWBinst.cor).</summary>
    public sealed class WindowLightTests
    {
        [Test]
        public void Dominant_WeighsEachPixelByItsSaturation()
        {
            // Pesos 1 e 0,4: (255 + 200 × 0,4) / 1,4 = 239,3; 120 × 0,4 / 1,4 = 34,3; 98 × 0,4 / 1,4 = 28.
            var c = WindowLight.Dominant(new[] { new int3(255, 0, 0), new int3(200, 120, 98) });
            Assert.AreEqual(new int3(239, 34, 28), c);
        }

        [Test]
        public void Dominant_IgnoresDarkAndGreyPixels()
        {
            var c = WindowLight.Dominant(new[] { new int3(0, 60, 0), new int3(200, 200, 200), new int3(0, 0, 255) });
            Assert.AreEqual(new int3(0, 0, 255), c);
        }

        [Test]
        public void Dominant_AlmostNoColour_IsNull() =>
            Assert.IsNull(WindowLight.Dominant(Enumerable.Repeat(new int3(128, 128, 127), 100).ToArray()));

        [TestCase(0, 0)]
        [TestCase(0.9, 0.5)]
        [TestCase(1.8, 1)]
        [TestCase(3.6, 0)]
        public void Breath_FillsHalfwayAndEmpties(double seconds, double breath) =>
            Assert.AreEqual(breath, BreathCycle.At(seconds), 1e-9);
    }
}
