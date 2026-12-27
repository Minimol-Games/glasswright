using Glasswright.Framework.Reading;
using NUnit.Framework;

namespace Glasswright.Framework.Tests
{
    /// <summary>F03 · a digitação da fala (HTML: GWJUICE.digita, 45 letras por segundo).</summary>
    public sealed class SpeechTypewriterTests
    {
        [Test]
        public void Tick_ShowsTheLettersOfTheElapsedTime_AndEnds()
        {
            var tw = new SpeechTypewriter("abcdefghij", 10, 100);
            Assert.AreEqual("<alpha=#00>abcdefghij", tw.VisibleText);
            tw.Tick(100.35);
            Assert.AreEqual("abc<alpha=#00>defghij", tw.VisibleText);
            Assert.IsFalse(tw.Done);
            tw.Tick(101);
            Assert.AreEqual("abcdefghij", tw.VisibleText);
            Assert.IsTrue(tw.Done);
        }

        [Test]
        public void Finish_ShowsTheRestAtOnce()
        {
            var tw = new SpeechTypewriter("abcdefghij", 10, 0);
            tw.Finish();
            Assert.IsTrue(tw.Done);
            Assert.AreEqual("abcdefghij", tw.VisibleText);
        }

        [Test]
        public void SetText_InAnotherLanguage_KeepsThePace()
        {
            var tw = new SpeechTypewriter("abcdefghij", 10, 0);
            tw.Tick(0.45);
            tw.SetText("zyxwvu");
            Assert.AreEqual("zyxw<alpha=#00>vu", tw.VisibleText);
        }

        [Test]
        public void Tick_EmptyText_IsDone()
        {
            var tw = new SpeechTypewriter("", 45, 0);
            tw.Tick(0);
            Assert.IsTrue(tw.Done);
        }
    }
}
