using Glasswright.Core.Bench.Table;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · quando a mesa redesenha os sprites numa qualidade nova (HTML: verificarQualidade): logo na primeira vez,
    /// e depois só quando a qualidade desejada ficou diferente por mais de 0,25 s seguidos.
    /// </summary>
    public sealed class TableQualityTests
    {
        [Test]
        public void Update_FirstTime_RendersAtOnce()
        {
            var q = new TableQuality();
            Assert.AreEqual(0, q.Current);
            Assert.IsTrue(q.Update(1.5, 0));
            Assert.AreEqual(1.5, q.Current);
        }

        [Test]
        public void Update_DifferentForMoreThanAQuarterSecond_Renders()
        {
            var q = new TableQuality();
            q.Update(1, 0);
            Assert.IsFalse(q.Update(2, .1));
            Assert.IsFalse(q.Update(2, .1));
            Assert.AreEqual(1, q.Current);
            Assert.IsTrue(q.Update(2, .1), "0,3 s depois");
            Assert.AreEqual(2, q.Current);
            Assert.IsFalse(q.Update(2, 1), "já está na qualidade");
        }

        [Test]
        public void Update_BackToTheCurrentQuality_RestartsTheWait()
        {
            var q = new TableQuality();
            q.Update(1, 0);
            q.Update(2, .2);
            q.Update(1, .01);
            Assert.IsFalse(q.Update(2, .2), "a espera recomeçou");
            Assert.IsTrue(q.Update(2, .1));
        }

        [Test]
        public void Update_WithinOneHundredth_IsTheSame()
        {
            var q = new TableQuality();
            q.Update(1, 0);
            Assert.IsFalse(q.Update(1.005, 1));
            Assert.AreEqual(1, q.Current);
        }
    }
}
