using System.Collections.Generic;
using System.IO;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Support
{
    /// <summary>
    /// Lê os dourados dos cortes: Tests/Golden/cuts/&lt;corte&gt;/&lt;vitral&gt;.json, gerados por
    /// Tools/extract/extract-cuts.mjs. Cada arquivo tem { source, window, cut, cases: [{ size, info, pecas, … }] }.
    /// </summary>
    public static class GoldenCuts
    {
        private const string Dir = "Assets/_Glasswright/Tests/Golden/cuts";

        /// <summary>Os polígonos saem arredondados a 0,1 (Ra/Y1); a tolerância só absorve a leitura do JSON.</summary>
        private const double Tolerance = 1e-6;

        /// <summary>
        /// Confere a geometria de uma peça com a do golden: polígonos, célula, abas, bordas retas, figura e anel.
        /// Campo ausente no golden (o HTML não o define naquele corte) tem de ser null na peça.
        /// </summary>
        public static void AssertPiece(JObject e, CutPiece p, int i)
        {
            Assert.AreEqual((int?)e["celula"], p.Cell, $"peça {i}: célula");
            Assert.AreEqual((int?)e["abas"], p.Tabs, $"peça {i}: abas");
            Assert.AreEqual((int?)e["retos"], p.StraightEdges, $"peça {i}: bordas retas");
            Assert.AreEqual((string)e["figura"], p.Figure, $"peça {i}: figura");
            Assert.AreEqual((int?)e["anel"], p.Ring, $"peça {i}: anel");

            var polys = (JArray)e["polys"]!;
            Assert.AreEqual(polys.Count, p.Polygons.Count, $"peça {i}: polígonos");
            for (var k = 0; k < polys.Count; k++)
            {
                var flat = polys[k].Select(v => (double)v).ToArray();
                var pts = p.Polygons[k];
                Assert.AreEqual(flat.Length / 2, pts.Length, $"peça {i}: pontos do polígono {k}");
                for (var j = 0; j < pts.Length; j++)
                {
                    Assert.AreEqual(flat[2 * j], pts[j].x, Tolerance, $"peça {i}: x do ponto {j}");
                    Assert.AreEqual(flat[2 * j + 1], pts[j].y, Tolerance, $"peça {i}: y do ponto {j}");
                }
            }
        }

        /// <summary>Um caso por vitral × tamanho do corte, prontos para [TestCaseSource].</summary>
        public static IEnumerable<GoldenCutCase> Cases(string cut) =>
            Directory.GetFiles(Path.Combine(Dir, cut), "*.json").OrderBy(f => f, System.StringComparer.Ordinal)
                .SelectMany(f =>
                {
                    var root = JObject.Parse(File.ReadAllText(f));
                    var window = (string)root["window"];
                    return ((JArray)root["cases"]!).Select(c => new GoldenCutCase(cut, window, (int)c["size"]!, (JObject)c));
                });
    }

    /// <summary>Um caso dourado de corte. ToString vira o nome do teste no Test Runner.</summary>
    public sealed class GoldenCutCase
    {
        public GoldenCutCase(string cut, string window, int size, JObject data)
        {
            Cut = cut;
            Window = window;
            Size = size;
            Data = data;
        }

        public string Cut { get; }
        public string Window { get; }
        public int Size { get; }
        public JObject Data { get; }

        public override string ToString() => $"{Cut} {Window} {Size}";
    }
}
