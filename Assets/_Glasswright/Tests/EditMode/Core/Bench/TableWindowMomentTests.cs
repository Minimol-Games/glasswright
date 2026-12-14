using Glasswright.Core.Bench.Table;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D05 · o momento de janela (HTML: gw103_janela): ao pôr a última peça, a interface some por 3,3 s (opacidade em
    /// ,6 s) e o bloom da mesa dá o pulso de ,9 s; depois a solda começa.
    /// </summary>
    public sealed class TableWindowMomentTests
    {
        [TestCase(-1, false)]
        [TestCase(0, true)]
        [TestCase(3.29, true)]
        [TestCase(3.3, false)]
        [TestCase(10, false)]
        public void Active_From_TheLastPieceFor3_3Seconds(double completeTime, bool expected)
        {
            // HTML: #palco.gw103-jan do gw103_janela até o setTimeout de 3300 ms.
            Assert.AreEqual(expected, TableWindowMoment.Active(completeTime));
        }

        [Test]
        public void Constants_MatchTheHtml()
        {
            Assert.AreEqual(3.3, TableWindowMoment.Duration);
            Assert.AreEqual(.6, TableWindowMoment.FadeTime, "transition: opacity .6s");
            Assert.AreEqual(TableWindowMoment.Duration, TableSolder.StartDelay, "a solda começa no fim do momento");
        }

        [Test]
        public void PulseAge_StartsAtTheLastPiece()
        {
            // HTML: v._ftqPulso = R.tempo no gw103_janela; o bloom soma ,22·(1 − idade / ,9).
            Assert.IsNull(TableWindowMoment.PulseAge(-1));
            Assert.AreEqual(0, TableWindowMoment.PulseAge(0));
            Assert.AreEqual(.5, TableWindowMoment.PulseAge(.5));
        }
    }
}
