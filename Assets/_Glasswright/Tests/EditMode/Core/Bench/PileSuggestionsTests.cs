using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D08 · as sugestões de montes ("Sugerir montes…" e "Arrumar a mesa") contra a bancada real do HTML (o0, qc, z7,
    /// W9, aplicarSugestoes, novoMonte, renomear, devolverTodas): Tests/Golden/bench-suggestions.json, gerado por
    /// Tools/extract/extract-bench-suggestions.mjs.
    /// </summary>
    public sealed class PileSuggestionsTests
    {
        private static IEnumerable<TestCaseData> Cases() =>
            ((JArray)Golden.File("bench-suggestions")["cases"]!).Select(c => new TestCaseData((string)c["name"])
                .SetName("Suggestions_" + (string)c["name"]));

        private static JObject Case(string name) =>
            (JObject)((JArray)Golden.File("bench-suggestions")["cases"]!).First(c => (string)c["name"] == name);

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
            return table;
        }

        private static TableCamera Camera()
        {
            var c = new TableCamera();
            c.Restore(1, 0, 0);
            return c;
        }

        [TestCaseSource(nameof(Cases))]
        public void Suggestions_MatchHtml(string name)
        {
            var c = Case(name);
            var t = Table(c);
            // A cor de cada peça como o HTML a vê (l6): no clássico e no radial as regiões vêm do raster, que já tem a
            // sua conferência (CutTraitsTests e Colors_AgreeWithHtml); aqui vale a regra.
            var colors = (JArray)c["colors"]!;
            t.ColorOverride = p => colors[p.Index].Type == JTokenType.Null ? ((string, string, bool)?)null
                : ((string)colors[p.Index][0], (string)colors[p.Index][1], (bool)colors[p.Index][2]!);
            foreach (var i in c["placed"]!.Select(x => (int)x)) t.PlaceDirect(t.Pieces[i]);
            PileSuggestions s = null;
            var k = 0;
            foreach (JObject step in (JArray)c["steps"]!)
            {
                var at = $"{name} passo {k++} ({step["op"]})";
                switch ((string)step["op"])
                {
                    case "groups":
                        s = PileSuggestions.For(t, (bool)step["cor"]!, (bool)step["forma"]!);
                        CollectionAssert.AreEqual(Ints(step["candidates"]), s.Candidates.Select(p => p.Index),
                            at + ": candidatas");
                        Assert.AreEqual(step["aviso"]!.Type != JTokenType.Null, s.GlassLater, at + ": aviso");
                        var groups = (JArray)step["groups"]!;
                        Assert.AreEqual(groups.Select(g => Base((JObject)g["base"]!).ToString()).ToList(),
                            s.Groups.Select(g => g.Base.ToString()).ToList(), at + ": grupos");
                        for (var i = 0; i < groups.Count; i++)
                        {
                            var g = groups[i];
                            var e = s.Groups[i];
                            Assert.AreEqual((bool)g["marked"]!, e.Marked, $"{at}: marcado {i}");
                            Assert.AreEqual((string)g["color"], e.Swatch, $"{at}: cor {i}");
                            Assert.AreEqual((string)g["section"] == "cor" ? PileSuggestionSection.Color
                                : PileSuggestionSection.Shape, e.Section, $"{at}: seção {i}");
                            Assert.AreEqual((int)g["pattern"]!, e.Pattern, $"{at}: desenho {i}");
                            CollectionAssert.AreEqual(Ints(g["matches"]),
                                s.Candidates.Where(e.Fits).Select(p => p.Index), $"{at}: peças do grupo {i}");
                        }
                        Parts(s, step, at);
                        break;
                    case "mark":
                        var m = s!.Groups[(int)step["group"]!];
                        m.Marked = !m.Marked;
                        Assert.AreEqual((bool)step["marked"]!, m.Marked, at);
                        Parts(s, step, at);
                        break;
                    case "apply":
                        Assert.AreEqual((int)step["applied"]!, t.Piles.ApplySuggestions(s!), at + ": guardadas");
                        Piles(t, step, at);
                        break;
                    case "user":
                        t.Piles.Create(Ints(step["pieces"]).Select(i => t.Pieces[i]).ToList());
                        Piles(t, step, at);
                        break;
                    case "rename":
                        t.Piles.Rename(t.Piles.Find((string)step["pile"]), (string)step["name"]);
                        Piles(t, step, at);
                        break;
                    case "returnAll":
                        Assert.AreEqual((int)step["returned"]!, t.Piles.ReturnAll(Camera()), at);
                        Piles(t, step, at);
                        break;
                }
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void Colors_AgreeWithHtml(string name)
        {
            // HTML: l6. Os cortes de regiões inteiras batem sempre; no clássico e no radial a fração das regiões vem
            // do raster (95% das peças a ±,02, CutTraitsTests), e uma peça perto do limite muda de cor ou de "duas
            // cores".
            var c = Case(name);
            var t = Table(c);
            var colors = (JArray)c["colors"]!;
            int ok = 0, n = 0;
            foreach (var p in t.Pieces)
            {
                if (p.IsLead) continue;
                n++;
                var e = colors[p.Index];
                if ((string)e[0] == p.Shape.Color && (string)e[1] == p.Shape.Tag && (bool)e[2]! == p.Shape.Mixed) ok++;
            }
            var exact = (string)c["cut"] == "chumbo" || (string)c["cut"] == "estrutura";
            if (exact) Assert.AreEqual(n, ok, name);
            else Assert.GreaterOrEqual((double)ok / n, .95, $"{name}: {ok} de {n}");
        }

        [Test]
        public void Tidy_UsesColorGroupsOnly_AndReusesAutoPiles()
        {
            var c = Case("v04-classico-48");
            var t = Table(c);
            var (pieces, piles) = t.Piles.Tidy();
            Assert.Greater(pieces, 0);
            Assert.AreEqual(piles, t.Piles.All.Count);
            Assert.IsTrue(t.Piles.All.All(p => p.Auto));
            CollectionAssert.DoesNotContain(t.Piles.All.Select(p => p.Base.Kind).ToList(), PileBaseKind.Border,
                "o arrumar não separa pela forma");
            var before = t.Piles.All.Select(p => p.Id).ToList();
            var (again, _) = t.Piles.Tidy();
            Assert.AreEqual(pieces, again, "as peças dos automáticos voltam a ser sugeridas");
            CollectionAssert.AreEqual(before, t.Piles.All.Select(p => p.Id), "e vão para os mesmos montes");
        }

        [Test]
        public void ApplySuggestions_NothingLoose_ReturnsZero()
        {
            var t = Table(Case("v04-classico-48"));
            var user = t.Piles.Create(t.Pieces.Where(p => !p.Placed).ToList());
            var s = PileSuggestions.For(t, true, true);
            Assert.IsEmpty(s.Candidates, "as do monte do jogador ficam como estão");
            Assert.IsEmpty(s.Groups);
            Assert.AreEqual(0, t.Piles.ApplySuggestions(s));
            Assert.AreEqual(new[] { user }, t.Piles.All);
        }

        private static void Parts(PileSuggestions s, JObject step, string at)
        {
            var assigned = (JArray)step["assigned"]!;
            var preview = (JArray)step["preview"]!;
            for (var i = 0; i < s.Groups.Count; i++)
            {
                CollectionAssert.AreEqual(Ints(assigned[i]), s.Assigned(s.Groups[i]).Select(p => p.Index),
                    $"{at}: partilha {i}");
                CollectionAssert.AreEqual(Ints(preview[i]), s.Preview(s.Groups[i]).Select(p => p.Index),
                    $"{at}: prévia {i}");
            }
        }

        private static void Piles(BenchTable t, JObject step, string at)
        {
            var piles = (JArray)step["piles"]!;
            Assert.AreEqual(piles.Select(p => (string)p["id"]).ToList(), t.Piles.All.Select(p => p.Id).ToList(),
                at + ": montes");
            for (var i = 0; i < piles.Count; i++)
            {
                var e = piles[i];
                var a = t.Piles.All[i];
                Assert.AreEqual(Base((JObject)e["base"]!), a.Base, $"{at}: base {a.Id}");
                Assert.AreEqual((string)e["color"], a.Swatch, $"{at}: cor {a.Id}");
                Assert.AreEqual((bool)e["auto"]!, a.Auto, $"{at}: auto {a.Id}");
                Assert.AreEqual((int)e["pattern"]!, a.Pattern, $"{at}: desenho {a.Id}");
                CollectionAssert.AreEqual(Ints(e["pieces"]), t.Piles.PiecesIn(a).Select(p => p.Index),
                    $"{at}: peças {a.Id}");
            }
        }

        private static IEnumerable<int> Ints(JToken t) => t!.Select(x => (int)x);

        // HTML: as bases ({k, n, cor, tag, f, mod, comCor}).
        private static PileBase Base(JObject b)
        {
            var kind = (string)b["k"] switch
            {
                "n" => PileBaseKind.Number,
                "canto" => PileBaseKind.Corner,
                "borda" => PileBaseKind.Border,
                "chumbo" => PileBaseKind.Lead,
                "cor" => PileBaseKind.Color,
                "anel" => PileBaseKind.Ring,
                "abas" => PileBaseKind.Tabs,
                "tam" => PileBaseKind.Size,
                "detalhe" => PileBaseKind.Detail,
                "figura" => PileBaseKind.Figure,
                "mista" => PileBaseKind.Mixed,
                "vidros" => PileBaseKind.Glass,
                "fundo" => PileBaseKind.Background,
                "moldura" => PileBaseKind.Frame,
                "tag" => PileBaseKind.Tag,
                var k => throw new System.ArgumentException("base desconhecida: " + k),
            };
            var mod = (string)b["mod"];
            return new PileBase(kind, (int?)b["n"] ?? 0, (string)b["cor"], (string)b["tag"], (string)b["f"],
                mod == "claros" ? PileShade.Light : mod == "escuros" ? PileShade.Dark : PileShade.None,
                (bool?)b["comCor"] ?? false);
        }
    }
}
