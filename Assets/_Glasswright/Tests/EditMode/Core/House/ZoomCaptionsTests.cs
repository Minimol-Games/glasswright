using System;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C01 · o que as legendas de perto da placa e do calendário dizem (HTML: ge.st placa e cal, caption).</summary>
    public sealed class ZoomCaptionsTests
    {
        [Test]
        public void Sign_NoOrderNoGlass_IsThePlainSign()
        {
            var c = ZoomCaptions.Sign(new GameState());
            Assert.IsFalse(c.OrderInProgress);
            Assert.IsFalse(c.GlassComing);
        }

        [Test]
        public void Sign_OrderInProgressAndGlassOrdered_SaysBoth()
        {
            var s = new GameState { CurrentOrder = "E01" };
            s.Glass = new GlassState { Ordered = new GlassAmounts().Set("az", 0.2) };

            var c = ZoomCaptions.Sign(s);

            Assert.IsTrue(c.OrderInProgress, "de.cur");
            Assert.IsTrue(c.GlassComing, "de.vid.pedido");
        }

        [Test]
        public void Calendar_DayOne_IsWednesdayTheThirdOfApril()
        {
            var c = ZoomCaptions.Calendar(new GameState { Day = 1 });

            Assert.AreEqual(DayOfWeek.Wednesday, c.Date.DayOfWeek);
            Assert.AreEqual(3, c.Date.Day);
            Assert.AreEqual(4, c.Date.Month);
            Assert.IsNull(c.OrderInProgress);
        }

        [Test]
        public void Calendar_DayThree_SkipsTheWeekend_AndNamesTheOrder()
        {
            // Dia 1 = qua 03/04; dia 3 = sex 05/04; dia 4 = seg 08/04 (B01).
            var c = ZoomCaptions.Calendar(new GameState { Day = 4, CurrentOrder = "E02" });

            Assert.AreEqual(new DateTime(1907, 4, 8), c.Date);
            Assert.AreEqual("E02", c.OrderInProgress);
        }
    }
}
