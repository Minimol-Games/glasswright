using System.Collections.Generic;
using Glasswright.Framework.Reading;
using NUnit.Framework;

namespace Glasswright.Framework.Tests
{
    /// <summary>
    /// A05 · avanço de leitura: nenhum texto some por tempo; 1º clique completa a digitação, 2º avança; dica depois de
    /// 1,5 s; o aperto que abriu o texto e o 2º clique de um duplo-clique (&lt; 220 ms) não contam; legendas que chegam
    /// durante uma fala esperam a vez (120 ms). HTML: GWLE (app.js L1074).
    /// </summary>
    public sealed class ReadingAdvanceTests
    {
        private sealed class FakeTypewriter : ITypewriter
        {
            public bool Done { get; set; }
            public int Finished { get; private set; }

            public void Finish()
            {
                Done = true;
                Finished++;
            }
        }

        private static ReadingText Dialogue(FakeTypewriter tw, List<string> log) =>
            new ReadingText { Kind = ReadingKind.Dialogue, Typewriter = tw, OnAdvance = () => log.Add("avançou") };

        [Test]
        public void Use_AnotherDevice_ChangesOnlyTheGlyphs()
        {
            var reading = new ReadingAdvance();
            var hint = reading.Hint;
            reading.Use(InputVia.Gamepad);
            Assert.AreEqual(InputVia.Gamepad, reading.LastVia);
            Assert.AreEqual(hint, reading.Hint, "a dica do texto espera o A (GWLE)");
            reading.PointerDown(InputVia.Mouse, 1);
            Assert.AreEqual(InputVia.Mouse, reading.LastVia);
        }

        [Test]
        public void Click_DuringTyping_CompletesThenTheNextClickAdvances()
        {
            var r = new ReadingAdvance();
            var tw = new FakeTypewriter();
            var log = new List<string>();
            r.Open(Dialogue(tw, log), 10);

            r.PointerDown(InputVia.Mouse, 11);
            Assert.IsTrue(r.Click(11), "modal engole o clique");
            Assert.AreEqual(1, tw.Finished);
            Assert.IsNotNull(r.Active);

            r.PointerDown(InputVia.Mouse, 12);
            r.Click(12);
            Assert.IsNull(r.Active);
            CollectionAssert.AreEqual(new[] { "avançou" }, log);
        }

        [Test]
        public void Click_PressThatOpenedTheText_IsIgnored()
        {
            var r = new ReadingAdvance();
            var log = new List<string>();
            r.PointerDown(InputVia.Mouse, 9.9);
            r.Open(Dialogue(new FakeTypewriter { Done = true }, log), 10);

            Assert.IsTrue(r.Click(10.05));
            Assert.IsNotNull(r.Active);
            Assert.IsEmpty(log);
        }

        [Test]
        public void Click_SecondClickOfADoubleClickThatCompletedTyping_IsHeld()
        {
            var r = new ReadingAdvance();
            var tw = new FakeTypewriter();
            r.Open(Dialogue(tw, new List<string>()), 10);

            r.PointerDown(InputVia.Mouse, 11);
            r.Click(11);
            r.PointerDown(InputVia.Mouse, 11.15);
            r.Click(11.15);
            Assert.IsNotNull(r.Active, "< 220 ms depois de completar");

            r.PointerDown(InputVia.Mouse, 11.3);
            r.Click(11.3);
            Assert.IsNull(r.Active);
        }

        [Test]
        public void Click_TextThatFinishedTypingByItself_AdvancesOnFirstClick()
        {
            var r = new ReadingAdvance();
            var tw = new FakeTypewriter();
            r.Open(Dialogue(tw, new List<string>()), 10);
            tw.Done = true;
            r.Tick(12);

            r.PointerDown(InputVia.Mouse, 12.05);
            r.Click(12.05);

            Assert.IsNull(r.Active);
        }

        [Test]
        public void Key_EnterThatOpenedTheText_IsIgnored_AndRepeatsNeverAdvance()
        {
            var r = new ReadingAdvance();
            r.Key(InputVia.Keyboard, 9.9, repeat: false);
            r.Open(Dialogue(new FakeTypewriter { Done = true }, new List<string>()), 10);

            Assert.IsTrue(r.Key(InputVia.Keyboard, 10.5, repeat: true));
            Assert.IsNotNull(r.Active, "Enter segurado desde antes");

            r.Key(InputVia.Keyboard, 11, repeat: false);
            Assert.IsNull(r.Active);
        }

