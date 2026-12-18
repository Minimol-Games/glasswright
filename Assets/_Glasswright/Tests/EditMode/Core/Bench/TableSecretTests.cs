using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D11 · o segredo do vitral (HTML: E3, x6, m0, us, ps, fs, ms): a peça do motivo, o motivo na tela, achar
    /// contra a luz (,45 s) ou com a lupa (,7 s, a até 46 px), a volta em dobro, a cintilação de ,9 s a cada 7 s e a
    /// dica na primeira vez que a peça encaixa.
    /// </summary>
    public sealed class TableSecretTests
    {
        private static StainedGlass Glass => HtmlWindows.Get("V04");

        private static BenchTable Table()
        {
            var size = BenchSizeRules.TableSize("classico", 48, false) ?? 0;
            var cut = CutGenerator.Generate(Glass, CutKind.Classic, size, HtmlFigures.Set);
            var t = new BenchTable(Glass, cut, new TableSetup { Seed = 11, ReducedMotion = true });
            t.FinishMotion();
            return t;
        }

        private static TableSecret Secret(BenchTable t, bool found = false, double start = 2) =>
            new TableSecret(t, Glass, found, start);

        [Test]
        public void Piece_V04_IsTheGlassPieceThatHoldsTheKey()
        {
            var t = Table();
            var s = Secret(t);
            Assert.IsNotNull(s.Piece);
            Assert.IsFalse(s.Piece.IsLead);
            var m = HiddenMotifs.Place(Glass).Center;
            Assert.IsTrue(s.Piece.Shape.Paths.Any(p => Polygons.Contains(p, m.x, m.y)));
            Assert.AreEqual("chave", s.MotifId);
            Assert.IsTrue(s.Active);
        }

        [Test]
        public void Spot_PlacedPiece_IsTheMotifOnTheBoard()
        {
            var t = Table();
            var s = Secret(t);
            t.PlaceDirect(s.Piece);
            var cam = new TableCamera();
            var spot = s.Spot(cam).Value;
            var expected = cam.WorldToScreen(s.Piece.Target + (s.Motif.Center - s.Piece.Shape.Center) * t.BoardScale);
            Assert.AreEqual(expected.x, spot.x, 1e-9);
            Assert.AreEqual(expected.y, spot.y, 1e-9);
            Assert.AreEqual(s.Motif.Radius * t.BoardScale * cam.Zoom, spot.z, 1e-9);
        }

        [Test]
        public void Spot_LoosePiece_TurnsWithThePieceAroundItsCenter()
        {
            var t = Table();
            var s = Secret(t);
            var cam = new TableCamera();
            var spot = s.Spot(cam).Value;
            var at = cam.WorldToScreen(s.Piece.Position);
            var reach = math.length(s.Motif.Center - s.Piece.Shape.Center) * t.BoardScale * s.Piece.Scale * cam.Zoom;
            Assert.AreEqual(reach, math.distance(spot.xy, at), 1e-6);
        }

        [Test]
        public void Advance_CloseUpOnTheMotifPiece_FindsAfter045Seconds()
        {
            var t = Table();
            var s = Secret(t);
            Assert.IsNull(s.Advance(.3, true, s.Piece, false, null, new TableCamera()));
            Assert.AreEqual(TableSecret.ByLight, s.Advance(.2, true, s.Piece, false, null, new TableCamera()));
            Assert.IsTrue(s.Found);
            Assert.IsFalse(s.Active);
            Assert.IsNull(s.Advance(1, true, s.Piece, false, null, new TableCamera()), "HTML: d0, só uma vez");
        }

        [Test]
        public void Advance_CloseUpOnAnotherPiece_FindsNothing()
        {
            var t = Table();
            var s = Secret(t);
            var other = t.Pieces.First(p => !p.IsLead && p != s.Piece);
            Assert.IsNull(s.Advance(2, true, other, false, null, new TableCamera()));
            Assert.AreEqual(0, s.Progress);
        }

        [Test]
        public void Advance_LensNearTheMotif_FindsAfter07Seconds_AndFarFindsNothing()
        {
            var t = Table();
            var s = Secret(t);
            var cam = new TableCamera();
            var spot = s.Spot(cam).Value.xy;
            Assert.IsNull(s.Advance(1, true, null, true, spot + new double2(46, 0), cam), "HTML: < 46");
            Assert.IsNull(s.Advance(.6, true, null, true, spot + new double2(30, 0), cam));
            Assert.AreEqual(TableSecret.ByLens, s.Advance(.1, true, null, true, spot, cam));
        }

        [Test]
        public void Advance_LensOff_FindsNothing()
        {
            var t = Table();
            var s = Secret(t);
            var cam = new TableCamera();
            Assert.IsNull(s.Advance(2, true, null, false, s.Spot(cam).Value.xy, cam));
        }

        [Test]
        public void Advance_AwayFromTheMotif_GoesBackTwiceAsFast()
        {
            var t = Table();
            var s = Secret(t);
            var cam = new TableCamera();
            s.Advance(.3, true, s.Piece, false, null, cam);
            s.Advance(.1, true, null, false, null, cam);
            Assert.AreEqual(.1, s.Progress, 1e-9);
            s.Advance(1, true, null, false, null, cam);
            Assert.AreEqual(0, s.Progress);
        }

        [Test]
        public void Advance_OutsideAssembly_ResetsTheProgress()
        {
            var t = Table();
            var s = Secret(t);
            s.Advance(.3, true, s.Piece, false, null, new TableCamera());
            Assert.IsNull(s.Advance(.3, false, s.Piece, false, null, new TableCamera()));
            Assert.AreEqual(0, s.Progress);
        }

        [Test]
        public void Active_AlreadyFoundInTheSave_IsFalse()
        {
            var s = Secret(Table(), true);
            Assert.IsFalse(s.Active);
            Assert.IsNull(s.Advance(1, true, s.Piece, false, null, new TableCamera()));
        }

        [Test]
        public void Record_KeepsTheDayCutMotifAndHow()
        {
            var state = new GameState { Day = 4 };
            Secret(Table()).Record(state, "V04", "classico", TableSecret.ByLens);
            var r = state.Secrets["V04"];
            Assert.AreEqual(4, r.Day);
            Assert.AreEqual("classico", r.Cut);
            Assert.AreEqual("chave", r.Motif);
            Assert.AreEqual("lupa", r.How);
        }

        [Test]
        public void Twinkle_LightsFor09SecondsEvery7()
        {
            var t = Table();
            var s = Secret(t);
            t.PlaceDirect(s.Piece);
            var cam = new TableCamera();
            cam.FocusBoard(true);
            Assert.AreEqual(0, s.Twinkle(.1, true, false, cam, false, out _), "2,1 s: apagada");
            var a = s.Twinkle(5.35, true, false, cam, false, out var spot);
            Assert.AreEqual(1, a, 1e-9, "7,45 s: o meio do brilho, sen(π · ,5)");
            Assert.AreEqual(s.Spot(cam).Value, spot);
            Assert.AreEqual(0, s.Twinkle(.5, true, false, cam, false, out _), "7,95 s: passou de ,9 s");
        }

        [Test]
        public void Twinkle_ReducedMotion_StaysAt03_AndCloseUpHidesIt()
        {
            var t = Table();
            var s = Secret(t);
            t.PlaceDirect(s.Piece);
            var cam = new TableCamera();
            cam.FocusBoard(true);
            Assert.AreEqual(TableSecret.ReducedTwinkle, s.Twinkle(.1, true, false, cam, true, out _), 1e-9);
            Assert.AreEqual(0, s.Twinkle(.1, true, true, cam, true, out _), "HTML: fs sai com I");
            Assert.AreEqual(0, s.Twinkle(.1, false, false, cam, true, out _));
        }

        [Test]
        public void TwinkleSize_IsRadiusTimes17_Between8And24()
        {
            Assert.AreEqual(8, TableSecret.TwinkleSize(2));
            Assert.AreEqual(17, TableSecret.TwinkleSize(10), 1e-9);
            Assert.AreEqual(24, TableSecret.TwinkleSize(30));
        }

        [Test]
        public void ShouldHint_OnlyTheMotifPiece_OnceAndWithFiveLoose()
        {
            var t = Table();
            var s = Secret(t);
            var other = t.Pieces.First(p => !p.IsLead && p != s.Piece);
            Assert.IsTrue(s.ShouldHint(s.Piece, false, false));
            Assert.IsFalse(s.ShouldHint(other, false, false));
            Assert.IsFalse(s.ShouldHint(s.Piece, true, false), "HTML: flags.dicaSegredo");
            Assert.IsFalse(s.ShouldHint(s.Piece, false, true), "HTML: E01 e tutorial");
            foreach (var p in t.Pieces.Where(p => p != s.Piece).ToList())
                if (t.Pieces.Count(q => !q.Placed) > 4) t.PlaceDirect(p);
            Assert.IsFalse(s.ShouldHint(s.Piece, false, false), "HTML: menos de 5 fora do lugar");
        }

        [Test]
        public void NoteSeconds_IsReadingTimePlus15()
        {
            Assert.AreEqual(TableNotices.Duration("um dois três") + 1.5, TableSecret.NoteSeconds("um dois três"), 1e-9);
        }
    }
}
