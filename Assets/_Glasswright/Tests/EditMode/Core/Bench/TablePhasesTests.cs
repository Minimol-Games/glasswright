using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D04 · a barra de fases da mesa (HTML: o4, ra, gwFases e os).</summary>
    public sealed class TablePhasesTests
    {
        private static BenchTable Table(CutKind kind = CutKind.Classic, int dirty = 0)
        {
            var glass = HtmlWindows.Get("V01");
            return new BenchTable(glass, CutGenerator.Generate(glass, kind, 48),
                new TableSetup { Seed = 11, PieceSeed = 7, DirtyCount = dirty, ReducedMotion = true });
        }

        private static PhaseStep[] Steps(TablePhases p) => Enumerable.Range(0, p.Count).Select(p.StepAt).ToArray();

        [Test]
        public void Of_DirtyHandSolderAndPolish_FourStepsWithCleanActiveAndTheRestLocked()
        {
            var p = TablePhases.Of(Table(dirty: 3), BenchStage.Prepare, true, true);
            CollectionAssert.AreEqual(new[] { PhaseStep.Clean, PhaseStep.Assemble, PhaseStep.Solder, PhaseStep.Polish },
                Steps(p));
            Assert.AreEqual(PhaseStep.Clean, p.Active);
            Assert.IsTrue(p.Shown);
            Assert.IsFalse(p.Locked(0));
            Assert.IsTrue(p.Locked(1));
            Assert.IsTrue(p.Locked(3));
        }

        [Test]
        public void Of_CleanTableAutoSolderNoPolish_OnlyAssemble_Hidden()
        {
            // HTML: b6.hidden = D.length < 2.
            var p = TablePhases.Of(Table(), BenchStage.Assemble, false, false);
            CollectionAssert.AreEqual(new[] { PhaseStep.Assemble }, Steps(p));
            Assert.IsFalse(p.Shown);
        }

        [Test]
        public void Of_AutoSolderWhileSoldering_KeepsAssembleActive()
        {
            // HTML: D.includes(S) ? S : "montar"; com a solda automática "soldar" não está na barra.
            var p = TablePhases.Of(Table(), BenchStage.Solder, false, true);
            CollectionAssert.AreEqual(new[] { PhaseStep.Assemble, PhaseStep.Polish }, Steps(p));
            Assert.AreEqual(PhaseStep.Assemble, p.Active);
            Assert.AreEqual(AssembleSub.None, p.Sub, "o montar aceso sem ser a etapa não mostra a parte");
            Assert.IsTrue(p.Locked(1));
        }

        [Test]
        public void Of_Polish_LightsPolishAndUnlocksAll()
        {
            var p = TablePhases.Of(Table(dirty: 2), BenchStage.Polish, true, true);
            Assert.AreEqual(PhaseStep.Polish, p.Active);
            Assert.IsFalse(Enumerable.Range(0, p.Count).Any(p.Locked));
        }

        [Test]
        public void Of_Structure_ShowsLeadThenGlass()
        {
            var table = Table(CutKind.Structure);
            Assert.AreEqual(AssembleSub.Lead, TablePhases.Of(table, BenchStage.Assemble, true, true).Sub);
            foreach (var lead in table.Pieces.Where(x => x.IsLead).ToList()) table.PlaceDirect(lead);
            Assert.AreEqual(AssembleSub.Glass, TablePhases.Of(table, BenchStage.Assemble, true, true).Sub);
        }

        [Test]
        public void Of_Radial_ShowsTheActiveRingOfAllRings()
        {
            var table = Table(CutKind.Radial);
            var p = TablePhases.Of(table, BenchStage.Assemble, true, true);
            Assert.AreEqual(AssembleSub.Ring, p.Sub);
            Assert.AreEqual(table.RingCount, p.Rings);
            Assert.Greater(p.Rings, 1);
            Assert.AreEqual(1, p.Ring);
            foreach (var x in table.Pieces.Where(x => x.Shape.Ring == 0).ToList()) table.PlaceDirect(x);
            Assert.AreEqual(2, TablePhases.Of(table, BenchStage.Assemble, true, true).Ring);
        }

        [Test]
        public void Equals_SameBarIsEqual()
        {
            var table = Table();
            Assert.AreEqual(TablePhases.Of(table, BenchStage.Assemble, true, true),
                TablePhases.Of(table, BenchStage.Assemble, true, true));
            Assert.AreNotEqual(TablePhases.Of(table, BenchStage.Assemble, true, true),
                TablePhases.Of(table, BenchStage.Solder, true, true));
        }
    }
}
