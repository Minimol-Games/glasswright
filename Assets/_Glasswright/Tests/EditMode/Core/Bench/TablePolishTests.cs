using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D07 · o polimento na mesa (HTML: ftq_polir e ftq_temPolir): o pano pelo ponteiro, a passada rápida de 1,7 s em
    /// 7 linhas, o fim a 90%, a dica que some a 35%, o pular, o selo e a saída de ,35 s.
    /// </summary>
    public sealed class TablePolishTests
    {
        private static PolishDust Dust() =>
            new PolishDust(HtmlWindows.Get("V04"), CutKind.Classic, new List<PolishPoint>());

        private static void Zigzag(TablePolish polish, PolishDust dust)
        {
            for (double y = 20; y < dust.Height && !polish.Finished; y += 40)
            {
                polish.Press(new double2(0, y));
                for (double x = 0; x <= dust.Width && !polish.Finished; x += 15) polish.Move(new double2(x, y));
                polish.Release();
            }
        }

        [TestCase(PolishMode.Gesture, false, true)]
        [TestCase(PolishMode.Quick, false, true)]
        [TestCase(PolishMode.Skip, false, false)]
        [TestCase(PolishMode.Gesture, true, false)]
        public void Applies_ByModeAndAssembleOnly(PolishMode mode, bool assembleOnly, bool expected)
        {
            // HTML: ftq_temPolir = !f.soMontar() && oficio.polimento !== "pular".
            Assert.AreEqual(expected, TablePolish.Applies(mode, assembleOnly));
        }

        [Test]
        public void QuickPoint_SweepsSevenRowsBackAndForth()
        {
            // HTML: lin = 7, y = (floor(k·7) + ,5)/7·H, x vai e volta pela fração da linha.
            var p0 = TablePolish.QuickPoint(0, 700, 700);
            Assert.AreEqual(0, p0.x, 1e-9);
            Assert.AreEqual(50, p0.y, 1e-9);
            var p1 = TablePolish.QuickPoint(1.5 / 7, 700, 700);
            Assert.AreEqual(350, p1.x, 1e-9);
            Assert.AreEqual(150, p1.y, 1e-9);
            var p2 = TablePolish.QuickPoint(1.25 / 7, 700, 700);
            Assert.AreEqual(525, p2.x, 1e-9, "a linha ímpar volta");
        }

        [Test]
        public void Gesture_BrushTo90Percent_FinishesWithSeal()
        {
            var dust = Dust();
            var polish = new TablePolish(dust, PolishMode.Gesture, false, false);
            PolishSeal? seal = null;
            var skipped = true;
            polish.Ended += (s, k) => { seal = s; skipped = k; };
            Assert.IsTrue(polish.HintVisible);

            Zigzag(polish, dust);

            Assert.IsTrue(polish.Finished);
            Assert.GreaterOrEqual(dust.Progress, .9);
            Assert.IsFalse(skipped);
            Assert.IsTrue(polish.Polished);
            Assert.AreEqual(dust.CornersClean ? PolishSeal.Corners : PolishSeal.Clean, seal);
            Assert.IsFalse(polish.HintVisible);
        }

        [Test]
        public void Hint_HidesAfter35Percent()
        {
            // HTML: r.prog > ,35 → dica.classList.add("some"); a dica fica até tirar parte do pó (v10.2).
            var dust = Dust();
            var polish = new TablePolish(dust, PolishMode.Gesture, false, false);
            polish.Press(new double2(100, 100));
            Assert.IsTrue(polish.HintVisible);
            for (double y = 20; y < dust.Height && dust.Progress <= .35; y += 40)
                for (double x = 0; x <= dust.Width && dust.Progress <= .35; x += 15) polish.Move(new double2(x, y));
            Assert.IsFalse(polish.HintVisible);
        }

        [TestCase(PolishMode.Gesture)]
        [TestCase(PolishMode.Quick)]
        public void SkipButton_ShowsUntilTheEnd(PolishMode mode)
        {
            // HTML: o botão "Pular polimento" entra com o pó (no rápido também) e sai no fim (pular.remove()).
            var polish = new TablePolish(Dust(), mode, true, false);
            Assert.IsTrue(polish.SkipVisible);
            Assert.IsTrue(polish.ReducedMotion);
            polish.Skip();
            Assert.IsFalse(polish.SkipVisible);
            Assert.IsFalse(new TablePolish(Dust(), mode, false, false).ReducedMotion);
        }

        [Test]
        public void Move_WithoutPress_DoesNothing()
        {
            var dust = Dust();
            var polish = new TablePolish(dust, PolishMode.Gesture, false, false);
            polish.Move(new double2(200, 300));
            Assert.AreEqual(0, dust.Progress, 1e-12);
        }

        [Test]
        public void Skip_EndsWithoutSealAndNotPolished()
        {
            var polish = new TablePolish(Dust(), PolishMode.Gesture, false, false);
            PolishSeal? seal = null;
            var skipped = false;
            polish.Ended += (s, k) => { seal = s; skipped = k; };
            polish.Skip();
            Assert.IsTrue(polish.Finished);
            Assert.IsTrue(skipped);
            Assert.AreEqual(PolishSeal.None, seal);
            Assert.IsFalse(polish.Polished);
        }

        [Test]
        public void Quick_RunsFor1_7Seconds_NoSeal()
        {
            // HTML: rápido, a casa passa o pano em 1,7 s e não há selo.
            var dust = Dust();
            var polish = new TablePolish(dust, PolishMode.Quick, false, false);
            PolishSeal? seal = null;
            polish.Ended += (s, k) => seal = s;
            Assert.IsFalse(polish.HintVisible, "o rápido não mostra a dica");
            for (var i = 0; i < 101; i++) polish.Update(1 / 60.0);
            Assert.IsFalse(polish.Finished);
            Assert.Greater(dust.Progress, 0);
            for (var i = 0; i < 2 && !polish.Finished; i++) polish.Update(1 / 60.0);
            Assert.IsTrue(polish.Finished);
            Assert.AreEqual(PolishSeal.None, seal);
            Assert.IsTrue(polish.Polished);
        }

        [Test]
        public void Close_AfterFade_OrAtOnceWithReducedMotion()
        {
            // HTML: opacidade a 0 em ,35 s e o canvas sai aos 380 ms; com o movimento reduzido, na hora.
            var polish = new TablePolish(Dust(), PolishMode.Gesture, false, false);
            var closed = 0;
            polish.Closed += () => closed++;
            polish.Skip();
            polish.Update(.37);
            Assert.AreEqual(0, closed);
            Assert.AreEqual(1, polish.FadeProgress, 1e-9);
            polish.Update(.02);
            Assert.AreEqual(1, closed);

            var reduced = new TablePolish(Dust(), PolishMode.Gesture, true, false);
            var closedReduced = 0;
            reduced.Closed += () => closedReduced++;
            reduced.Skip();
            Assert.AreEqual(1, closedReduced);
        }
    }
}
