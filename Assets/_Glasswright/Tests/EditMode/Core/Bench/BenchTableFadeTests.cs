using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · o esmaecido das peças soltas (HTML: _desenharPeca, o alfa b): ,32 nos anéis do radial depois do ativo com a
    /// opção "Radial com foco" (mesa.radial_foco) e no máximo ,45 no vidro do corte de estrutura antes de a rede fechar e
    /// a caixa abrir (esmaecida).
    /// </summary>
    public sealed class BenchTableFadeTests
    {
        private static BenchTable Table(string window, CutKind kind, int size, bool focus = false)
        {
            var glass = HtmlWindows.Get(window);
            var cut = CutGenerator.Generate(glass, kind, size);
            return new BenchTable(glass, cut, new TableSetup { Seed = 11, Rotation = true, Flips = true,
                ReducedMotion = true, RadialFocus = focus });
        }

        private static void Place(BenchTable table, TablePiece p)
        {
            while (p.Rotation != 0) table.Rotate(p);
            if (p.Back) table.Flip(p);
            table.MoveTo(p, p.Target);
            Assert.IsTrue(table.TrySnap(p), "a peça encaixa");
        }

        [Test]
        public void PieceFade_Classic_Opaque()
        {
            var table = Table("V01", CutKind.Classic, 48);
            Assert.IsTrue(table.Pieces.All(p => table.PieceFade(p) == 1));
        }

        [Test]
        public void PieceFade_RadialWithoutFocus_Opaque()
        {
            var table = Table("V04", CutKind.Radial, 60);
            Assert.IsTrue(table.Pieces.All(p => table.PieceFade(p) == 1));
        }

        [Test]
        public void PieceFade_RadialWithFocus_RingsAfterTheActiveOneFade()
        {
            var table = Table("V04", CutKind.Radial, 60, focus: true);
            Assert.AreEqual(0, table.ActiveRing);
            foreach (var p in table.Pieces)
                Assert.AreEqual(p.Shape.Ring > 0 ? .32 : 1, table.PieceFade(p), 1e-12);
        }

        [Test]
        public void PieceFade_RadialWithFocus_FollowsTheActiveRing()
        {
            var table = Table("V04", CutKind.Radial, 60, focus: true);
            foreach (var p in table.Pieces.Where(p => p.Shape.Ring == 0).ToList()) Place(table, p);
            Assert.AreEqual(1, table.ActiveRing);
            foreach (var p in table.Pieces.Where(p => !p.Placed))
                Assert.AreEqual(p.Shape.Ring > 1 ? .32 : 1, table.PieceFade(p), 1e-12);
        }

        [Test]
        public void PieceFade_Placed_Opaque()
        {
            var table = Table("V04", CutKind.Radial, 60, focus: true);
            var centre = table.Pieces.First(p => p.Shape.Ring == 0);
            Place(table, centre);
            Assert.AreEqual(1, table.PieceFade(centre));
        }

        [Test]
        public void PieceFade_StructureBeforeTheBoxOpens_GlassAt45AndLeadOpaque()
        {
            var table = Table("V05", CutKind.Structure, 48);
            foreach (var p in table.Pieces)
                Assert.AreEqual(p.IsLead ? 1 : .45, table.PieceFade(p), 1e-12);
        }

        [Test]
        public void PieceFade_StructureNetworkClosedBoxStillShut_GlassStillFaded()
        {
            var table = Table("V05", CutKind.Structure, 48);
            foreach (var p in table.Pieces.Where(p => p.IsLead).ToList()) Place(table, p);
            Assert.AreEqual(.45, table.PieceFade(table.Pieces.First(p => !p.IsLead)), 1e-12);
        }

        [Test]
        public void PieceFade_StructureBoxOpen_Opaque()
        {
            var table = Table("V05", CutKind.Structure, 48);
            foreach (var p in table.Pieces.Where(p => p.IsLead).ToList()) Place(table, p);
            var camera = new TableCamera();
            table.AdvanceGlassBox(GlassBox.ShineDuration + GlassBox.OpenDuration + .1, camera);
            Assert.AreEqual(1, table.GlassBoxOpen);
            Assert.IsTrue(table.Pieces.All(p => table.PieceFade(p) == 1));
        }
    }
}
