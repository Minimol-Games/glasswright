using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D11 · o desfazer da mesa (HTML: lembrar, esquecer, podeDesfazer, desfazer).</summary>
    public sealed class TableHistoryTests
    {
        private static BenchTable Table() =>
            new BenchTable(HtmlWindows.Get("V07"), CutGenerator.Generate(HtmlWindows.Get("V07"), CutKind.Classic, 48),
                new TableSetup { Seed = 11, PieceSeed = 7, ReducedMotion = true });

        private static TableCamera Camera()
        {
            var c = new TableCamera();
            c.Restore(1, 0, 0);
            return c;
        }

        private static TablePiece[] Loose(BenchTable t, int n) =>
            t.Pieces.Where(p => !p.Placed && !p.OffTable && p.Cluster == null).Take(n).ToArray();

        [Test]
        public void Undo_NothingRemembered_ReturnsNull()
        {
            var t = Table();
            Assert.IsFalse(t.History.CanUndo);
            Assert.IsNull(t.History.Undo(Camera()));
        }

        [Test]
        public void Undo_Store_PieceGoesBackToWhereItWas()
        {
            var t = Table();
            var pile = t.Piles.Create(new TablePiece[0]);
            var p = Loose(t, 1)[0];
            var at = p.Position;
            var z = p.Z;
            t.Piles.StoreIn(new[] { p }, pile);
            p.Position = new double2(-500, -500);
            Assert.AreEqual(TableHistory.Store, t.History.Last);

            Assert.AreEqual("guardar", t.History.Undo(Camera()));
            t.FinishMotion();
            Assert.IsNull(p.Pile);
            Assert.AreEqual(at, p.Position);
            Assert.AreEqual(z, p.Z);
            Assert.AreEqual("m1", t.Piles.All.Single().Id, "o monte de antes fica");
        }

        [Test]
        public void Undo_NewPile_RemovesThePileAndTheCount()
        {
            var t = Table();
            var p = Loose(t, 1)[0];
            t.Piles.Create(new[] { p });
            Assert.AreEqual(TableHistory.NewPile, t.History.Undo(Camera()));
            Assert.IsEmpty(t.Piles.All);
            Assert.IsNull(p.Pile);
            Assert.AreEqual("m1", t.Piles.Create(new TablePiece[0]).Id, "a contagem dos montes volta");
        }

        [Test]
        public void Undo_DeletePile_ThePileComesBackWithItsPieces()
        {
            var t = Table();
            var cam = Camera();
            var two = Loose(t, 2);
            var pile = t.Piles.Create(two);
            t.Piles.Rename(pile, "Azuis");
            t.Piles.Delete(pile, cam);
            Assert.IsEmpty(t.Piles.All);

            Assert.AreEqual(TableHistory.DeletePile, t.History.Undo(cam));
            var back = t.Piles.All.Single();
            Assert.AreEqual("m1", back.Id);
            Assert.AreEqual("Azuis", back.Name);
            foreach (var p in two)
            {
                Assert.AreSame(back, p.Pile);
                Assert.IsTrue(p.OffTable);
            }
        }

        [Test]
        public void Undo_Merge_TheTwoPilesSplitAgain()
        {
            var t = Table();
            var four = Loose(t, 4);
            var a = t.Piles.Create(four.Take(2).ToArray());
            var b = t.Piles.Create(four.Skip(2).ToArray());
            t.Piles.Merge(a, b);
            Assert.AreEqual(1, t.Piles.All.Count);

            Assert.AreEqual(TableHistory.Merge, t.History.Undo(Camera()));
            Assert.AreEqual(2, t.Piles.All.Count);
            Assert.AreEqual("m1", four[0].Pile.Id);
            Assert.AreEqual("m2", four[2].Pile.Id);
            Assert.AreSame(t.Piles.Find("m2"), four[2].Pile, "a peça que não estava no passo passa para a cópia do monte");
        }

        [Test]
        public void Undo_ReturnAll_PiecesGoBackToTheirPiles()
        {
            var t = Table();
            var cam = Camera();
            var two = Loose(t, 2);
            var a = t.Piles.Create(new[] { two[0] });
            var b = t.Piles.Create(new[] { two[1] });
            t.Piles.ReturnAll(cam);
            Assert.IsNull(two[0].Pile);

            Assert.AreEqual(TableHistory.ReturnAll, t.History.Undo(cam));
            Assert.AreEqual(a.Id, two[0].Pile.Id);
            Assert.AreEqual(b.Id, two[1].Pile.Id);
            Assert.IsNull(two[0].Move, "quem volta ao monte não desliza");
        }

        [Test]
        public void Undo_Gather_PiecesSlideBack()
        {
            var t = Table();
            var cam = Camera();
            var before = t.Loose.Where(p => p.Cluster == null && !t.IsLocked(p)).ToDictionary(p => p, p => p.Position);
            t.Gather(cam);
            t.FinishMotion();
            Assert.IsTrue(before.Any(kv => !kv.Key.Position.Equals(kv.Value)));

            Assert.AreEqual(TableHistory.Gather, t.History.Undo(cam));
            var moving = before.Keys.First();
            Assert.AreEqual(TableHistory.SlideBack, moving.Move.Value.Duration, 1e-9);
            t.FinishMotion();
            foreach (var kv in before) Assert.AreEqual(kv.Value, kv.Key.Position);
        }

        [Test]
        public void Remember_AMovingPiece_KeepsWhereItIsGoing()
        {
            var t = Table();
            var p = Loose(t, 1)[0];
            var to = p.Position + new double2(80, 0);
            t.Slide(p, to);
            t.History.Remember(new[] { p }, "outro");
            t.FinishMotion();
            p.Position = new double2(0, 0);
            t.History.Undo(Camera());
            t.FinishMotion();
            Assert.AreEqual(to, p.Position);
        }

        [Test]
        public void Remember_MoreThanTen_DropsTheOldest()
        {
            var t = Table();
            for (var i = 0; i < 12; i++) t.History.Remember(new TablePiece[0], "p" + i);
            var cam = Camera();
            for (var i = 11; i >= 2; i--) Assert.AreEqual("p" + i, t.History.Undo(cam));
            Assert.IsFalse(t.History.CanUndo);
        }

        [Test]
        public void Forget_OnlyTheLastStepWithThatName()
        {
            var t = Table();
            t.History.Remember(new TablePiece[0], TableHistory.Take);
            t.History.Remember(new TablePiece[0], TableHistory.Store);
            t.History.Forget(TableHistory.Take);
            Assert.AreEqual(TableHistory.Store, t.History.Last);
            t.History.Forget(TableHistory.Store);
            t.History.Forget(TableHistory.Take);
            Assert.IsFalse(t.History.CanUndo);
        }

        [Test]
        public void Undo_APileThatNoLongerExists_ItsPiecesComeBackToTheTable()
        {
            var t = Table();
            var p = Loose(t, 1)[0];
            t.History.Remember(new TablePiece[0], "outro");
            t.Piles.Create(new[] { p });
            t.History.Forget(TableHistory.NewPile);

            Assert.AreEqual("outro", t.History.Undo(Camera()));
            Assert.IsEmpty(t.Piles.All);
            Assert.IsNull(p.Pile);
            Assert.IsFalse(p.OffTable);
        }

        [Test]
        public void Undo_BreakCluster_TheClusterComesBack()
        {
            var t = Table();
            var two = Loose(t, 2);
            foreach (var p in two) p.Cluster = 5;
            Assert.IsTrue(t.BreakCluster(two[0]));
            Assert.IsNull(two[1].Cluster);

            Assert.AreEqual(TableHistory.BreakCluster, t.History.Undo(Camera()));
            Assert.AreEqual(5, two[0].Cluster);
            Assert.AreEqual(5, two[1].Cluster);
        }

        [Test]
        public void Undo_ReturnsTheTouchedPieces_ForTheSelection()
        {
            var t = Table();
            var two = Loose(t, 2);
            t.History.Remember(two, "outro");
            var touched = new System.Collections.Generic.List<TablePiece>();
            t.History.Undo(Camera(), touched);
            CollectionAssert.AreEquivalent(two, touched);
        }
    }
}
