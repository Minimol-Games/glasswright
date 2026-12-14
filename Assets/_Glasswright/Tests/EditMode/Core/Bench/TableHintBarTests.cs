using System.Linq;
using Glasswright.Core.Bench.Table;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D10 · a barra de dicas do montar (HTML: gwDicasTick e gwDicasRender).</summary>
    public sealed class TableHintBarTests
    {
        [Test]
        public void Update_AssemblingUntilThreeMorePieces()
        {
            var bar = new TableHintBar();
            Assert.IsTrue(bar.Update(true, false, false, 0));
            Assert.IsTrue(bar.Update(true, false, false, 2));
            Assert.IsFalse(bar.Update(true, false, false, 3));
            Assert.IsFalse(bar.Visible);
        }

        [TestCase(false, false, false)]
        [TestCase(true, true, false)]
        [TestCase(true, false, true)]
        public void Update_HiddenOutsideAssemblyWithDialogOrPause(bool assembling, bool dialog, bool paused)
        {
            Assert.IsFalse(new TableHintBar().Update(assembling, dialog, paused, 0));
        }

        [Test]
        public void Update_PauseMovesTheBase()
        {
            var bar = new TableHintBar();
            bar.Update(true, false, false, 3);
            Assert.IsFalse(bar.Visible);
            bar.Update(true, false, true, 3);
            Assert.IsTrue(bar.Update(true, false, false, 5), "três a mais desde a pausa");
            Assert.IsFalse(bar.Update(true, false, false, 6));
        }

        [Test]
        public void Items_MouseAndKeyboard()
        {
            var items = TableHintBar.Items(false, true);
            CollectionAssert.AreEqual(new[] { TableHint.Drag, TableHint.Pause, TableHint.Reference },
                items.Select(i => i.Text));
            CollectionAssert.IsEmpty(items[0].Keys);
            CollectionAssert.AreEqual(new[] { "Esc" }, items[1].Keys);
            CollectionAssert.AreEqual(new[] { "Q" }, items[2].Keys);
        }

        [TestCase(true, new[] { TableHint.PickDrop, TableHint.Pause, TableHint.Rotate, TableHint.Piles })]
        [TestCase(false, new[] { TableHint.PickDrop, TableHint.Pause, TableHint.Piles })]
        public void Items_Gamepad_RotateOnlyWithRotation(bool rotation, TableHint[] expected)
        {
            var items = TableHintBar.Items(true, rotation);
            CollectionAssert.AreEqual(expected, items.Select(i => i.Text));
            CollectionAssert.AreEqual(new[] { "A" }, items[0].Keys);
            CollectionAssert.AreEqual(new[] { "B" }, items[1].Keys);
            if (rotation) CollectionAssert.AreEqual(new[] { "LB", "RB" }, items[2].Keys);
            CollectionAssert.AreEqual(new[] { "Y" }, items[^1].Keys);
        }
    }
}
