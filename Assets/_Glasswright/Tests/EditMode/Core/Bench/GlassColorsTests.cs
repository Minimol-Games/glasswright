using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D13 · cores do vidro (HTML: V3, D1, X2, Ci), contra Tests/Golden/glass-colors.json.</summary>
    public sealed class GlassColorsTests
    {
        private static JObject GoldenFile => Golden.File("glass-colors");

        private static IEnumerable<string> Windows() => ((JObject)GoldenFile["tints"]!).Properties().Select(p => p.Name);

        [Test]
        public void Mix_GoldenSamples_MatchV3()
        {
            foreach (var m in (JArray)GoldenFile["mixes"]!)
            {
                string a = (string)m[0]!, b = (string)m[1]!, expected = (string)m[3]!;
                var t = (double)m[2]!;
                Assert.AreEqual(expected, GlassColors.Mix(a, b, t), $"V3({a}, {b}, {t})");
            }
        }

        [Test]
        public void Mix_HalfByte_RoundsUpLikeJs()
        {
            // 127,5 sobe para 128 (Math.round do JS), não para o par.
            Assert.AreEqual("#808080", GlassColors.Mix("#000000", "#ffffff", .5));
        }

        [Test]
        public void LightenAndDarken_GoToWhiteAndBlack()
        {
            Assert.AreEqual("#ffffff", GlassColors.Lighten("#123456", 1));
            Assert.AreEqual("#000000", GlassColors.Darken("#123456", 1));
            Assert.AreEqual("#123456", GlassColors.Lighten("#123456", 0));
        }

        [Test]
        public void Parse_ShortHex_ExpandsEachDigit()
        {
            Assert.AreEqual(GlassColors.Parse("#aabbcc"), GlassColors.Parse("#abc"));
        }

        [TestCaseSource(nameof(Windows))]
        public void RegionTint_EveryRegion_MatchesCi(string window)
        {
            var glass = HtmlWindows.Get(window);
            var expected = ((JArray)GoldenFile["tints"]![window]!).Select(t => (string)t!).ToArray();
            Assert.AreEqual(expected.Length, glass.Regions.Count);
            for (var i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], GlassColors.RegionTint(glass, i), $"{window} região {i}");
        }
    }
}
