using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D04 · blocos da mesa: peças vizinhas soltas na posição certa grudam, andam, giram e encaixam juntas (HTML:
    /// ftq_unirAoSoltar, ftq_girarBloco, ftq_encaixarBloco, ftq_cascata, ftq_desfazerBloco), contra o golden
    /// bench-clusters.json, passo a passo.
    /// </summary>
    public sealed class BenchTableClusterTests
    {
        public static IEnumerable<TestCaseData> Cases() =>
            ((JArray)Golden.File("bench-clusters")["cases"]!).Select(c => new TestCaseData((string)c["name"])
                .SetName("Clusters_" + (string)c["name"] + "_MatchesHtml"));

        private static JObject Case(string name) =>
            (JObject)((JArray)Golden.File("bench-clusters")["cases"]!).First(c => (string)c["name"] == name);

        private static BenchTable Table(JObject c, bool clusters = true)
        {
            var glass = HtmlWindows.Get((string)c["window"]);
            var kind = (string)c["cut"];
            var size = BenchSizeRules.TableSize(kind, (int)c["size"]!, false) ?? 0;
            var cut = CutGenerator.Generate(glass, CutKinds.FromHtmlId(kind), size, HtmlFigures.Set);
            var table = new BenchTable(glass, cut, new TableSetup
            {
                Seed = (uint)c["seed"]!, Rotation = true, Flips = true, ReducedMotion = (bool)c["reduced"]!,
                Clusters = clusters,
            });
            table.FinishMotion();
            return table;
        }

        private static void Apply(BenchTable table, JObject step)
        {
            // HTML: o extrator termina as animações antes de cada passo; o porte já move por corte.
            table.FinishMotion();
            var p = table.Pieces[(int)step["i"]!];
            switch ((string)step["op"])
            {
                case "at":
                    table.MoveTo(p, new double2((double)step["x"]!, (double)step["y"]!));
                    break;
                case "rot":
                    while (p.Rotation != (int)step["to"]!) table.Rotate(p);
                    break;
                case "flip":
                    if (p.Back != (bool)step["back"]!) table.Flip(p);
                    break;
                case "drop":
                    table.Grab(p, p.Position);
                    table.Drop();
                    break;
                case "rotate":
                    table.Rotate(p);
                    break;
                case "break":
                    table.BreakCluster(p);
                    break;
                default:
                    Assert.Fail("passo desconhecido: " + step["op"]);
                    break;
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void Clusters(string name)
        {
            var c = Case(name);
            var table = Table(c);
            var n = 0;
            foreach (JObject step in (JArray)c["steps"]!)
            {
                Apply(table, step);
                var where = $"passo {n++} ({step["op"]} {step["i"]})";
                var expected = (JArray)step["pieces"]!;
                for (var k = 0; k < expected.Count; k++)
                {
                    var e = (JArray)expected[k];
                    var p = table.Pieces[k];
                    var at = $"{where}, peça {k}";
                    Assert.AreEqual((double)e[0]!, p.Position.x, 1e-5, at + ": x");
                    Assert.AreEqual((double)e[1]!, p.Position.y, 1e-5, at + ": y");
                    Assert.AreEqual((int)e[2]!, p.Rotation, at + ": giro");
                    Assert.AreEqual((int)e[3]! == 1, p.Back, at + ": virada");
                    Assert.AreEqual((int)e[4]! == 1, p.Placed, at + ": encaixada");
                    Assert.AreEqual((int)e[5]!, p.Cluster ?? -1, at + ": bloco");
                    Assert.AreEqual((int)e[6]!, p.Z, at + ": ordem");
                    if (e[7].Type == JTokenType.Null) Assert.IsNull(p.Move, at + ": movimento");
                    else
                    {
                        var m = (JArray)e[7];
                        Assert.IsNotNull(p.Move, at + ": movimento");
                        Assert.AreEqual((double)m[0]!, p.Move!.Value.To.x, 1e-5, at + ": movimento x");
                        Assert.AreEqual((double)m[1]!, p.Move.Value.To.y, 1e-5, at + ": movimento y");
                        Assert.AreEqual((double)m[2]!, p.Move.Value.Duration, 1e-9, at + ": duração");
                        Assert.AreEqual((double)m[3]!, p.Move.Value.Delay, 1e-9, at + ": atraso");
                    }

                    if (e[8].Type == JTokenType.Null) Assert.IsNull(p.Settle, at + ": assentar");
                    else
                    {
                        Assert.IsNotNull(p.Settle, at + ": assentar");
                        Assert.AreEqual((double)e[8]!, p.Settle!.Value.Delay, 1e-9, at + ": atraso do assentar");
                    }
                }
            }
        }

        [Test]
        public void Drop_ClustersOff_NeverJoins()
        {
            // HTML: ftq_blocosLigados, a opção mesa.blocos vem desligada.
            var c = Case("v04-junta-gira-encaixa");
            var table = Table(c, false);
            foreach (JObject step in (JArray)c["steps"]!)
            {
                if ((string)step["op"] == "break") continue;
                Apply(table, step);
                Assert.IsTrue(table.Pieces.All(p => p.Cluster == null));
            }
        }

        /// <summary>A mesa do caso depois dos passos até o primeiro bloco de três peças.</summary>
        private static (BenchTable table, TablePiece a, TablePiece b) Joined()
        {
            var c = Case("v04-junta-gira-encaixa");
            var table = Table(c);
            var steps = (JArray)c["steps"]!;
            for (var k = 0; k < 4; k++) Apply(table, (JObject)steps[k]);
            var a = table.Pieces[(int)steps[6]["i"]!];
            var b = table.Pieces[(int)steps[0]["i"]!];
            Assert.IsNotNull(a.Cluster);
            Assert.AreEqual(a.Cluster, b.Cluster);
            return (table, a, b);
        }

        [Test]
        public void Drag_PieceOfCluster_CarriesTheWholeCluster()
        {
            // HTML: Q7 com ftq_expandirBloco; o pointermove leva cada peça com o seu deslocamento.
            var (table, a, b) = Joined();
            var members = table.Members(a);
            var before = members.Select(m => m.Position - a.Position).ToList();
            table.Grab(a, a.Position);
            Assert.AreEqual(members.Count, table.HeldPieces.Count);
            Assert.AreSame(a, table.HeldPieces[0]);
            Assert.IsTrue(members.All(m => m.Held));
            table.Drag(a.Position + new double2(80, -40), new TableCamera());
            for (var k = 0; k < members.Count; k++)
                Assert.AreEqual(0, math.distance(before[k], members[k].Position - a.Position), 1e-9);
        }

        [Test]
        public void Rotate_HeldCluster_TurnsAroundThePieceAndKeepsFollowing()
        {
            // HTML: ftq_girarBloco gira as posições e os deslocamentos da mão em volta da peça pega.
            var (table, a, b) = Joined();
            var d = b.Position - a.Position;
            table.Grab(a, a.Position);
            table.Rotate(a);
            Assert.AreEqual(0, math.distance(new double2(-d.y, d.x), b.Position - a.Position), 1e-9);
            var camera = new TableCamera();
            var to = camera.ScreenToWorld(new double2(900, 500));
            table.Drag(to, camera);
            Assert.AreEqual(0, math.distance(to, a.Position), 1e-9);
            Assert.AreEqual(0, math.distance(new double2(-d.y, d.x), b.Position - a.Position), 1e-9);
            Assert.AreEqual(a.Rotation, b.Rotation);
        }

        [Test]
        public void BreakCluster_LonePiece_ReturnsFalse()
        {
            var table = Table(Case("v04-desfaz"));
            Assert.IsFalse(table.BreakCluster(table.Pieces[0]));
            Assert.IsFalse(table.BreakCluster(null));
        }
    }
}
