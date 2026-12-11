using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cutting;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench.Cutting
{
    /// <summary>
    /// D02 · o que a tela da mesa de corte desenha: a cor de cada família (HTML: rep) e o contorno dos moldes que o
    /// cortador risca (HTML: gw10_bordas).
    /// </summary>
    public sealed class CuttingArtTests
    {
        private static double2[] Square(double x, double y, double s) =>
            new[] { new double2(x, y), new double2(x + s, y), new double2(x + s, y + s), new double2(x, y + s) };

        [Test]
        public void Outline_OnePolygon_AllEdges()
        {
            var edges = CuttingArt.Outline(new[] { Square(0, 0, 10) });
            Assert.AreEqual(4, edges.Count);
            Assert.AreEqual(new double2(0, 0), edges[0].From);
            Assert.AreEqual(new double2(10, 0), edges[0].To);
        }

        [Test]
        public void Outline_TwoCells_DropsTheSharedEdges()
        {
            // HTML: a aresta cujo meio fica a menos de 1,3 px de uma aresta de outro polígono da peça é interna.
            var edges = CuttingArt.Outline(new[] { Square(0, 0, 10), Square(10, 0, 10) });
            Assert.AreEqual(6, edges.Count);
            Assert.IsFalse(edges.Any(e => e.From.x == 10 && e.To.x == 10), "a aresta comum não é riscada");
        }

        [Test]
        public void Outline_NearButApart_KeepsBothEdges()
        {
            var edges = CuttingArt.Outline(new[] { Square(0, 0, 10), Square(11.4, 0, 10) });
            Assert.AreEqual(8, edges.Count, "1,4 px de vão não é a mesma aresta");
        }

        [Test]
        public void FamilyColor_IsTheColorWithTheMostArea()
        {
            // HTML: rep[fm], a cor de maior área entre as regiões da família, com a cor original (_cor0).
            var glass = HtmlWindows.Get("V01");
            foreach (var family in glass.Regions.Select(r => ColorFamilies.Of(r.Color)).Distinct())
            {
                var areas = new Dictionary<string, double>();
                foreach (var r in glass.Regions.Where(r => ColorFamilies.Of(r.Color) == family))
                    areas[r.Color] = (areas.TryGetValue(r.Color, out var a) ? a : 0) + Polygons.Area(r.Points);
                Assert.AreEqual(areas.OrderByDescending(p => p.Value).First().Key, CuttingArt.FamilyColor(glass, family),
                    family.ToString());
            }
        }
    }
}
