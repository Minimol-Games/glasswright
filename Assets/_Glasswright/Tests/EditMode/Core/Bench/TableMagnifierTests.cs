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
    /// D08 · a lupa contra a bancada real do HTML (ftq_nomeVidro e o pecaEm da ftq_etiquetaLupa):
    /// Tests/Golden/bench-magnifier.json, gerado por Tools/extract/extract-bench-magnifier.mjs.
    /// </summary>
    public sealed class TableMagnifierTests
    {
        // HTML: f2.vidros (nome em PT) e FTQ_CORES (o nome em PT), para ler a etiqueta do golden.
        private static readonly Dictionary<string, string> Glasses = new Dictionary<string, string>
        {
            { "Catedral", "catedral" }, { "Opalescente", "opalescente" }, { "Martelado", "martelado" },
            { "Pintado", "pintado" }, { "Joia", "joia" }, { "Dupla face", "dupla_face" },
        };

        private static readonly Dictionary<string, ColorFamily> Colors = new Dictionary<string, ColorFamily>
        {
            { "rubi", ColorFamily.Reds }, { "âmbar", ColorFamily.Yellows }, { "verde-garrafa", ColorFamily.Greens },
            { "azul-cobalto", ColorFamily.Blues }, { "violeta", ColorFamily.Purples }, { "opala", ColorFamily.Neutrals },
        };

        // No clássico e no radial as regiões vêm do raster do porte (Docs/desvios.md, D12): o vidro e a cor batem com
        // o HTML em quase todas as peças, não em todas.
        private const double RasterAgreement = .95;

        private static IEnumerable<TestCaseData> Labels() => Cases("Label_");

        private static IEnumerable<TestCaseData> Picks() => Cases("PieceUnder_");

        private static IEnumerable<TestCaseData> Cases(string prefix) =>
            ((JArray)Golden.File("bench-magnifier")["cases"]!).Select(c => new TestCaseData((string)c["name"])
                .SetName(prefix + (string)c["name"]));

        private static JObject Case(string name) =>
            (JObject)((JArray)Golden.File("bench-magnifier")["cases"]!).First(c => (string)c["name"] == name);

        private static BenchTable Table(JObject c)
        {
            var glass = HtmlWindows.Get((string)c["window"]);
            var kind = (string)c["cut"];
            var size = BenchSizeRules.TableSize(kind, (int)c["size"]!, false) ?? 0;
            var cut = CutGenerator.Generate(glass, CutKinds.FromHtmlId(kind), size, HtmlFigures.Set);
            var table = new BenchTable(glass, cut, new TableSetup
            {
                Seed = (uint)c["seed"]!, Rotation = true, Flips = true, ReducedMotion = true,
            });
            table.FinishMotion();
            foreach (var i in c["placed"]!.Select(x => (int)x)) table.PlaceDirect(table.Pieces[i]);
            return table;
        }

        private static bool Raster(JObject c) => (string)c["cut"] == "classico" || (string)c["cut"] == "radial";

        [TestCaseSource(nameof(Labels))]
        public void Label_MatchesHtml(string name)
        {
            var c = Case(name);
            var t = Table(c);
            var labels = (JArray)c["labels"]!["pt-BR"]!;
            int glassOk = 0, colorOk = 0, glassPieces = 0;
            for (var i = 0; i < labels.Count; i++)
            {
                var p = t.Pieces[i];
                if (labels[i].Type == JTokenType.Null)
                {
                    Assert.IsTrue(p.IsLead, $"{name}: peça {i} sem etiqueta");
                    Assert.IsNull(TableMagnifier.GlassOf(p));
                    continue;
                }
                glassPieces++;
                var parts = ((string)labels[i]).Split(new[] { " · " }, System.StringSplitOptions.None);
                if (Glasses[parts[0]] == TableMagnifier.GlassOf(p)) glassOk++;
                if (Colors[parts[1]] == TableMagnifier.FamilyOf(p)) colorOk++;
            }
            if (Raster(c))
            {
                Assert.GreaterOrEqual(glassOk, glassPieces * RasterAgreement, name + ": vidro");
                Assert.GreaterOrEqual(colorOk, glassPieces * RasterAgreement, name + ": cor");
            }
            else
            {
                Assert.AreEqual(glassPieces, glassOk, name + ": vidro");
                Assert.AreEqual(glassPieces, colorOk, name + ": cor");
            }
        }

        [TestCaseSource(nameof(Picks))]
        public void PieceUnder_MatchesHtml(string name)
        {
            var c = Case(name);
            var t = Table(c);
            foreach (JObject pick in (JArray)c["picks"]!)
            {
                var at = new double2((double)pick["x"]!, (double)pick["y"]!);
                var expected = pick["piece"]!.Type == JTokenType.Null ? -1 : (int)pick["piece"]!;
                Assert.AreEqual(expected, TableMagnifier.PieceUnder(t, at)?.Index ?? -1, $"{name}: em {at}");
            }
        }

        [Test]
        public void LabelCenter_ClampsToTheScreen()
        {
            Assert.AreEqual(new double2(960, 660), TableMagnifier.LabelCenter(new double2(960, 500), 100));
            // 100 + 34 = 134 de largura: x preso em 67 + 12 e em 1920 − 67 − 12; y entre 120 e 1040.
            Assert.AreEqual(new double2(79, 120), TableMagnifier.LabelCenter(new double2(0, -100), 100));
            Assert.AreEqual(new double2(1841, 1040), TableMagnifier.LabelCenter(new double2(1920, 1000), 100));
        }
    }
}
