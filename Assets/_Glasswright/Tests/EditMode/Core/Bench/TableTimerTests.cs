using System.Linq;
using Glasswright.Core.Bench.Table;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D11 · o relógio da mesa (HTML: h1, F1, o1, Vs, f.ocioso e t3): conta só montando, sem tela por cima e sem ócio
    /// de 60 s; as ajudas ficam na ordem, sem repetir; o tempo escrito como o t3.
    /// </summary>
    public sealed class TableTimerTests
    {
        [Test]
        public void Advance_Assembling_Counts()
        {
            var t = new TableTimer();
            Assert.IsTrue(t.Advance(1.5, false, false, false));
            Assert.AreEqual(1.5, t.Seconds, 1e-9);
        }

        [Test]
        public void Advance_SolderingCompleteOrCovered_DoesNotCount()
        {
            var t = new TableTimer(10);
            Assert.IsFalse(t.Advance(1, true, false, false));
            Assert.IsFalse(t.Advance(1, false, true, false));
            Assert.IsFalse(t.Advance(1, false, false, true));
            Assert.AreEqual(10, t.Seconds);
        }

        [Test]
        public void Advance_AfterSixtySecondsWithoutInput_Stops_UntilTheNextInput()
        {
            var t = new TableTimer();
            t.Advance(60, false, false, false);
            Assert.IsFalse(t.Idle);
            t.Advance(1, false, false, false);
            Assert.IsTrue(t.Idle);
            Assert.IsFalse(t.Advance(5, false, false, false));
            Assert.AreEqual(61, t.Seconds, 1e-9);
            t.NoteInput();
            Assert.IsTrue(t.Advance(1, false, false, false));
            Assert.AreEqual(62, t.Seconds, 1e-9);
        }

        [Test]
        public void Use_KeepsTheOrder_AndNoHelpOnlyWithoutAids()
        {
            var t = new TableTimer();
            Assert.IsTrue(t.NoHelp);
            Assert.IsTrue(t.Use(TableTimer.Magnifier));
            Assert.IsTrue(t.Use(TableTimer.Border));
            Assert.IsFalse(t.Use(TableTimer.Magnifier));
            CollectionAssert.AreEqual(new[] { "lupa", "borda" }, t.Aids.ToArray());
            Assert.IsFalse(t.NoHelp);
        }

        [Test]
        public void Constructor_FromASavedTable_KeepsTimeAndAids()
        {
            var t = new TableTimer(42, new[] { "sugestoes", "sugestoes", "localizador" });
            Assert.AreEqual(42, t.Seconds);
            CollectionAssert.AreEqual(new[] { "sugestoes", "localizador" }, t.Aids.ToArray());
        }

        [TestCase(0, "0 s")]
        [TestCase(41.5, "42 s")]
        [TestCase(-3, "0 s")]
        [TestCase(187, "3 min 07 s")]
        [TestCase(3600, "1 h 00 min")]
        [TestCase(3959.6, "1 h 06 min")]
        public void Format_LikeT3(double seconds, string expected)
        {
            Assert.AreEqual(expected, TableTimer.Format(seconds));
        }
    }
}
