using System.Linq;
using Glasswright.Core.Bench.Table;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D04 · a barra de dicas da montagem (HTML: gwDicasTick e gwDicasRender).</summary>
    public sealed class TableHintsTests
    {
        [Test]
        public void Shown_OnlyAssemblingWithoutTheEndPanel_UntilThreePlayerPieces()
        {
            Assert.IsTrue(TableHints.Shown(BenchStage.Assemble, false, new TableCounter(0, 48, 0)));
            Assert.IsTrue(TableHints.Shown(BenchStage.Assemble, false, new TableCounter(2, 48, 0)));
            Assert.IsFalse(TableHints.Shown(BenchStage.Assemble, false, new TableCounter(3, 48, 0)));
            Assert.IsTrue(TableHints.Shown(BenchStage.Assemble, false, new TableCounter(12, 48, 10)),
                "as fixas do restauro não contam (HTML: v.feitas)");
            Assert.IsFalse(TableHints.Shown(BenchStage.Prepare, false, new TableCounter(0, 48, 0)));
            Assert.IsFalse(TableHints.Shown(BenchStage.Solder, false, new TableCounter(0, 48, 0)));
            Assert.IsFalse(TableHints.Shown(BenchStage.Assemble, true, new TableCounter(0, 48, 0)));
        }

        [Test]
        public void Items_KeyboardOrGamepad_FollowTheHtml()
        {
            var keys = TableHints.Items(false, true);
            CollectionAssert.AreEqual(new[] { "bench.hints.drag", "bench.hints.pause", "bench.hints.reference" },
                keys.Select(i => i.TextKey));
            CollectionAssert.IsEmpty(keys[0].Keys);
            CollectionAssert.AreEqual(new[] { "Esc" }, keys[1].Keys);
            CollectionAssert.AreEqual(new[] { "Q" }, keys[2].Keys);

            var pad = TableHints.Items(true, true);
            CollectionAssert.AreEqual(new[] { "A", "B", "LB", "RB", "Y" }, pad.SelectMany(i => i.Keys));
            Assert.AreEqual("bench.hints.rotate", pad[2].TextKey);

            var noRotation = TableHints.Items(true, false);
            CollectionAssert.AreEqual(new[] { "bench.hints.grab", "bench.hints.pause", "bench.hints.piles" },
                noRotation.Select(i => i.TextKey), "LB · RB só com a rotação (HTML: mesa.rotacao)");
        }
    }
}
