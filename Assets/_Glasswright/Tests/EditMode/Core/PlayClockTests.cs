using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests
{
    /// <summary>A11 · o tempo de jogo não conta a pausa de mais de um minuto (HTML: notarEntrada, _descarregar, r8).</summary>
    public sealed class PlayClockTests
    {
        private readonly GameState _s = new GameState();
        private readonly PlayClock _clock = new PlayClock();

        [SetUp]
        public void SetUp()
        {
            _s.PlaySeconds = 0;
            _clock.NoteInput(_s);
            _s.PlaySeconds = 0;
        }

        [Test]
        public void NoteInput_WithinAMinute_CountsTheWait()
        {
            _clock.Pass(59);
            _clock.NoteInput(_s);

            Assert.AreEqual(59, _s.PlaySeconds, 1e-9);
        }

        [Test]
        public void NoteInput_AfterAMinuteStill_DropsTheWholePause()
        {
            _clock.Pass(40);
            _clock.Pass(30);
            _clock.NoteInput(_s);
            Assert.AreEqual(0, _s.PlaySeconds, 1e-9);

            _clock.Pass(5);
            _clock.NoteInput(_s);
            Assert.AreEqual(5, _s.PlaySeconds, 1e-9);
        }

        [Test]
        public void Collect_BeforeSaving_CountsOnce()
        {
            _clock.Pass(10);
            _clock.Collect(_s);
            _clock.Collect(_s);

            Assert.AreEqual(10, _s.PlaySeconds, 1e-9);
        }
    }
}