        [Test]
        public void Touch_OtherInput_IgnoredForTheFirst350Milliseconds()
        {
            var r = new ReadingAdvance();
            r.Open(Dialogue(new FakeTypewriter { Done = true }, new List<string>()), 10);

            r.Advance(10.3);
            Assert.IsNotNull(r.Active);
            r.Advance(10.4);
            Assert.IsNull(r.Active);
        }

        [Test]
        public void Caption_NotModal_ClickClosesItAndIsNotSwallowed()
        {
            var r = new ReadingAdvance();
            var log = new List<string>();
            r.Open(new ReadingText { Kind = ReadingKind.Caption, Modal = false, OnAdvance = () => log.Add("fechou") }, 10);

            r.PointerDown(InputVia.Mouse, 11);
            Assert.IsFalse(r.PointerDownSwallowed);
            Assert.IsFalse(r.Click(11), "a ação do jogador segue");
            Assert.IsNull(r.Active);
            CollectionAssert.AreEqual(new[] { "fechou" }, log);
        }

        [Test]
        public void PointerDown_ModalText_IsSwallowed()
        {
            var r = new ReadingAdvance();
            r.Open(Dialogue(new FakeTypewriter(), new List<string>()), 10);

            r.PointerDown(InputVia.Mouse, 11);

            Assert.IsTrue(r.PointerDownSwallowed);
        }

        [Test]
        public void Text_NeverClosesByTime()
        {
            var r = new ReadingAdvance();
            r.Open(Dialogue(new FakeTypewriter { Done = true }, new List<string>()), 10);

            for (var t = 10.0; t < 600; t += 0.12) r.Tick(t);

            Assert.IsNotNull(r.Active);
        }

        [Test]
        public void Hint_AppearsAfterOneAndAHalfSecondsAndFourHundredMillisecondsAfterReading()
        {
            var r = new ReadingAdvance();
            var tw = new FakeTypewriter();
            r.Open(Dialogue(tw, new List<string>()), 10);

            r.Tick(11.6);
            Assert.IsFalse(r.HintVisible, "ainda digitando");
            tw.Done = true;
            r.Tick(11.7);
            Assert.IsFalse(r.HintVisible, "acabou de ler");
            r.Tick(12.2);
            Assert.IsTrue(r.HintVisible);
        }

        [TestCase(InputVia.Mouse, ReadingHint.Click)]
        [TestCase(InputVia.Keyboard, ReadingHint.Enter)]
        [TestCase(InputVia.Gamepad, ReadingHint.ButtonA)]
        [TestCase(InputVia.Touch, ReadingHint.Tap)]
        public void Hint_FollowsTheLastInputDevice(InputVia via, ReadingHint expected)
        {
            var r = new ReadingAdvance();
            if (via == InputVia.Mouse || via == InputVia.Touch) r.PointerDown(via, 1);
            else r.Key(via, 1, false);
            r.Open(Dialogue(new FakeTypewriter { Done = true }, new List<string>()), 10);

            Assert.AreEqual(expected, r.Hint);
        }

        [Test]
        public void Hint_LastTextAndCaption_HaveTheirOwnWords()
        {
            var r = new ReadingAdvance();
            r.Open(new ReadingText { Kind = ReadingKind.Dialogue, Last = true }, 10);
            Assert.AreEqual(ReadingHint.Close, r.Hint);

            r.Open(new ReadingText { Kind = ReadingKind.Caption, Modal = false }, 11);
            Assert.AreEqual(ReadingHint.Caption, r.Hint);
        }

        [Test]
        public void Queue_CaptionArrivingDuringDialogue_OpensOneHundredTwentyMillisecondsAfterItCloses()
        {
            var r = new ReadingAdvance();
            var opened = new List<string>();
            r.Open(Dialogue(new FakeTypewriter { Done = true }, new List<string>()), 10);
            r.Enqueue(() => opened.Add("legenda"));

            r.Close(11);
            r.Tick(11.1);
            Assert.IsEmpty(opened);
            r.Tick(11.13);
            CollectionAssert.AreEqual(new[] { "legenda" }, opened);
        }

        [Test]
        public void Open_WhileAnotherIsActive_SwapsWithoutAdvancingOrRunningTheQueue()
        {
            var r = new ReadingAdvance();
            var log = new List<string>();
            r.Open(Dialogue(new FakeTypewriter(), log), 10);
            r.Enqueue(() => log.Add("fila"));

            var second = new ReadingText { Kind = ReadingKind.Dialogue };
            r.Open(second, 11);
            r.Tick(12);

            Assert.AreSame(second, r.Active);
            Assert.IsEmpty(log);
        }
    }
}
