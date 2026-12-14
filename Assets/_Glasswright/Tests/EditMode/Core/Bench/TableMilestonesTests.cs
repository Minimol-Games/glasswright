using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D10 · os marcos do montar (HTML: is e M5): a borda completa e os quartos das peças soltas no lugar, um por
    /// encaixe.
    /// </summary>
    public sealed class TableMilestonesTests
    {
        private static BenchTable Table()
        {
            var glass = HtmlWindows.Get("V04");
            var table = new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, ReducedMotion = true });
            table.FinishMotion();
            return table;
        }

        private static void Snap(BenchTable t, TablePiece p)
        {
            p.Position = p.Target;
            p.Rotation = 0;
            p.Back = false;
            Assert.IsTrue(t.TrySnap(p), $"a peça {p.Index} encaixa");
            t.FinishMotion();
        }

        [Test]
        public void Check_LastBorderPiece_ReturnsBorderOnce()
        {
            var t = Table();
            var m = new TableMilestones(t);
            var border = t.Pieces.Where(p => p.Shape.Border).ToList();
            Assert.Greater(border.Count, 1);
            foreach (var p in border.Take(border.Count - 1))
            {
                Snap(t, p);
                Assert.AreNotEqual(TableMilestone.Border, m.Check());
            }
            Snap(t, border[^1]);
            Assert.AreEqual(TableMilestone.Border, m.Check());
            Snap(t, t.Pieces.First(p => !p.Placed));
            Assert.AreNotEqual(TableMilestone.Border, m.Check(), "a borda escreve uma vez");
        }

        [Test]
        public void Check_Quarters_InOrderWithBorderFirst()
        {
            var t = Table();
            var m = new TableMilestones(t);
            var total = t.Pieces.Count;
            var seen = new System.Collections.Generic.List<(int done, TableMilestone m)>();
            // As de dentro primeiro, menos uma (a mesa não completa), e a borda por último.
            var inner = t.Pieces.Where(p => !p.Shape.Border).ToList();
            foreach (var p in inner.Take(inner.Count - 1).Concat(t.Pieces.Where(p => p.Shape.Border)))
            {
                Snap(t, p);
                var r = m.Check();
                if (r != TableMilestone.None) seen.Add((TableMilestones.Done(t), r));
            }
            var quarter = seen.Single(s => s.m == TableMilestone.Quarter).done;
            var half = seen.Single(s => s.m == TableMilestone.Half).done;
            var three = seen.Single(s => s.m == TableMilestone.ThreeQuarters).done;
            Assert.AreEqual((int)System.Math.Ceiling(total * .25), quarter, "¼");
            Assert.AreEqual((int)System.Math.Ceiling(total * .5), half, "½");
            Assert.AreEqual((int)System.Math.Ceiling(total * .75), three, "¾");
            Assert.AreEqual(1, seen.Count(s => s.m == TableMilestone.Border));
        }

        [Test]
        public void Check_JumpPastHalf_SkipsHalf()
        {
            var t = Table();
            var m = new TableMilestones(t);
            var n = (int)System.Math.Ceiling(t.Pieces.Count * .75);
            // Encaixa ¾ sem passar pelo passo da mesa (HTML: várias peças entre dois quadros, como um bloco).
            // As de dentro primeiro: a borda fica incompleta.
            foreach (var p in t.Pieces.OrderBy(p => p.Shape.Border).Take(n)) Snap(t, p);
            Assert.AreEqual(TableMilestone.ThreeQuarters, m.Check());
            Snap(t, t.Pieces.First(p => !p.Placed));
            Assert.AreEqual(TableMilestone.None, m.Check(), "½ e ¼ já marcados pelo ¾");
        }

        [Test]
        public void Check_NoNewPiece_ReturnsNone()
        {
            var t = Table();
            var m = new TableMilestones(t);
            Assert.AreEqual(TableMilestone.None, m.Check());
            Assert.IsFalse(m.Advanced);
        }

        [Test]
        public void Advanced_OnlyInTheStepWithMorePieces()
        {
            var t = Table();
            var m = new TableMilestones(t);
            Snap(t, t.Pieces[0]);
            m.Check();
            Assert.IsTrue(m.Advanced);
            m.Check();
            Assert.IsFalse(m.Advanced);
        }

        [Test]
        public void Check_PieceThatCompletesTheTable_ReturnsNone()
        {
            var t = Table();
            var m = new TableMilestones(t);
            foreach (var p in t.Pieces.Take(t.Pieces.Count - 1)) Snap(t, p);
            m.Check();
            Snap(t, t.Pieces.Single(p => !p.Placed));
            Assert.IsTrue(t.Complete);
            Assert.AreEqual(TableMilestone.None, m.Check());
            Assert.IsFalse(m.Advanced, "HTML: is sai no v.completo");
        }
    }
}
