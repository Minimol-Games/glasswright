using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D10 · a mão-guia do montar contra a bancada real do HTML (new M7: _escolher, atualizar, pegou e o desenhar):
    /// Tests/Golden/bench-guide-hand.json, gerado por Tools/extract/extract-bench-guide-hand.mjs.
    /// </summary>
    public sealed class TableGuideHandTests
    {
        private const double Tolerance = 1e-9;

        private static IEnumerable<TestCaseData> Cases() =>
            ((JArray)Golden.File("bench-guide-hand")["cases"]!).Select(c => new TestCaseData((string)c["name"])
                .SetName("GuideHand_" + (string)c["name"]));

        private static JObject Case(string name) =>
            (JObject)((JArray)Golden.File("bench-guide-hand")["cases"]!).First(c => (string)c["name"] == name);

        private static (BenchTable table, StainedGlass glass, BenchCut cut) Table(JObject c)
        {
            var glass = HtmlWindows.Get((string)c["window"]);
            var kind = (string)c["cut"];
            var size = BenchSizeRules.TableSize(kind, (int)c["size"]!, false) ?? 0;
            var cut = CutGenerator.Generate(glass, CutKinds.FromHtmlId(kind), size, HtmlFigures.Set);
            var table = new BenchTable(glass, cut, new TableSetup
            {
                Seed = (uint)c["seed"]!, PieceSeed = 7, Rotation = true, Flips = true, ReducedMotion = false,
            });
            table.FinishMotion();
            return (table, glass, cut);
        }

        private static void Snap(BenchTable t, TablePiece p, bool expected, string at)
        {
            p.Position = p.Target;
            p.Rotation = 0;
            p.Back = false;
            Assert.AreEqual(expected, t.TrySnap(p), at + ": encaixe");
            t.FinishMotion();
        }

        [TestCaseSource(nameof(Cases))]
        public void GuideHand_MatchesHtml(string name)
        {
            var c = Case(name);
            var (t, glass, cut) = Table(c);
            foreach (var i in ((JArray)c["placed"]!).Select(j => (int)j)) Snap(t, t.Pieces[i], true, name);
            var tray = ((JArray)c["tray"]!).Select(j => t.Pieces[(int)j]).ToList();
            if (tray.Count > 0) t.Piles.Create(tray);

            TableGuideHand hand = null;
            var k = 0;
            foreach (JObject step in (JArray)c["steps"]!)
            {
                var at = $"{name} passo {k++} ({step["op"]})";
                var reduced = false;
                switch ((string)step["op"])
                {
                    case "new":
                        hand = new TableGuideHand(t);
                        Pieces((JArray)c["pieces"]!, t, at);
                        break;
                    case "advance":
                        hand!.Advance((double)step["dt"]!);
                        break;
                    case "reduced":
                        reduced = true;
                        hand!.Advance((double)step["dt"]!);
                        break;
                    case "moved":
                        hand!.Moved();
                        break;
                    case "snap":
                        Snap(t, t.Pieces[(int)step["piece"]!], (bool)step["snapped"]!, at);
                        break;
                    case "grab":
                        hand!.Grabbed();
                        break;
                }
                var h = (JObject)step["hand"]!;
                Assert.AreEqual(h["piece"]!.Type == JTokenType.Null ? -1 : (int)h["piece"]!, hand!.Piece?.Index ?? -1,
                    at + ": peça");
                Assert.AreEqual((double)h["idle"]!, hand.Idle, Tolerance, at + ": parado");
                Assert.AreEqual((bool)h["active"]!, hand.Active, at + ": acesa");
                Assert.AreEqual((double)h["t"]!, hand.Time, Tolerance, at + ": tempo");
                Assert.AreEqual((bool)h["ended"]!, hand.Ended, at + ": encerrada");
                Draw((JArray)step["draw"]!, t, glass, cut, hand, reduced, at);
            }
        }

        // O que o desenhar grava: o anel 1 do radial (fill), a peça acesa (translate, drawImage) e a mão
        // (translate, scale, fill com sombra, stroke).
        private static void Draw(JArray draw, BenchTable t, StainedGlass glass, BenchCut cut, TableGuideHand hand,
            bool reduced, string at)
        {
            var frame = hand.Frame(reduced);
            if (draw.Count == 0)
            {
                Assert.IsFalse(frame.Visible, at + ": sem desenho");
                return;
            }
            Assert.IsTrue(frame.Visible, at + ": desenho");
            var calls = draw.Cast<JObject>().ToList();

            var ring = calls.FirstOrDefault(d => (string)d["path"] == "ring1");
            if (ring == null) Assert.AreEqual(0, frame.RingAlpha, at + ": sem anel 1");
            else
            {
                Assert.AreEqual(1, (double)ring["alpha"]!, at + ": alfa do canvas no anel");
                Assert.Greater(frame.RingAlpha, 0, at + ": anel 1");
                // HTML: rgba(255,214,120,${.22 · c}); o alfa vai como número (o JS escreve o double mais curto).
                var ringFill = (string)ring["fill"]!;
                var comma = ringFill.LastIndexOf(',');
                Assert.AreEqual("rgba(255,214,120", ringFill.Substring(0, comma), at + ": cor do anel 1");
                var rc = TableGuideHand.RingColor;
                Assert.AreEqual((255, 214, 120), ((int)rc.R, (int)rc.G, (int)rc.B), at + ": cor do anel 1");
                Assert.AreEqual(double.Parse(ringFill.Substring(comma + 1).TrimEnd(')'),
                    System.Globalization.CultureInfo.InvariantCulture), frame.RingAlpha, Tolerance, at + ": alfa do anel 1");
            }

            var image = calls.First(d => (string)d["call"] == "drawImage");
            var ghostAt = calls[calls.IndexOf(image) - 1];
            Assert.AreEqual("translate", (string)ghostAt["call"], at + ": translate da peça");
            Assert.AreEqual((int)image["piece"]!, hand.Piece.Index, at + ": peça desenhada");
            AssertPoint(ghostAt["args"]!, frame.GhostCenter, at + ": centro da peça");
            Assert.AreEqual((double)image["alpha"]!, frame.GhostAlpha, Tolerance, at + ": alfa da peça");
            var ghost = TableGuideHand.Ghost(frame, hand.Piece, Sprite(glass, cut, hand.Piece), Center(cut, hand.Piece),
                t.BoardScale);
            Assert.AreEqual(LooseArt.Lit, ghost.Art, at + ": arte acesa");
            Assert.AreEqual(0, ghost.Angle, at + ": sem giro");
            Assert.IsFalse(ghost.Mirrored, at + ": sem verso");
            Assert.AreEqual(frame.GhostAlpha, ghost.Alpha, Tolerance, at + ": alfa do passo");
            var args = (JArray)image["args"]!;
            Assert.AreEqual((double)args[0], ghost.Rect.x, 1e-6, at + ": caixa x");
            Assert.AreEqual((double)args[1], ghost.Rect.y, 1e-6, at + ": caixa y");
            Assert.AreEqual((double)args[2], ghost.Rect.z, 1e-6, at + ": caixa largura");
            Assert.AreEqual((double)args[3], ghost.Rect.w, 1e-6, at + ": caixa altura");

            var fill = calls.Last(d => (string)d["call"] == "fill" && (string)d["path"] == "hand");
            var stroke = calls.Last(d => (string)d["call"] == "stroke");
            var handAt = calls.Last(d => (string)d["call"] == "translate");
            var scale = calls.Last(d => (string)d["call"] == "scale");
            AssertPoint(handAt["args"]!, frame.HandOrigin, at + ": lugar da mão");
            Assert.AreEqual((double)scale["args"]![0]!, TableGuideHand.HandScale, Tolerance, at + ": escala da mão");
            Assert.AreEqual((double)fill["alpha"]!, frame.HandAlpha, Tolerance, at + ": alfa da mão");
            Assert.AreEqual((double)stroke["alpha"]!, frame.HandAlpha, Tolerance, at + ": alfa do contorno");
            Assert.AreEqual((string)fill["fill"], "rgba(255,248,236,.9)", at + ": cor da mão (golden)");
            Assert.AreEqual(Css(TableGuideHand.HandFill), "rgba(255,248,236,0.9)", at + ": cor da mão");
            Assert.AreEqual(Css(TableGuideHand.HandStroke), "rgba(40,30,24,0.55)", at + ": cor do contorno");
            Assert.AreEqual((string)stroke["stroke"], "rgba(40,30,24,.55)", at + ": contorno (golden)");
            Assert.AreEqual((double)stroke["width"]!, TableGuideHand.HandLineWidth, Tolerance, at + ": largura");
            Assert.AreEqual((string)fill["shadow"], "rgba(0,0,0,.35)", at + ": sombra (golden)");
            Assert.AreEqual(Css(TableGuideHand.HandShadow), "rgba(0,0,0,0.35)", at + ": sombra");
            Assert.AreEqual((double)fill["blur"]!, TableGuideHand.HandShadowBlur, Tolerance, at + ": desfoque");
            Assert.AreEqual((double)fill["offsetY"]!, TableGuideHand.HandShadowOffsetY, Tolerance, at + ": sombra y");
            Assert.AreEqual("transparent", (string)stroke["shadow"], at + ": contorno sem sombra");
        }

        // A mesa como a mão a vê ao nascer: posição, lugar, borda, anel, chumbo, encaixe e monte de cada peça.
        private static void Pieces(JArray rows, BenchTable t, string at)
        {
            Assert.AreEqual(rows.Count, t.Pieces.Count, at + ": peças");
            foreach (JArray r in rows)
            {
                var p = t.Pieces[(int)r[0]];
                var pa = $"{at}: peça {p.Index}";
                Assert.AreEqual((double)r[3], p.Target.x, 1e-6, pa + " alvo x");
                Assert.AreEqual((double)r[4], p.Target.y, 1e-6, pa + " alvo y");
                // A borda só conta no vidro (HTML: borda && tipo === "vidro").
                if (!p.IsLead) Assert.AreEqual((int)r[5] == 1, p.Shape.Border, pa + " borda");
                Assert.AreEqual((int)r[6], p.Shape.Ring ?? -1, pa + " anel");
                Assert.AreEqual((int)r[7] == 1, p.IsLead, pa + " chumbo");
                Assert.AreEqual((int)r[8] == 1, p.Placed, pa + " encaixada");
                Assert.AreEqual((int)r[9] == 1, p.Pile != null, pa + " monte");
                Assert.AreEqual((double)r[1], p.Position.x, 1e-6, pa + " x");
                Assert.AreEqual((double)r[2], p.Position.y, 1e-6, pa + " y");
            }
        }

        private static PieceSpriteLayout Sprite(StainedGlass glass, BenchCut cut, TablePiece p) => p.IsLead
            ? PieceSpriteLayout.ForLines(glass, cut.Panels[p.Shape.SourceIndex].Lines, 1)
            : PieceSpriteLayout.For(glass, cut.Pieces[p.Shape.SourceIndex].Piece, 1);

        private static double2 Center(BenchCut cut, TablePiece p) => p.IsLead
            ? TablePieceShape.LeadCenter(cut.Panels[p.Shape.SourceIndex].Lines)
            : cut.Pieces[p.Shape.SourceIndex].Traits.Center;

        private static void AssertPoint(JToken args, double2 expected, string at)
        {
            Assert.AreEqual((double)args[0]!, expected.x, Tolerance, at + " (x)");
            Assert.AreEqual((double)args[1]!, expected.y, Tolerance, at + " (y)");
        }

        private static string Css(ArtColor c) =>
            $"rgba({c.R},{c.G},{c.B},{c.A.ToString(System.Globalization.CultureInfo.InvariantCulture)})";

        [TestCase(false, "ligada", false, true)]
        [TestCase(true, "ligada", false, false)]
        [TestCase(false, "desligada", false, false)]
        [TestCase(false, "ligada", true, false)]
        public void Starts_OnlyAtAnOrderWithTheOptionAndNotSeenForTheCut(bool free, string option, bool seen,
            bool expected) =>
            Assert.AreEqual(expected, TableGuideHand.Starts(free, option, seen));

        [Test]
        public void MarkSeen_GrabbingAPieceMarksTheCut()
        {
            var s = new GameState();
            Assert.IsFalse(TableGuideHand.Seen(s, CutKind.Radial));
            TableGuideHand.MarkSeen(s, CutKind.Radial);
            Assert.IsTrue(TableGuideHand.Seen(s, CutKind.Radial));
            Assert.IsFalse(TableGuideHand.Seen(s, CutKind.Classic));
            CollectionAssert.AreEquivalent(new[] { "radial" }, s.GuideHandCuts);
        }

        // Tests/Golden/bench-guide-hand-art.json, de Tools/extract/extract-bench-guide-hand-art.mjs: a área da textura
        // da mão (Art/Textures/Html/Bench/GuideHand.png) em px da mesa a partir da origem da mão.
        [Test]
        public void HandArt_MatchesTheExtractedTexture()
        {
            var g = Golden.File("bench-guide-hand-art");
            var box = (JArray)g["box"]!;
            Assert.AreEqual((double)box[0], TableGuideHand.HandArt.x);
            Assert.AreEqual((double)box[1], TableGuideHand.HandArt.y);
            Assert.AreEqual((double)box[2], TableGuideHand.HandArt.z);
            Assert.AreEqual((double)box[3], TableGuideHand.HandArt.w);
        }
    }
}
