using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D13 · camadas de padrão por região (HTML: Ei com C2(índice·7919 + 13)).</summary>
    public sealed class GlassPatternLayersTests
    {
        [TestCase("opalescente", new[] { GlassPattern.OpalescentClouds, GlassPattern.OpalescentStreaks, GlassPattern.SoftLight })]
        [TestCase("martelado", new[] { GlassPattern.Hammered, GlassPattern.SoftLight })]
        [TestCase("pintado", new[] { GlassPattern.PaintedHatch, GlassPattern.SoftLight })]
        [TestCase("joia", new[] { GlassPattern.SoftLight })]
        [TestCase("catedral", new[] { GlassPattern.Cathedral, GlassPattern.SoftLight })]
        [TestCase("dupla_face", new[] { GlassPattern.Cathedral, GlassPattern.SoftLight })]
        public void For_EachGlassType_PaintsTheHtmlLayers(string glass, GlassPattern[] expected)
        {
            CollectionAssert.AreEqual(expected, GlassPatternLayers.For(glass, 0).Select(l => l.Pattern));
        }

        [Test]
        public void For_Opalescent_DrawsTwoOffsetsPerPatternInOrder()
        {
            var rnd = new CutRandom(5 * 7919 + 13);
            var draws = Enumerable.Range(0, 6).Select(_ => rnd.Next() * 200).ToArray();
            var layers = GlassPatternLayers.For("opalescente", 5);
            Assert.AreEqual(new double2(draws[0], draws[1]), layers[0].Offset);
            Assert.AreEqual(new double2(draws[2], draws[3]), layers[1].Offset);
            Assert.AreEqual(new double2(draws[4], draws[5]), layers[2].Offset);
        }

        [Test]
        public void For_Painted_HatchHasNoOffsetAndSoftLightTakesTheFirstDraws()
        {
            var rnd = new CutRandom(3 * 7919 + 13);
            var layers = GlassPatternLayers.For("pintado", 3);
            Assert.AreEqual(double2.zero, layers[0].Offset);
            Assert.AreEqual(new double2(rnd.Next() * 200, rnd.Next() * 200), layers[1].Offset);
        }
    }
}
