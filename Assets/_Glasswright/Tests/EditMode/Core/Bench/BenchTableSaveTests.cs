using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D04 · guardar a mesa no meio e retomar (HTML: b1, serializar e _restaurar).</summary>
    public sealed class BenchTableSaveTests
    {
        private static BenchTable Table(BenchTableSave saved = null, CutKind kind = CutKind.Classic, int size = 48,
            int dirty = 3, uint seed = 11) =>
            new BenchTable(HtmlWindows.Get("V07"), CutGenerator.Generate(HtmlWindows.Get("V07"), kind, size),
                new TableSetup
                {
                    Seed = seed, PieceSeed = 7, ReducedMotion = true, DirtyCount = dirty, Clusters = true, Saved = saved,
                });

        private static TableCamera Camera()
        {
            var c = new TableCamera();
            c.Restore(1.2345, -33.33, 12.06);
            return c;
        }

        [Test]
        public void Resume_KeepsPiecesPilesClusterAndDirt()
        {
            var t = Table();
            var loose = t.Pieces.Where(p => !p.Placed && !p.Dirty).ToArray();
            t.PlaceDirect(loose[0]);
            t.PlaceDirect(loose[1]);
            t.FinishMotion();
            var pile = t.Piles.Create(new[] { loose[2], loose[3] });
            t.Piles.Rename(pile, "Azuis");
            loose[4].Position = new double2(301.26, 402.31);
            loose[4].Rotation = 3;
            loose[4].Back = true;
            loose[5].Cluster = loose[6].Cluster = 4;
            var dirty = t.Pieces.Where(p => p.Dirty).ToArray();
            dirty[0].Dirt.CleanAll();

            // Outra semente: nada pode vir do sorteio da abertura.
            var r = Table(t.Save(Camera(), BenchStage.Assemble, new TableTimer(75, new[] { TableTimer.Locator })), seed: 99);

            for (var i = 0; i < t.Pieces.Count; i++)
            {
                TablePiece a = t.Pieces[i], b = r.Pieces[i];
                Assert.AreEqual(a.Placed, b.Placed, a.Shape.Id);
                Assert.AreEqual(a.Rotation, b.Rotation, a.Shape.Id);
                Assert.AreEqual(a.Back, b.Back, a.Shape.Id);
                Assert.AreEqual(a.Z, b.Z, a.Shape.Id);
                Assert.AreEqual(a.Pile?.Id, b.Pile?.Id, a.Shape.Id);
                Assert.Less(math.distance(a.Position, b.Position), .08, a.Shape.Id);
            }
            Assert.IsFalse(r.History.CanUndo, "o desfazer não é guardado");
            Assert.AreEqual(301.3, r.Pieces[loose[4].Index].Position.x, 1e-9, "HTML: arredonda a 0,1");
            Assert.AreEqual(4, r.Pieces[loose[5].Index].Cluster);
            Assert.AreEqual("Azuis", r.Piles.All.Single().Name);
            Assert.AreEqual(2, r.Piles.Stored);
            Assert.AreEqual("m2", r.Piles.Create(new TablePiece[0]).Id, "a contagem dos montes segue");
            CollectionAssert.AreEquivalent(t.CurrentDirt(), r.CurrentDirt());
            Assert.AreEqual(t.HomeZoom, r.HomeZoom);
            Assert.IsFalse(r.Complete);
        }

        [Test]
        public void Save_KeepsTheClockTheAidsAndTheCamera()
        {
            var save = Table().Save(Camera(), BenchStage.Prepare, new TableTimer(75.5, new[] { TableTimer.Locator }));
            Assert.AreEqual(BenchStage.Prepare, save.Stage);
            Assert.AreEqual(75.5, save.Seconds);
            CollectionAssert.AreEqual(new[] { TableTimer.Locator }, save.Aids);
            Assert.AreEqual(1.235, save.CameraZoom, 1e-9);
            Assert.AreEqual(-33.3, save.CameraX, 1e-9);
            Assert.AreEqual(12.1, save.CameraY, 1e-9);
        }

        [Test]
        public void Resume_CompleteTable_GoesToTheSolder()
        {
            var t = Table();
            foreach (var p in t.Pieces) t.PlaceDirect(p);
            var save = t.Save(null, BenchStage.Assemble, null);
            Assert.AreEqual(BenchStage.Solder, save.Stage);
            var r = Table(save);
            Assert.IsTrue(r.Complete);
            Assert.AreEqual(1, r.CompleteTime, "HTML: tCompleto = 1");
        }

        [Test]
        public void Resume_AnotherCut_OpensFromTheStart()
        {
            var t = Table();
            t.PlaceDirect(t.Pieces.First(p => !p.Placed));
            var r = Table(t.Save(null, BenchStage.Assemble, null), size: 108);
            Assert.AreNotEqual(t.Pieces.Count, r.Pieces.Count);
            Assert.IsFalse(r.Pieces.Any(p => p.Placed), "HTML: _restaurar, pecas.length diferente → _inicial");
        }

        [Test]
        public void Resume_HouseCleans_DirtComesBackClean()
        {
            var r = Table(Table().Save(null, BenchStage.Assemble, null), dirty: 0);
            Assert.IsTrue(r.Pieces.Where(p => p.Dirty).All(p => p.Dirt.Clean));
        }

        [Test]
        public void Resume_Structure_KeepsTheFeltsAndTheClosedBox()
        {
            var t = Table(kind: CutKind.Structure, dirty: 0);
            Assert.IsNotEmpty(t.Felts);
            var r = Table(t.Save(null, BenchStage.Assemble, null), CutKind.Structure, dirty: 0);
            Assert.AreEqual(t.Felts.Count, r.Felts.Count);
            Assert.AreEqual(0, r.GlassBoxOpen);

            foreach (var p in t.Pieces.Where(p => p.IsLead)) t.PlaceDirect(p);
            r = Table(t.Save(null, BenchStage.Assemble, null), CutKind.Structure, dirty: 0);
            Assert.AreEqual(1, r.GlassBoxOpen, "HTML: caixa || redeCompleta()");
        }

        [Test]
        public void CleaningOpen_ResumedWhileAssembling_DoesNotGoBackToTheTray()
        {
            var t = Table();
            var cleaning = new TableCleaning(t, new TableCloth(t));
            cleaning.Open(Camera(), BenchStage.Assemble);
            Assert.AreEqual(BenchStage.Assemble, cleaning.Stage, "HTML: S = m.fase");
            cleaning.Open(Camera(), BenchStage.Prepare);
            Assert.AreEqual(BenchStage.Prepare, cleaning.Stage);
        }
    }
}
