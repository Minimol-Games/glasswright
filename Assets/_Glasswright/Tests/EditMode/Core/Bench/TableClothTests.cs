using System;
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
    /// D03 · o pano na mesa (HTML: l0, C7.localUV, c0, ia e o núcleo do E5), contra o golden bench-cloth.json: o pano
    /// entre dois pontos da mesa, em passos de até 8 px, esfrega cada peça suja ao alcance pelo uv dela; a peça que
    /// passa de 95% fica limpa. E o traço (verifica as tocadas a cada ,1 s e ao soltar) e a limpeza rápida (varre em
    /// ,8 s e limpa tudo), que no HTML moram no laço da interface.
    /// </summary>
    public sealed class TableClothTests
    {
        private const double Tolerance = 1e-6;

        private static JArray CasesJson => (JArray)Golden.File("bench-cloth")["cases"]!;

        public static IEnumerable<TestCaseData> Cases() =>
            CasesJson.Select(c => new TestCaseData((string)c["name"]).SetName("Rub_" + (string)c["name"] + "_MatchesHtml"));

        public static IEnumerable<TestCaseData> UvCases() =>
            CasesJson.Select(c => new TestCaseData((string)c["name"]).SetName("LocalUv_" + (string)c["name"] + "_MatchesHtml"));

        private static JObject Case(string name) => (JObject)CasesJson.First(c => (string)c["name"] == name);

        private static BenchTable Table(JObject c)
        {
            var glass = HtmlWindows.Get((string)c["window"]);
            var kind = (string)c["cut"];
            var size = BenchSizeRules.TableSize(kind, (int)c["size"]!, false) ?? 0;
            var cut = CutGenerator.Generate(glass, CutKinds.FromHtmlId(kind), size, HtmlFigures.Set);
            var seed = (uint)c["seed"]!;
            var table = new BenchTable(glass, cut, new TableSetup
            {
                Seed = TableSetup.TableSeedFor(seed),
                PieceSeed = seed,
                DirtyCount = (int)c["dirty"]!,
                Rotation = true,
                Flips = true,
                ReducedMotion = true,
            });
            table.FinishMotion();
            foreach (var i in ((JArray)c["placed"]!).Select(t => (int)t))
            {
                var p = table.Pieces[i];
                p.Placed = true;
                p.Position = p.Target;
            }
            foreach (JObject d in (JArray)c["dirtyPieces"]!)
            {
                var p = table.Pieces[(int)d["index"]!];
                Assert.AreEqual((int)d["rot"]!, p.Rotation, "giro da peça " + p.Index);
                Assert.AreEqual((bool)d["back"], p.Back, "verso da peça " + p.Index);
                if (!(bool)d["placed"])
                {
                    Assert.AreEqual((double)d["x"]!, p.Position.x, Tolerance, "x da peça " + p.Index);
                    Assert.AreEqual((double)d["y"]!, p.Position.y, Tolerance, "y da peça " + p.Index);
                }
            }
            return table;
        }

        [TestCaseSource(nameof(UvCases))]
        public void LocalUv(string name)
        {
            var c = Case(name);
            var table = Table(c);
            var cloth = new TableCloth(table);
            foreach (JArray row in (JArray)c["uv"]!)
            {
                var p = table.Pieces[(int)row[0]!];
                var uv = cloth.LocalUv(p, new double2((double)row[1]!, (double)row[2]!));
                Assert.AreEqual((double)row[3]!, uv.x, Tolerance, $"u da peça {p.Index}");
                Assert.AreEqual((double)row[4]!, uv.y, Tolerance, $"v da peça {p.Index}");
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void Rub(string name)
        {
            var c = Case(name);
            var table = Table(c);
            var cloth = new TableCloth(table) { Radius = (double)c["radius"]! };
            var dirty = ((JArray)c["dirtyPieces"]!).Select(d => table.Pieces[(int)d["index"]!]).ToList();
            var s = 0;
            foreach (JObject stroke in (JArray)c["strokes"]!)
            {
                var points = ((JArray)stroke["points"]!).Select(t => new double2((double)t[0]!, (double)t[1]!)).ToList();
                var steps = (JArray)stroke["steps"]!;
                for (var k = 0; k < points.Count; k++)
                {
                    var at = $"traço {s}, passo {k}";
                    var step = (JObject)steps[k];
                    var touched = cloth.Rub(points[k], k > 0 ? points[k - 1] : (double2?)null);
                    CollectionAssert.AreEqual(((JArray)step["touched"]!).Select(t => (int)t).ToList(),
                        touched.Select(p => p.Index).ToList(), at + ": tocadas");
                    var cleaned = cloth.CleanFinished(touched);
                    CollectionAssert.AreEqual(((JArray)step["cleaned"]!).Select(t => (int)t).ToList(),
                        cleaned.Select(p => p.Index).ToList(), at + ": limpas");
                    var fractions = (JArray)step["clean"]!;
                    for (var i = 0; i < dirty.Count; i++)
                        Assert.AreEqual((double)fractions[i]!, dirty[i].Dirt.CleanFraction(), Tolerance,
                            $"{at}: fração limpa da peça {dirty[i].Index}");
                }
                foreach (JObject e in (JArray)stroke["end"]!)
                {
                    var p = table.Pieces[(int)e["index"]!];
                    CollectionAssert.AreEqual(Convert.FromBase64String((string)e["mask"]), p.Dirt.Dirt.ToArray(),
                        $"traço {s}: sujeira da peça {p.Index} no fim");
                }
                s++;
            }
        }

        private static (BenchTable table, TableCloth cloth, TablePiece piece) Simple()
        {
            var glass = HtmlWindows.Get("V04");
            var table = new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, PieceSeed = 7, DirtyCount = 2, ReducedMotion = true });
            table.FinishMotion();
            return (table, new TableCloth(table), table.Pieces.First(p => p.Dirty));
        }

        [Test]
        public void Clean_RaisesTheEventAndCleansTheMask()
        {
            var (_, cloth, piece) = Simple();
            var events = new List<TablePiece>();
            cloth.PieceCleaned += events.Add;

            cloth.Clean(piece);

            Assert.IsTrue(piece.Dirt.Clean);
            Assert.AreEqual(1, piece.Dirt.CleanFraction());
            CollectionAssert.AreEqual(new[] { piece }, events);
        }

        [Test]
        public void Rub_TakingDirt_RaisesRubbedOnce()
        {
            // D10 · HTML: l2.size && ftxA_usou("pano"), uma vez por passada que tirou sujeira.
            var (_, cloth, piece) = Simple();
            var rubbed = 0;
            cloth.Rubbed += () => rubbed++;
            cloth.Rub(piece.Position, null);
            Assert.AreEqual(1, rubbed);
            cloth.Clean(piece);
            cloth.Rub(piece.Position, null);
            Assert.AreEqual(1, rubbed, "sem sujeira tirada, nada");
        }

        [Test]
        public void Rub_CleanPiece_IsIgnored()
        {
            var (_, cloth, piece) = Simple();
            cloth.Clean(piece);
            Assert.IsEmpty(cloth.Rub(piece.Position, null));
        }

        [Test]
        public void Stroke_ChecksTheTouchedEveryTenthOfASecondAndOnRelease()
        {
            // HTML: K.t += dt, K.t > ,1 && (K.t = 0, ia(K.tocadas)); ao soltar, ia(K.tocadas).
            var (_, cloth, piece) = Simple();
            var cleaned = new List<TablePiece>();
            cloth.PieceCleaned += cleaned.Add;
            cloth.BeginStroke(piece.Position);
            Assert.IsTrue(cloth.Stroking);
            var target = piece.Position;
            var b = piece.Dirt.Box;
            var half = math.max(b.z, b.w) * cloth.Table.BoardScale * .5;
            var n = 0;
            while (piece.Dirt.CleanFraction() < .95 && n++ < 2000)
            {
                var t = n / 40.0;
                cloth.MoveStroke(target + new double2(math.sin(t * 7) * half, math.cos(t * 3) * half));
            }
            Assert.Less(n, 2000, "o pano não limpou a peça");
            Assert.IsEmpty(cleaned, "só limpa na verificação");

            cloth.Update(.1);
            Assert.IsEmpty(cleaned, "a verificação vem depois de passar de ,1 s");
            cloth.Update(.01);
            CollectionAssert.AreEqual(new[] { piece }, cleaned);
            Assert.IsTrue(piece.Dirt.Clean);

            cloth.EndStroke();
            Assert.IsFalse(cloth.Stroking);
        }

        [Test]
        public void EndStroke_CleansWhatPassedTheThreshold()
        {
            var (_, cloth, piece) = Simple();
            cloth.BeginStroke(piece.Position);
            piece.Dirt.Sweep(1);
            Assert.IsFalse(piece.Dirt.Clean);
            cloth.EndStroke();
            Assert.IsTrue(piece.Dirt.Clean);
        }

        [Test]
        public void QuickClean_SweepsInEightTenthsThenCleansEveryDirtyPiece()
        {
            // HTML: q7 e o laço: _2.t += dt, F = o2(_2.t / ,8), varrer(F) em cada suja; F >= 1 → E5 em todas.
            var (table, cloth, _) = Simple();
            var dirty = table.Pieces.Where(p => p.Dirty).ToList();
            Assert.AreEqual(2, dirty.Count);
            Assert.IsTrue(cloth.StartQuickClean());
            Assert.IsTrue(cloth.QuickCleaning);

            cloth.Update(.4);
            foreach (var p in dirty)
            {
                Assert.IsFalse(p.Dirt.Clean);
                // Metade: as 16 primeiras colunas (floor(,5 · 33)) varridas.
                for (var row = 0; row < DirtMask.Side; row++)
                    for (var col = 0; col < 16; col++)
                        Assert.AreEqual(0, p.Dirt.Dirt[row * DirtMask.Side + col]);
            }

            cloth.Update(.4);
            Assert.IsTrue(dirty.All(p => p.Dirt.Clean));
            Assert.IsFalse(cloth.QuickCleaning);
            Assert.IsFalse(cloth.StartQuickClean(), "nada mais para limpar");
        }

        [Test]
        public void Update_AdvancesTheDryingOfEveryMask()
        {
            var (_, cloth, piece) = Simple();
            cloth.Rub(piece.Position, null);
            Assert.IsTrue(piece.Dirt.Active);
            for (var i = 0; i < 40; i++) cloth.Update(.1);
            Assert.IsFalse(piece.Dirt.Active);
            Assert.IsTrue(piece.Dirt.Wet.All(w => w == 0));
        }

        [Test]
        public void Clean_LightsThePieceAndUpdateFadesItAtOnePointSixPerSecond()
        {
            // HTML: E5, limpaBrilho = 1; no laço, limpaBrilho = max(0, limpaBrilho − dt · 1,6).
            var (_, cloth, piece) = Simple();
            Assert.AreEqual(0, piece.CleanGlow);
            cloth.Clean(piece);
            Assert.AreEqual(1, piece.CleanGlow);
            cloth.Update(.25);
            Assert.AreEqual(.6, piece.CleanGlow, 1e-12);
            cloth.Update(.5);
            Assert.AreEqual(0, piece.CleanGlow);
        }

        [Test]
        public void QuickClean_LightsEveryPieceInTheFrameItEnds()
        {
            var (table, cloth, _) = Simple();
            cloth.StartQuickClean();
            cloth.Update(.8);
            Assert.IsTrue(table.Pieces.Where(p => p.Dirty).All(p => p.CleanGlow == 1));
        }

        [Test]
        public void Radius_DefaultsToTheHtmlCloth()
        {
            // HTML: c0, 40 com o Pano macio, senão 26.
            Assert.AreEqual(26, TableCloth.DefaultRadius);
            Assert.AreEqual(40, TableCloth.SoftClothRadius);
            Assert.AreEqual(26, new TableCloth(Simple().table).Radius);
        }
    }
}
