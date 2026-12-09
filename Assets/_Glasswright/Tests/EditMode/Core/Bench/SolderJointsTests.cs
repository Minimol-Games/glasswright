using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D06 · as juntas que o ferro fecha (HTML: _gwInit da solda, com o v0), contra o golden bench-solder.json: a
    /// solda real do HTML sobre a mesa real, em 12 mesas dos quatro cortes, com a solda curta.
    /// </summary>
    public sealed class SolderJointsTests
    {
        private const double Tolerance = 1e-6;

        private static JArray Tables => (JArray)Golden.File("bench-solder")["joints"]!;

        public static IEnumerable<TestCaseData> Cases() =>
            Tables.Select(c => new TestCaseData((string)c["name"]).SetName("Plan_" + (string)c["name"] + "_MatchesHtml"));

        private static void AssertJoints(JArray expected, IReadOnlyList<SolderJoint> actual, string what)
        {
            Assert.AreEqual(expected.Count, actual.Count, what);
            for (var i = 0; i < expected.Count; i++)
            {
                var e = expected[i];
                Assert.AreEqual((double)e[0]!, actual[i].Position.x, Tolerance, $"{what} {i} x");
                Assert.AreEqual((double)e[1]!, actual[i].Position.y, Tolerance, $"{what} {i} y");
                Assert.AreEqual((int)e[2]!, actual[i].Regions, $"{what} {i} regiões");
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void Plan(string name)
        {
            var c = (JObject)Tables.First(t => (string)t["name"] == name);
            var glass = HtmlWindows.Get((string)c["window"]);

            var plan = SolderJoints.Plan(glass, (int)c["pieces"]!, (bool)c["short"]!);

            Assert.AreEqual((double)c["radius"]!, plan.Radius, Tolerance, "raio");
            AssertJoints((JArray)c["keys"]!, plan.Keys, "chave");
            AssertJoints((JArray)c["rest"]!, plan.Rest, "resto");
            Assert.IsTrue(plan.Keys.All(j => j.IsKey) && plan.Rest.All(j => !j.IsKey), "chave marcada");
        }

        [TestCase(1, 5)]
        [TestCase(8, 5)]
        [TestCase(10, 7)]
        [TestCase(20, 13)]
        [TestCase(31, 20)]
        [TestCase(1000, 20)]
        public void KeyCount_ByPieces_ClampedFrom5To20(int pieces, int expected)
        {
            // HTML: N = clamp(round(peças · ,65), 5, 20); 10 · ,65 = 6,5 sobe para 7, como o Math.round.
            Assert.AreEqual(expected, SolderJoints.KeyCount(pieces, false));
        }

        [Test]
        public void KeyCount_ShortSolder_Always5()
        {
            // HTML: N = _gwCurto ? 5 : …
            Assert.AreEqual(5, SolderJoints.KeyCount(400, true));
        }
    }
}
