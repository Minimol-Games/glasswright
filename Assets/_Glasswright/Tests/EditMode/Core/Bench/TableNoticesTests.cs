using Glasswright.Core.Bench.Table;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D11 · a fila dos avisos do canto (HTML: d2, pe, ftx_dur).</summary>
    public sealed class TableNoticesTests
    {
        [Test]
        public void Duration_TwoPointFourSecondsPlusSixtyMsPerWord()
        {
            Assert.AreEqual(2.4, TableNotices.Duration(""), 1e-9);
            Assert.AreEqual(2.52, TableNotices.Duration("  Espalhar   desfeito. "), 1e-9);
            Assert.AreEqual(2.4 + .06 * 6, TableNotices.Duration("A peça voltou para o monte."), 1e-9);
        }

        [Test]
        public void Push_ShowsAtMostTwo_TheThirdWaits()
        {
            var n = new TableNotices();
            Assert.IsTrue(n.Push("um"));
            Assert.IsTrue(n.Push("dois"));
            Assert.IsFalse(n.Push("três"));
            Assert.AreEqual(2, n.Shown.Count);
            Assert.AreEqual("um", n.Shown[0].Text);
        }

        [Test]
        public void Push_SameTextStillWaiting_IsDropped()
        {
            var n = new TableNotices();
            n.Push("um");
            n.Push("dois");
            n.Push("três");
            n.Push("três");
            n.Push("um"); // o "um" já está à vista, não na fila: entra de novo (HTML: V0.some só olha a fila)
            n.Advance(TableNotices.Duration("um") + TableNotices.ExitSeconds);
            CollectionAssert.AreEqual(new[] { "três", "um" }, new[] { n.Shown[0].Text, n.Shown[1].Text });
            n.Advance(TableNotices.Duration("três") + TableNotices.ExitSeconds);
            Assert.AreEqual(0, n.Shown.Count, "o segundo três não entrou");
        }

        [Test]
        public void Advance_LeavesAfterTheDuration_AndGoesAwayAfterTheExit()
        {
            var n = new TableNotices();
            n.Push("Desfeito.", "girar");
            var d = TableNotices.Duration("Desfeito.");
            Assert.IsFalse(n.Advance(d - .01));
            Assert.IsFalse(n.Shown[0].Leaving);
            Assert.IsTrue(n.Advance(.02));
            Assert.IsTrue(n.Shown[0].Leaving);
            Assert.AreEqual("girar", n.Shown[0].Icon);
            Assert.IsTrue(n.Advance(TableNotices.ExitSeconds));
            Assert.AreEqual(0, n.Shown.Count);
        }

        [Test]
        public void ShowAction_DoesNotTakeAPlace_AndActsOnceAsItLeaves()
        {
            var n = new TableNotices();
            var times = 0;
            n.ShowAction("lento", "sol", "Ligar", 12, () => times++);
            n.Push("um");
            n.Push("dois");
            Assert.AreEqual(3, n.Shown.Count, "HTML: B0 não conta no m8");
            Assert.AreEqual("Ligar", n.Shown[0].ActionText);
            Assert.IsNull(n.Shown[1].ActionText);

            n.Shown[1].Act();
            Assert.IsFalse(n.Shown[1].Leaving, "sem botão nada acontece");
            n.Shown[0].Act();
            n.Shown[0].Act();
            Assert.AreEqual(1, times);
            Assert.IsTrue(n.Shown[0].Leaving);
            n.Advance(TableNotices.ExitSeconds);
            Assert.AreEqual("um", n.Shown[0].Text);
        }

        [Test]
        public void ShowAction_Untouched_LeavesAfterItsTime()
        {
            var n = new TableNotices();
            n.ShowAction("lento", "sol", "Ligar", 12, () => Assert.Fail("ninguém apertou"));
            n.Advance(11.9);
            Assert.IsFalse(n.Shown[0].Leaving);
            n.Advance(.2);
            Assert.IsTrue(n.Shown[0].Leaving);
            n.Shown[0].Act();
        }
    }
}
