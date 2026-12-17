using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D10 · os textos que flutuam na mesa (HTML: ftx_flutua pela ftxA_marco e pela ftxA_isso).</summary>
    public sealed class TableMarksTests
    {
        private const double Tolerance = 1e-9;

        [Test]
        public void Milestone_BorderWaits350MsAndLasts1800()
        {
            var marks = new TableMarks();
            marks.Milestone(TableMilestone.Border);
            var m = marks.Marks[0];
            Assert.AreEqual(TableMarkText.Border, m.Text);
            Assert.AreEqual(new double2(960, 140), m.Anchor, "meio do topo do tabuleiro");
            marks.Advance(.34);
            Assert.IsFalse(m.Shown);
            marks.Advance(.02);
            Assert.IsTrue(m.Shown);
            marks.Advance(1.8);
            CollectionAssert.IsEmpty(marks.Marks);
        }

        [Test]
        public void Milestone_HalfNowFor1s_QuartersWriteNothing()
        {
            var marks = new TableMarks();
            marks.Milestone(TableMilestone.Quarter);
            marks.Milestone(TableMilestone.ThreeQuarters);
            marks.Milestone(TableMilestone.None);
            CollectionAssert.IsEmpty(marks.Marks);
            marks.Milestone(TableMilestone.Half);
            Assert.AreEqual(TableMarkText.Half, marks.Marks[0].Text);
            Assert.AreEqual(0, marks.Marks[0].Delay);
            Assert.AreEqual(1, marks.Marks[0].Duration);
        }

        [Test]
        public void Nice_OnThePieceFor1600Ms()
        {
            var marks = new TableMarks();
            marks.Nice(new double2(700, 400));
            var m = marks.Marks[0];
            Assert.AreEqual(TableMarkText.Nice, m.Text);
            Assert.AreEqual(1.6, m.Duration);
            Assert.IsFalse(m.Milestone);
            Assert.AreEqual(new double2(700, 360), m.Center(new double2(700, 400)), "40 px acima");
        }

        [TestCase(200, 170)]
        [TestCase(130, 118)]
        public void Center_Milestone30PxAboveAtLeast118(double y, double expected)
        {
            var marks = new TableMarks();
            marks.Milestone(TableMilestone.Half);
            Assert.AreEqual(new double2(960, expected), marks.Marks[0].Center(new double2(960, y)));
        }

        [TestCase(false, .06, .5)]
        [TestCase(false, .5, 1)]
        [TestCase(false, .85, .5)]
        [TestCase(true, .85, .6)]
        [TestCase(true, .7, 1)]
        public void Opacity_KeyframesOfTheCss(bool reduced, double t, double expected)
        {
            var marks = new TableMarks();
            marks.Milestone(TableMilestone.Half);
            marks.Advance(t);
            Assert.AreEqual(expected, marks.Marks[0].Opacity(reduced), Tolerance);
        }

        [Test]
        public void Clear_EmptiesTheTable()
        {
            var marks = new TableMarks();
            marks.Nice(double2.zero);
            marks.Clear();
            CollectionAssert.IsEmpty(marks.Marks);
        }
    }
}
