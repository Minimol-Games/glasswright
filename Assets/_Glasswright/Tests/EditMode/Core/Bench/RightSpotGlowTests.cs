using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D04 · o brilho de acerto (HTML: brilhoAlvo, _ftxAlvo).</summary>
    public sealed class RightSpotGlowTests
    {
        private static BenchTable Table(CutKind kind = CutKind.Classic)
        {
            var glass = HtmlWindows.Get("V02");
            var size = BenchSizeRules.TableSize(kind.HtmlId(), 48, false) ?? 48;
            var table = new BenchTable(glass, CutGenerator.Generate(glass, kind, size, HtmlFigures.Set),
                new TableSetup { Seed = 7, ReducedMotion = false });
            table.FinishMotion();
            return table;
        }

        private static TablePiece Hold(BenchTable t, double distance)
        {
            var p = t.Pieces.First(q => !q.Placed && !q.OffTable && t.CanPlace(q));
            t.MoveTo(p, p.Target + new double2(distance, 0));
            t.Grab(p, p.Position);
            return p;
        }

        [Test]
        public void Update_HeldPieceWithinReach_LightsUpIn150Ms()
        {
            var t = Table();
            var glow = new RightSpotGlow();
            var p = Hold(t, t.SnapDistance * 1.55);
            glow.Update(t, true, 10, false);
            Assert.AreSame(p, glow.Piece);
            Assert.AreEqual(0, glow.Strength, 1e-9);
            glow.Update(t, true, 10.075, false);
            Assert.AreEqual(.06, glow.FillAlpha, 1e-9);
            Assert.AreEqual(.25, glow.StrokeAlpha, 1e-9);
            glow.Update(t, true, 11, false);
            Assert.AreEqual(1, glow.Strength, 1e-9);
        }

        [Test]
        public void Update_TooFarOrOffOrDropped_GoesOut()
        {
            var t = Table();
            var glow = new RightSpotGlow();
            var p = Hold(t, t.SnapDistance * 1.65);
            glow.Update(t, true, 0, false);
            Assert.IsNull(glow.Piece, "longe");
            t.MoveTo(p, p.Target);
            glow.Update(t, true, 1, true);
            Assert.AreEqual(1, glow.Strength, "com movimento reduzido acende direto");
            glow.Update(t, false, 2, true);
            Assert.IsNull(glow.Piece, "desligado");
            glow.Update(t, true, 3, true);
            Assert.AreSame(p, glow.Piece);
            t.Drop();
            glow.Update(t, true, 4, true);
            Assert.IsNull(glow.Piece, "fora da mão");
        }

        [Test]
        public void Update_TurnedPiece_StillLightsUp()
        {
            var t = Table();
            var p = Hold(t, 0);
            t.Rotate(p);
            var glow = new RightSpotGlow();
            glow.Update(t, true, 0, true);
            Assert.AreSame(p, glow.Piece, "HTML: brilhoAlvo não olha o giro");
        }

        [Test]
        public void Update_TwoPiecesInHand_StaysOut()
        {
            var t = Table();
            var two = t.Pieces.Where(q => !q.Placed && !q.OffTable).Take(2).ToList();
            t.MoveTo(two[0], two[0].Target);
            t.Grab(two[0], two, two[0].Position);
            var glow = new RightSpotGlow();
            glow.Update(t, true, 0, true);
            Assert.IsNull(glow.Piece);
        }

        [Test]
        public void Update_RadialOuterRing_WaitsForTheInnerOne()
        {
            var t = Table(CutKind.Radial);
            var p = t.Pieces.First(q => q.Shape.Ring is int ring && ring > 0);
            t.MoveTo(p, p.Target);
            t.Grab(p, p.Position);
            var glow = new RightSpotGlow();
            glow.Update(t, true, 0, true);
            Assert.IsNull(glow.Piece, "HTML: podeEncaixar");
        }
    }
}
