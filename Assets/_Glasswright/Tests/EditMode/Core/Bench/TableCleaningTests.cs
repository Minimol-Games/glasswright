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
    /// D03 · a etapa de preparar e o pano no ponteiro (HTML: ts, rs, v6, y6, L2, o pointerdown/ha/A6 do canvas com
    /// K, limpandoClique e q7), contra o golden bench-cloth-input.json: a tela real da bancada do HTML dirigida por
    /// eventos de ponteiro e quadros de 1/60 s. Cada passo do golden é repetido aqui e o estado conferido.
    /// </summary>
    public sealed class TableCleaningTests
    {
        private const double Tolerance = 1e-6;
        private const double FractionTolerance = .01;

        private static JObject GoldenFile => Golden.File("bench-cloth-input");

        public static IEnumerable<TestCaseData> Cases() =>
            ((JArray)GoldenFile["cases"]!).Select(c =>
                new TestCaseData((string)c["name"]).SetName("Steps_" + (string)c["name"] + "_MatchHtml"));

        private static JObject Case(string name) =>
            (JObject)((JArray)GoldenFile["cases"]!).First(c => (string)c["name"] == name);

        private static double2 Point(JToken t) => new double2((double)t[0]!, (double)t[1]!);

        private static List<List<int2>> GridMasks(JObject assemble) =>
            ((JArray)assemble["gridMasks"]!).Select(m =>
            {
                var flat = ((JArray)m).Select(v => (int)v).ToArray();
                var cells = new List<int2>(flat.Length / 2);
                for (var k = 0; k < flat.Length; k += 2) cells.Add(new int2(flat[k], flat[k + 1]));
                return cells;
            }).ToList();

        private static BenchTable Table(JObject c)
        {
            var glass = HtmlWindows.Get((string)c["window"]);
            var kind = (string)c["cut"];
            var size = BenchSizeRules.TableSize(kind, (int?)c["size"] ?? 0, false) ?? 0;
            var cut = CutGenerator.Generate(glass, CutKinds.FromHtmlId(kind), size, HtmlFigures.Set);
            var assemble = (JObject)c["assemble"]!;
            var flags = (JObject)assemble["flags"]!;
            var table = new BenchTable(glass, cut, new TableSetup
            {
                Seed = (uint)c["tableSeed"]!,
                PieceSeed = (uint)c["seed"]!,
                DirtyCount = (int)c["dirty"]!,
                DirtKind = DirtKinds.FromHtmlId((string)c["kind"]),
                Rotation = true,
                Flips = true,
                ReducedMotion = true,
                Objective = (bool)flags["objective"]!,
                Saucer = (bool)flags["saucer"]!,
                Reserve = (bool)flags["reserve"]!,
                ReferenceWindow = (string)flags["ref"] == "janela" && !(bool)flags["refMin"]!,
                // HTML: as células do canvas (_mascara) que o _layout do y6 leu; ver BenchTableTests.
                GridMasks = GridMasks(assemble),
            });
            table.FinishMotion();
            Assert.AreEqual((double)assemble["homeZoom"]!, table.HomeZoom, Tolerance, "zCasa");
            var zones = TableScatter.WorldZones(table.HomeZoom, table.Setup, false, false);
            var expected = (JArray)assemble["zones"]!;
            Assert.AreEqual(expected.Count, zones.Count, "zonas");
            for (var i = 0; i < zones.Count; i++)
                for (var k = 0; k < 4; k++)
                    Assert.AreEqual((double)expected[i][k]!, zones[i].Rect[k], 1e-9, "zona " + i);
            // As soltas no lugar, no giro e na face em que o y6 as achou: o espalhar inicial tem testes próprios.
            var pieces = (JArray)assemble["pieces"]!;
            for (var i = 0; i < pieces.Count; i++)
            {
                var g = (JObject)pieces[i];
                var p = table.Pieces[i];
                Assert.AreEqual((bool)g["placed"], p.Placed, "encaixe da peça " + i);
                if (p.Placed) continue;
                p.Rotation = (int)g["rot"]!;
                p.Back = (bool)g["back"];
                if (!p.Dirty) p.Position = new double2((double)g["x"]!, (double)g["y"]!);
            }
            return table;
        }

        [TestCaseSource(nameof(Cases))]
        public void Steps_MatchHtml(string name)
        {
            var c = Case(name);
            var options = (JObject)c["options"]!;
            var table = Table(c);
            var cloth = new TableCloth(table);
            var cleaning = new TableCleaning(table, cloth,
                quick: (string)options["oficio.limpeza"] == "rapida",
                clickGestures: (string)options["acesso.gestos_clique"] == "ligado");
            var camera = new TableCamera();
            var dt = (double)GoldenFile["dt"]!;
            var k = 0;
            foreach (JObject step in (JArray)c["steps"]!)
            {
                var where = name + " passo " + k++ + " (" + (string)step["op"] + ")";
                switch ((string)step["op"])
                {
                    case "abrir":
                        cleaning.Open(camera);
                        break;
                    case "tick":
                        for (var n = 0; n < (int)step["n"]!; n++) cleaning.Update(dt, camera);
                        break;
                    case "down":
                    {
                        var w = Point(step["w"]);
                        // HTML: sem o pano, o aperto pega a peça (pecaEm, e no montar gw103_pecaPerto).
                        if (cleaning.Press(w, Point(step["s"])) == ClothPress.None)
                        {
                            var p = cleaning.Stage == BenchStage.Assemble ? table.PieceNear(w, 1) : table.PieceAt(w);
                            if (p != null) table.Grab(p, w);
                        }
                        break;
                    }
                    case "move":
                        if (!cleaning.Move(Point(step["w"]), Point(step["s"])) && table.Held != null)
                            table.Drag(Point(step["w"]), camera);
                        break;
                    case "up":
                        if (!cleaning.Release() && table.Held != null) table.Drop();
                        break;
                    case "montarJa":
                        cleaning.Assemble(camera);
                        break;
                    case "pano":
                        Assert.IsTrue(cleaning.ToggleCloth(), where);
                        break;
                    case "casaLimpa":
                        cleaning.SkipCleaning();
                        break;
                    case "colocarTudo":
                        foreach (var p in table.Pieces.Where(p => !p.Placed).ToList()) table.PlaceDirect(p);
                        break;
                    default:
                        Assert.Fail("passo desconhecido " + where);
                        break;
                }
                if (step["snap"] is JObject snap) Check(snap, table, cloth, cleaning, where);
            }
        }

        private static void Check(JObject snap, BenchTable table, TableCloth cloth, TableCleaning cleaning, string where)
        {
            var stage = (string)snap["stage"] == "preparar" ? BenchStage.Prepare : BenchStage.Assemble;
            Assert.AreEqual(stage, cleaning.Stage, "etapa, " + where);
            Assert.AreEqual((bool)snap["cloth"], cleaning.ClothOn, "pano ligado, " + where);
            var stroke = snap["stroke"] as JObject;
            Assert.AreEqual(stroke != null, cleaning.Stroking, "traço, " + where);
            if (stroke != null) Assert.AreEqual((bool)stroke["quick"], cleaning.QuickStroke, "varrida, " + where);
            Assert.AreEqual((bool)snap["sweep"], cloth.QuickCleaning, "limpeza rápida, " + where);
            var auto = snap["auto"];
            if (auto == null || auto.Type == JTokenType.Null) Assert.IsNull(cleaning.AutoAssembleIn, "montar sozinho, " + where);
            else Assert.AreEqual((double)auto, cleaning.AutoAssembleIn ?? double.NaN, Tolerance, "montar sozinho, " + where);
            var held = snap["held"];
            Assert.AreEqual(held.Type == JTokenType.Null ? -1 : (int)held, table.Held?.Index ?? -1, "na mão, " + where);
            CollectionAssert.AreEqual(((JArray)snap["hidden"]!).Select(t => (int)t),
                table.Pieces.Where(p => p.Hidden).Select(p => p.Index), "ocultas, " + where);
            foreach (JObject g in (JArray)snap["pieces"]!)
            {
                var p = table.Pieces[(int)g["index"]!];
                var at = where + ", peça " + p.Index;
                Assert.AreEqual((bool)g["tray"], p.InCleaningTray, "bandeja, " + at);
                Assert.AreEqual((bool)g["hidden"], p.Hidden, "oculta, " + at);
                Assert.AreEqual((bool)g["clean"], p.Dirt.Clean, "limpa, " + at);
                Assert.AreEqual((double)g["fraction"]!, p.Dirt.Clean ? 1 : p.Dirt.CleanFraction(), FractionTolerance,
                    "fração limpa, " + at);
                Assert.AreEqual((double)g["x"]!, p.Position.x, Tolerance, "x, " + at);
                Assert.AreEqual((double)g["y"]!, p.Position.y, Tolerance, "y, " + at);
                Assert.AreEqual((double)g["scale"]!, p.ScaleTarget, Tolerance, "escala, " + at);
                var click = g["click"];
                if (click.Type == JTokenType.Null) Assert.IsNull(p.ClickCleaning, "clique, " + at);
                else Assert.AreEqual((double)click, p.ClickCleaning ?? double.NaN, Tolerance, "clique, " + at);
                Assert.AreEqual((double)g["glow"]!, p.CleanGlow, Tolerance, "brilho, " + at);
                Assert.AreEqual((bool)g["placed"], p.Placed, "encaixada, " + at);
                var fade = g["fade"];
                if (fade.Type == JTokenType.Null) Assert.IsNull(p.DirtFade, "sumir da sujeira, " + at);
                else Assert.AreEqual((double)fade, p.DirtFade ?? double.NaN, Tolerance, "sumir da sujeira, " + at);
            }
        }

        [Test]
        public void Press_OnCleanPieceInItsSlot_ShowsHintAndDoesNotGrab()
        {
            var c = Case("e02-traco");
            var table = Table(c);
            var cloth = new TableCloth(table);
            var cleaning = new TableCleaning(table, cloth);
            cleaning.Open(new TableCamera());
            var piece = table.Pieces.First(p => p.InCleaningTray);
            cloth.Clean(piece);
            Assert.IsTrue(piece.InCleaningTray, "a limpa continua da bandeja até montar");
            TablePiece hinted = null;
            cleaning.CleanHint += p => hinted = p;
            var screen = new double2(piece.Position.x, piece.Position.y);
            Assert.AreEqual(ClothPress.Hint, cleaning.Press(piece.Position, screen));
            Assert.AreSame(piece, hinted);
        }

        [Test]
        public void ToggleCloth_InPrepareOrWithoutDirt_StaysOff()
        {
            var c = Case("e07-montar-ja");
            var table = Table(c);
            var cleaning = new TableCleaning(table, new TableCloth(table));
            cleaning.Open(new TableCamera());
            Assert.IsFalse(cleaning.ToggleCloth(), "no preparar o pano não liga");
            cleaning.Assemble(new TableCamera());
            Assert.IsTrue(cleaning.ToggleCloth());
            Assert.IsTrue(cleaning.ClothOn);
            foreach (var p in table.Pieces) p.Dirt?.CleanAll();
            cleaning.ToggleCloth();
            Assert.IsFalse(cleaning.ClothOn);
            cleaning.ToggleCloth();
            Assert.IsFalse(cleaning.ClothOn, "sem suja, o pano fica desligado (HTML: L2)");
        }

        [Test]
        public void Complete_TurnsTheClothOff()
        {
            // D05 · HTML: ns, na última peça: B = false, com peças ainda sujas.
            var c = Case("e07-montar-ja");
            var table = Table(c);
            var cleaning = new TableCleaning(table, new TableCloth(table));
            cleaning.Open(new TableCamera());
            cleaning.Assemble(new TableCamera());
            Assert.IsTrue(cleaning.ToggleCloth());
            Assert.IsTrue(cleaning.ClothOn);
            foreach (var p in table.Pieces.Where(p => !p.Placed).ToList()) table.PlaceDirect(p);
            Assert.IsTrue(table.Complete);
            Assert.IsFalse(cleaning.ClothOn);
        }
    
        [Test]
        public void Prepare_WithDirt_ShowsTheTrayAndCleanAllOnlyWhenQuick()
        {
            // HTML: ts: os rótulos da bandeja e das limpas só com sujas; o "Limpar tudo" só com I7 (rápida ou Pano
            // macio).
            var c = Case("e07-montar-ja");
            var table = Table(c);
            var slow = new TableCleaning(table, new TableCloth(table));
            slow.Open(new TableCamera());
            Assert.AreEqual(BenchStage.Prepare, slow.Stage);
            Assert.IsTrue(slow.HasTray);
            Assert.IsFalse(slow.ShowsCleanAll);
            Assert.IsFalse(slow.CleanAll(), "sem a limpeza rápida não há o limpar tudo");

            table = Table(c);
            var quick = new TableCleaning(table, new TableCloth(table), quick: true);
            quick.Open(new TableCamera());
            Assert.IsTrue(quick.ShowsCleanAll);
            quick.Assemble(new TableCamera());
            Assert.IsFalse(quick.HasTray, "no montar a bandeja sai");
            Assert.IsFalse(quick.ShowsCleanAll);
        }

        [Test]
        public void CleanAll_Quick_SweepsEveryDirtyPieceInPointEightSeconds()
        {
            // HTML: q7: _2 = as sujas à vista; o laço varre todas em ,8 s e cada uma passa por E5.
            var c = Case("e07-montar-ja");
            var table = Table(c);
            var cloth = new TableCloth(table);
            var cleaning = new TableCleaning(table, cloth, quick: true);
            cleaning.Open(new TableCamera());
            Assert.IsTrue(cleaning.AnyDirty);
            Assert.IsTrue(cleaning.CleanAll());
            for (var t = 0; t < 60; t++) cleaning.Update(1 / 60.0, new TableCamera());
            Assert.IsFalse(cleaning.AnyDirty, "tudo limpo depois de ,8 s");
            Assert.IsFalse(cleaning.CleanAll(), "sem suja, nada a varrer");
        }

        [Test]
        public void BeginSolder_FromAssembleWithTheCloth_TurnsItOffAndFocusesTheBoard()
        {
            // D06 · HTML: ca, S = "soldar" e v.focarTabuleiro(); o pano é do montar (L2).
            var table = Table(Case("e07-montar-ja"));
            var cleaning = new TableCleaning(table, new TableCloth(table));
            cleaning.Open(new TableCamera());
            cleaning.Assemble(new TableCamera());
            Assume.That(cleaning.ToggleCloth(), "o pano liga no montar");
            var camera = new TableCamera();
            camera.Restore(2, 100, 50);
            BenchStage? changed = null;
            cleaning.StageChanged += s => changed = s;
            cleaning.BeginSolder(camera);
            Assert.AreEqual(BenchStage.Solder, cleaning.Stage);
            Assert.AreEqual(BenchStage.Solder, changed);
            Assert.IsFalse(cleaning.ClothOn);
            Assert.IsFalse(cleaning.ToggleCloth(), "na solda o pano não liga");
            Assert.AreEqual(1, camera.TargetZoom, 1e-12);
            Assert.AreEqual(0, camera.TargetX, 1e-12);
            Assert.AreEqual(0, camera.TargetY, 1e-12);
        }

        [Test]
        public void BeginPolish_AfterSolder_KeepsTheCameraAndTheClothOff()
        {
            // D07 · HTML: aoFim da solda chama ftq_polir; a fase "polir" acende e a câmera fica no tabuleiro.
            var table = Table(Case("e07-montar-ja"));
            var cleaning = new TableCleaning(table, new TableCloth(table));
            cleaning.Open(new TableCamera());
            cleaning.Assemble(new TableCamera());
            cleaning.BeginSolder(new TableCamera());
            BenchStage? changed = null;
            cleaning.StageChanged += s => changed = s;
            cleaning.BeginPolish();
            Assert.AreEqual(BenchStage.Polish, cleaning.Stage);
            Assert.AreEqual(BenchStage.Polish, changed);
            Assert.IsFalse(cleaning.ToggleCloth(), "o pano das peças não liga no polir");
        }

        [Test]
        public void AdvanceScales_WithoutReducedMotion_ApproachesTheTargetAtNinePerSecond()
        {
            // HTML: atualizar, escalaVis += (escalaAlvo − escalaVis) · min(1, dt · 9); a ,005 do alvo, chega.
            var table = Table(Case("e07-montar-ja"));
            table.Setup.ReducedMotion = false;
            var p = table.Pieces[0];
            p.ScaleTarget = 3;
            table.AdvanceScales(.05);
            Assert.AreEqual(1.9, p.Scale, 1e-12);
            table.AdvanceScales(.1);
            Assert.AreEqual(1.9 + 1.1 * .9, p.Scale, 1e-12);
            table.AdvanceScales(.107);
            Assert.AreEqual(3, p.Scale, "a menos de ,005 do alvo, chega");
        }
    }
}
