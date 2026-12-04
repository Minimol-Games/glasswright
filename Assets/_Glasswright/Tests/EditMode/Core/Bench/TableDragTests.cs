using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · arrastar a mesa vazia (HTML: pointermove da bancada com Q.vazio): nada anda antes de 4 px; passado o
    /// limiar, a mesa anda tudo desde o ponto em que o botão desceu e depois acompanha o ponteiro.
    /// </summary>
    public sealed class TableDragTests
    {
        [Test]
        public void Move_BelowFourPixels_DoesNotPan()
        {
            var d = new TableDrag();
            d.Begin(new double2(100, 100));
            Assert.AreEqual(double2.zero, d.Move(new double2(102, 103)));
            Assert.IsFalse(d.Moved);
        }

        [Test]
        public void Move_PastFourPixels_PansFromThePressPoint()
        {
            var d = new TableDrag();
            d.Begin(new double2(100, 100));
            d.Move(new double2(102, 102));
            Assert.AreEqual(new double2(4, 0), d.Move(new double2(104, 100)));
            Assert.IsTrue(d.Moved);
            // Depois do limiar, cada passo anda o que o ponteiro andou, mesmo menos de 4 px.
            Assert.AreEqual(new double2(1, -1), d.Move(new double2(105, 99)));
        }

        [Test]
        public void Move_WithoutBegin_DoesNothing()
        {
            var d = new TableDrag();
            Assert.AreEqual(double2.zero, d.Move(new double2(500, 500)));
            d.Begin(new double2(0, 0));
            d.End();
            Assert.AreEqual(double2.zero, d.Move(new double2(500, 500)));
            Assert.IsFalse(d.Active);
        }
    }
}
