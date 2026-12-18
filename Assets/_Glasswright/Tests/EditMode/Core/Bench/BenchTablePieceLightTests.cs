using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D04 · a luz de cada peça de vidro (HTML: ftq_imgPeca, luzT e _ftqAcende): 1 no tabuleiro ou no lugar, ,4 fora;
    /// segue o alvo em ,06 s (dt até ,1 s) e, ao passar de ,6 subindo, a peça dá um pulso de ,18 s.
    /// </summary>
    public sealed class BenchTablePieceLightTests
    {
        private const double Tolerance = 1e-12;
        private static readonly double2 OnBoard = new double2(900, 500);
        private static readonly double2 OffBoard = new double2(300, 400);

        private static (BenchTable table, TablePiece piece) Table(bool reducedMotion = false)
        {
            var glass = HtmlWindows.Get("V07");
            var t = new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, PieceSeed = 7, ReducedMotion = reducedMotion });
            return (t, t.Pieces.First(p => !p.Placed && !p.IsLead));
        }

        [Test]
        public void AdvancePieceLight_FirstFrame_StartsAtItsTarget()
        {
            var (t, p) = Table();
            p.Position = OffBoard;
            t.AdvancePieceLight(.016);
            Assert.AreEqual(.4, p.Light, Tolerance, "fora do tabuleiro, FTQ_PISO_LUZ");
            Assert.AreEqual(0, t.PulseOf(p));

            var (t2, q) = Table();
            q.Position = OnBoard;
            t2.AdvancePieceLight(.016);
            Assert.AreEqual(1, q.Light, Tolerance);
        }

        [Test]
        public void AdvancePieceLight_OntoTheBoard_RisesInSixtyMilliseconds_AndPulsesPastPointSix()
        {
            var (t, p) = Table();
            p.Position = OffBoard;
            t.AdvancePieceLight(.016);
            p.Position = OnBoard;
            t.AdvancePieceLight(.03);
            Assert.AreEqual(.4 + .6 * .5, p.Light, Tolerance, "HTML: luzT += (alvo − luzT) · min(1, dt / ,06)");
            Assert.AreEqual(0, t.PulseOf(p), Tolerance, "o pulso começa agora: sin(0)");
            t.AdvancePieceLight(.09);
            Assert.AreEqual(1, p.Light, "chega ao alvo");
            Assert.AreEqual(1, t.PulseOf(p), 1e-9, "HTML: sin(π · (t − _ftqAcende) / ,18), no meio");
            t.AdvancePieceLight(.09);
            Assert.AreEqual(0, t.PulseOf(p), "acabou em ,18 s");
        }

        [Test]
        public void AdvancePieceLight_DtCappedAtATenth_AndSnapsWithinOnePercent()
        {
            var (t, p) = Table();
            p.Position = OnBoard;
            t.AdvancePieceLight(.016);
            p.Position = OffBoard;
            t.AdvancePieceLight(.02);
            Assert.AreEqual(1 - .6 / 3, p.Light, Tolerance);
            t.AdvancePieceLight(5);
            Assert.AreEqual(.4, p.Light, Tolerance, "dt até ,1: min(1, ,1 / ,06) = 1");
            Assert.AreEqual(0, t.PulseOf(p), "descendo não pulsa");
        }

        [Test]
        public void AdvancePieceLight_ReducedMotion_FadesWithoutThePulse()
        {
            var (t, p) = Table(true);
            p.Position = OffBoard;
            t.AdvancePieceLight(.016);
            p.Position = OnBoard;
            t.AdvancePieceLight(.03);
            Assert.AreEqual(.7, p.Light, Tolerance, "a transição fica");
            t.AdvancePieceLight(.09);
            Assert.AreEqual(0, t.PulseOf(p), "sem o pulso (HTML: !ftq_reduzido)");
        }
    }
}
