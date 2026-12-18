using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D03 · a dica de limpar (HTML: gw103_dicaLimpar).</summary>
    public sealed class TableCleanHintTests
    {
        [Test]
        public void TryShow_AtMostEveryTwoAndAHalfSeconds()
        {
            var hint = new TableCleanHint();
            Assert.IsTrue(hint.TryShow(10));
            Assert.IsFalse(hint.TryShow(11));
            Assert.IsFalse(hint.TryShow(12.49));
            Assert.IsTrue(hint.TryShow(12.5));
            Assert.IsFalse(hint.TryShow(13), "conta da última que saiu");
        }

        [Test]
        public void At_SixtyAboveThePointer_NeverAboveOneHundredTwenty()
        {
            Assert.AreEqual(new double2(700, 440), TableCleanHint.At(new double2(700, 500)));
            Assert.AreEqual(new double2(700, 120), TableCleanHint.At(new double2(700, 150)));
            Assert.AreEqual(new double2(960, 480), TableCleanHint.At(null), "HTML: R.mouse || (960, 540)");
        }
    }
}
