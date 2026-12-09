using System;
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
    /// D03 · a máscara de sujeira das peças (HTML: e0, gwCargaMascara, gwVN, h9), contra o golden bench-dirt.json: o
    /// dentro da peça pela caixa com folga, a carga inicial com o sorteio C2(Q1(id) ^ semente), e o roteiro de
    /// esfregar, secar (atualizar), varrer e limpar tudo, comparando a grade inteira depois de cada passo.
    /// </summary>
    public sealed class DirtMaskTests
    {
        private const double Tolerance = 1e-6;

        private static JArray CasesJson => (JArray)Golden.File("bench-dirt")["cases"]!;

        public static IEnumerable<TestCaseData> Cases() =>
            CasesJson.Select(c => new TestCaseData((string)c["name"]).SetName("Load_" + (string)c["name"] + "_MatchesHtml"));

        public static IEnumerable<TestCaseData> Scripts() =>
            CasesJson.SelectMany(c => ((JArray)c["scripts"]!).Select((s, k) =>
                new TestCaseData((string)c["name"], k).SetName($"Script_{(string)c["name"]}_{k}_MatchesHtml")));

        private static JObject Case(string name) => (JObject)CasesJson.First(c => (string)c["name"] == name);

        private static BenchTable Table(JObject c)
        {
            var glass = HtmlWindows.Get((string)c["window"]);
            var kind = (string)c["cut"];
            var size = BenchSizeRules.TableSize(kind, (int)c["size"]!, false) ?? 0;
            var cut = CutGenerator.Generate(glass, CutKinds.FromHtmlId(kind), size, HtmlFigures.Set);
            var seed = (uint)c["seed"]!;
            return new BenchTable(glass, cut, new TableSetup
            {
                Seed = TableSetup.TableSeedFor(seed),
                PieceSeed = seed,
                DirtyCount = (int)c["dirty"]!,
                DirtKind = DirtKinds.FromHtmlId((string)c["kind"]),
                ReducedMotion = true,
            });
        }

        private static bool[] Inside(string hex)
        {
            var cells = new bool[DirtMask.Cells];
            for (var i = 0; i < hex.Length; i++)
            {
                var d = Convert.ToInt32(hex[i].ToString(), 16);
                for (var b = 0; b < 4; b++) cells[i * 4 + b] = (d & (8 >> b)) != 0;
            }
            return cells;
        }

        private static void AssertGrid(JObject expected, DirtMask d, string at)
        {
            var mask = Convert.FromBase64String((string)expected["mask"]);
            for (var i = 0; i < DirtMask.Cells; i++)
                if (mask[i] != d.Dirt[i]) Assert.AreEqual(mask[i], d.Dirt[i], $"{at}: sujeira da célula {i}");
            // A carga inicial não traz úmido nem brilho: os dois começam zerados.
            AssertSparse((JArray)expected["wet"] ?? new JArray(), d.Wet, at + ": úmido");
            AssertSparse((JArray)expected["live"] ?? new JArray(), d.Live, at + ": brilho");
        }

        private static void AssertSparse(JArray expected, IReadOnlyList<float> actual, string at)
        {
            var map = expected.ToDictionary(t => (int)t[0]!, t => (float)(double)t[1]!);
            for (var i = 0; i < DirtMask.Cells; i++)
            {
                map.TryGetValue(i, out var v);
                if (v != actual[i]) Assert.AreEqual(v, actual[i], $"{at} da célula {i}");
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void Load(string name)
        {
            var c = Case(name);
            var table = Table(c);
            var pieces = (JArray)c["pieces"]!;
            CollectionAssert.AreEqual(pieces.Select(p => (int)p["index"]!).ToList(),
                table.Pieces.Where(p => p.Dirty).Select(p => p.Index).ToList(), "sujas");
            foreach (JObject e in pieces)
            {
                var p = table.Pieces[(int)e["index"]!];
                var at = "peça " + p.Index;
                Assert.AreEqual((string)e["id"], p.Shape.Id, at + " id");
                var d = p.Dirt;
                Assert.IsNotNull(d, at + " sem máscara");
                Assert.AreEqual(DirtKinds.FromHtmlId((string)c["kind"]), d.Kind, at + " tipo");
                CollectionAssert.AreEqual(Inside((string)e["inside"]), d.Inside, at + " dentro");
                Assert.AreEqual((int)e["inCount"]!, d.InsideCount, at + " células dentro");
                AssertGrid(e, d, at);
                Assert.AreEqual((double)e["clean"]!, d.CleanFraction(), Tolerance, at + " fração limpa");
                Assert.IsFalse(d.Clean, at + " limpa");
                Assert.IsFalse(d.Active, at + " ativa");
            }
            Assert.IsTrue(table.Pieces.Where(p => !p.Dirty).All(p => p.Dirt == null), "as limpas não têm máscara");
        }

        [TestCaseSource(nameof(Scripts))]
        public void Script(string name, int k)
        {
            var c = Case(name);
            var table = Table(c);
            var script = (JObject)c["scripts"]![k]!;
            var piece = table.Pieces[(int)script["piece"]!];
            var d = new DirtMask(piece.Dirt.Inside, DirtMask.SeedFor(piece.Shape.Id, (uint)c["seed"]!), piece.Dirt.Kind);
            var n = 0;
            foreach (JObject step in (JArray)script["steps"]!)
            {
                var op = (string)step["op"];
                var a = ((JArray)step["args"]!).Select(t => (double)t).ToArray();
                var at = $"passo {n++} ({op})";
                bool? ret = null;
                switch (op)
                {
                    case "esfregar":
                        ret = d.Rub(a[0], a[1], a[2], a[3], a.Length > 4 ? a[4] : 0, a.Length > 5 ? a[5] : 0,
                            a.Length > 6 ? a[6] : .2);
                        break;
                    case "atualizar": d.Update(a[0]); break;
                    case "varrer": d.Sweep(a[0]); break;
                    case "limparTudo": d.CleanAll(); break;
                    case "zigue": Assert.AreEqual((int)a[0], Zigzag(d), at + " passadas"); break;
                    default: Assert.Fail("operação " + op); break;
                }
                if (step["ret"]!.Type != JTokenType.Null) Assert.AreEqual((bool)step["ret"], ret, at + " retorno");
                Assert.AreEqual((bool)step["active"], d.Active, at + " ativa");
                Assert.AreEqual((bool)step["cleanFlag"], d.Clean, at + " limpa");
                Assert.AreEqual((double)step["clean"]!, d.CleanFraction(), Tolerance, at + " fração limpa");
                AssertGrid(step, d, at);
                // D03 · HTML: paraTexto é o base64 das 1024 células; deTexto numa máscara nova as devolve e marca
                // limpa com ,999.
                Assert.AreEqual((string)step["mask"], d.ToText(), at + " texto");
                var back = new DirtMask(piece.Dirt.Inside, DirtMask.SeedFor(piece.Shape.Id, (uint)c["seed"]!),
                    piece.Dirt.Kind);
                back.FromText(d.ToText());
                CollectionAssert.AreEqual(d.Dirt, back.Dirt, at + " máscara do texto");
                Assert.AreEqual((bool)step["textClean"], back.Clean, at + " limpa pelo texto");
            }
        }

        // O mesmo zigue-zague do extrator: passos de ,08 com raio ,12 até ,95 limpo (no máximo 400 passadas).
        private static int Zigzag(DirtMask d)
        {
            int n = 0, dir = 1;
            double u = .06, v = .06, pu = u, pv = v;
            while (d.CleanFraction() < .95 && n < 400)
            {
                d.Rub(u, v, .12, .12, (u - pu) * 100, (v - pv) * 100);
                pu = u;
                pv = v;
                n++;
                u += .08 * dir;
                if (u > .94 || u < .06)
                {
                    dir = -dir;
                    u = Math.Min(.94, Math.Max(.06, u));
                    v += .08;
                    if (v > .94) v = .06;
                }
            }
            return n;
        }

        [Test]
        public void ForRoom_MatchesTheHtmlMap()
        {
            var g = Golden.File("bench-dirt");
            foreach (var room in (JObject)g["rooms"]!)
                Assert.AreEqual(DirtKinds.FromHtmlId((string)room.Value), DirtKinds.ForRoom(room.Key), room.Key);
            var fallback = DirtKinds.FromHtmlId((string)g["fallback"]);
            Assert.AreEqual(fallback, DirtKinds.ForRoom("cozinha"));
            Assert.AreEqual(fallback, DirtKinds.ForRoom(null));
        }

        [Test]
        public void HtmlId_RoundTrips()
        {
            foreach (DirtKind k in Enum.GetValues(typeof(DirtKind)))
                Assert.AreEqual(k, DirtKinds.FromHtmlId(DirtKinds.HtmlId(k)));
        }

        [Test]
        public void Constructor_NoCellInside_TreatsTheWholeGridAsInside()
        {
            // HTML: h9, r === 0 && o.fill(1).
            var d = new DirtMask(new bool[DirtMask.Cells], 1, DirtKind.Dust);
            Assert.AreEqual(DirtMask.Cells, d.InsideCount);
            Assert.IsTrue(d.Inside.All(x => x));
        }

        [Test]
        public void Constructor_Clean_StartsWithoutDirt()
        {
            var d = new DirtMask(Enumerable.Repeat(true, DirtMask.Cells).ToArray(), 1, DirtKind.Wax, clean: true);
            Assert.IsTrue(d.Clean);
            Assert.AreEqual(1, d.CleanFraction());
        }

        [Test]
        public void Version_ChangesWhenTheGridChanges()
        {
            var d = new DirtMask(Enumerable.Repeat(true, DirtMask.Cells).ToArray(), 5, DirtKind.Dust);
            var v0 = d.Version;
            Assert.IsFalse(d.Rub(-1, -1, .1, .1));
            Assert.AreEqual(v0, d.Version, "esfregar fora não muda");
            Assert.IsTrue(d.Rub(.5, .5, .2, .2));
            Assert.Greater(d.Version, v0);
        }
    
        [Test]
        public void FromText_Invalid_KeepsTheMask()
        {
            // HTML: deTexto, try/catch em volta do atob.
            var d = new DirtMask(Enumerable.Repeat(true, DirtMask.Cells).ToArray(), 5, DirtKind.Dust);
            var before = d.Dirt.ToArray();
            var v0 = d.Version;
            d.FromText("não é base64!");
            CollectionAssert.AreEqual(before, d.Dirt);
            Assert.AreEqual(v0, d.Version);
            Assert.IsFalse(d.Clean);
        }

        [Test]
        public void FromText_Shorter_CopiesTheCellsItHas()
        {
            // HTML: deTexto, for (t < S2·S2 && t < o.length) m[t] = o.charCodeAt(t).
            var d = new DirtMask(Enumerable.Repeat(true, DirtMask.Cells).ToArray(), 5, DirtKind.Dust);
            var before = d.Dirt.ToArray();
            d.FromText(Convert.ToBase64String(new byte[] { 0, 0, 0 }));
            Assert.AreEqual(0, d.Dirt[0] + d.Dirt[1] + d.Dirt[2]);
            CollectionAssert.AreEqual(before.Skip(3), d.Dirt.Skip(3));
        }
    }
}
