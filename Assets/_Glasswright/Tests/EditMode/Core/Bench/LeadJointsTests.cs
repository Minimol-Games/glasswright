using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D13 · grafo das juntas da rede de chumbo (HTML: v0), contra Tests/Golden/lead-joints.json.</summary>
    public sealed class LeadJointsTests
    {
        private static JObject GoldenWindows => (JObject)Golden.File("lead-joints")["windows"]!;

        private static IEnumerable<string> Windows() => GoldenWindows.Properties().Select(p => p.Name);

        [TestCaseSource(nameof(Windows))]
        public void Build_EveryWindow_MatchesV0(string window)
        {
            var expected = (JObject)GoldenWindows[window]!;
            var nodes = LeadJoints.Build(HtmlWindows.Get(window));
            Assert.AreEqual((int)expected["nodes"]!, nodes.Count, "vértices fundidos");
            var joints = nodes.Where(n => n.IsJoint).SelectMany(n => new[] { n.Position.x, n.Position.y }).ToArray();
            var golden = ((JArray)expected["joints"]!).Select(t => (double)t).ToArray();
            Assert.AreEqual(golden, joints, "juntas com nó de solda");
        }

        [Test]
        public void Build_TwoSquaresSideBySide_JointsOnlyWhereTheyMeetTheSilhouette()
        {
            // Dois quadrados lado a lado dentro de uma silhueta 20×10: os pontos do meio, (10, 0) e (10, 10), tocam
            // duas regiões e a silhueta; os cantos tocam uma região só.
            var left = new[] { new double2(0, 0), new double2(10, 0), new double2(10, 10), new double2(0, 10) };
            var right = new[] { new double2(10, 0), new double2(20, 0), new double2(20, 10), new double2(10, 10) };
            var silhouette = new[] { new double2(0, 0), new double2(20, 0), new double2(20, 10), new double2(0, 10) };
            var glass = new StainedGlass("T", "retangular", 20, 10, silhouette, new[]
            {
                new StainedGlassRegion(left, "#ff0000", "catedral", "fundo"),
                new StainedGlassRegion(right, "#00ff00", "catedral", "fundo"),
            });

            var nodes = LeadJoints.Build(glass);

            Assert.AreEqual(6, nodes.Count, "os vértices repetidos se fundem");
            CollectionAssert.AreEquivalent(new[] { new double2(10, 0), new double2(10, 10) },
                nodes.Where(n => n.IsJoint).Select(n => n.Position));
        }

        [Test]
        public void Build_NearbyVertices_MergeIntoTheFirst()
        {
            // (10, 0) e (10.5, 0.5) ficam a menos de 1,6: o segundo cai no vértice do primeiro.
            var a = new[] { new double2(0, 0), new double2(10, 0), new double2(0, 10) };
            var b = new[] { new double2(10.5, .5), new double2(20, 0), new double2(20, 10) };
            var glass = new StainedGlass("T", "retangular", 20, 10, a, new[]
            {
                new StainedGlassRegion(a, "#ff0000", "catedral", "fundo"),
                new StainedGlassRegion(b, "#00ff00", "catedral", "fundo"),
            });

            var nodes = LeadJoints.Build(glass);

            Assert.AreEqual(5, nodes.Count);
            var shared = nodes.Single(n => n.Regions.Count == 2);
            Assert.AreEqual(new double2(10, 0), shared.Position);
        }
    }
}
