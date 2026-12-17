using Glasswright.Core.Bench.Table;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D10 · o objetivo do tutorial da montagem (HTML: X4, na, Q7, T e o is).</summary>
    public sealed class TableObjectiveTests
    {
        [TestCase(true, false, 0, true)]
        [TestCase(false, false, 0, false)]
        [TestCase(true, true, 0, false)]
        [TestCase(true, false, 1, false)]
        public void Show_OnlyTutorialUnseenAndNothingDone(bool tutorial, bool seen, int done, bool visible)
        {
            var o = new TableObjective();
            o.Show(tutorial, seen, done);
            Assert.AreEqual(visible, o.Visible);
        }

        [Test]
        public void Grab_HidesAndKeepsItOff()
        {
            var o = new TableObjective();
            o.Show(true, false, 0);
            o.Grab();
            Assert.IsFalse(o.Visible);
            o.Show(true, false, 0);
            Assert.IsFalse(o.Visible, "dispensado (HTML: X4.dataset.gwOff)");
        }

        [Test]
        public void Hide_OnlyHides()
        {
            var o = new TableObjective();
            o.Show(true, false, 0);
            o.Hide();
            Assert.IsFalse(o.Visible);
            o.Show(true, false, 0);
            Assert.IsTrue(o.Visible);
        }

        [Test]
        public void Placed_WithTheObjectiveOn_HidesOnceAndSaysNice()
        {
            var o = new TableObjective();
            o.Show(true, false, 0);
            Assert.IsTrue(o.Placed());
            Assert.IsFalse(o.Visible);
            Assert.IsFalse(o.Placed(), "só o primeiro");
        }

        [Test]
        public void Placed_AfterGrab_DoesNothing()
        {
            var o = new TableObjective();
            o.Show(true, false, 0);
            o.Grab();
            Assert.IsFalse(o.Placed(), "HTML: pegar vem antes de encaixar e já escondeu");
        }
    }
}
