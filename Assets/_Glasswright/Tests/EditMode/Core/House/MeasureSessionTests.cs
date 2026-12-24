using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Glasswright.Core.Windows;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C09 · a medição da janela: prender o instrumento, puxar, soltar e ler, uma cota por vez.
    /// HTML: ln("medicao") (GWres, GWrel, GWprog, GWnivel, GWquick e "Guardar a ficha").
    /// </summary>
    public sealed class MeasureSessionTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState Accepted(string orderId)
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            OrderFlow.Arrive(s, C, orderId);
            MailFlow.ReadNext(s, C);
            return s;
        }

        private static MeasureSession Session(string window, GameState s = null) =>
            new MeasureSession(s ?? Accepted("E01"), C.StainedGlassShape(window));

        // Solta o instrumento com a leitura em cm, depois de segurar o bastante.
        private static MeasureResult ReleaseAt(MeasureSession m, double cm)
        {
            m.Attach();
            m.Pull(m.PositionOf(cm));
            return m.Release(1000, false);
        }

        // V01: 90 × 72 cm; na largura, justa até 0,45 cm e boa até 0,9 cm.
        [TestCase(90.4, MeasureGrade.Exact)]
        [TestCase(89.6, MeasureGrade.Exact)]
        [TestCase(90.8, MeasureGrade.Good)]
        [TestCase(91.0, MeasureGrade.Far)]
        public void Release_OnTheTape_GradesByPercentage(double cm, MeasureGrade grade)
        {
            var r = ReleaseAt(Session("V01"), cm);
            Assert.AreEqual(MeasureOutcome.Read, r.Outcome);
            Assert.AreEqual(grade, r.Grade);
            Assert.AreEqual(cm, r.Reading, 1e-9);
        }

        // V02: a flecha tem 39 cm: 0,5% = 0,195, mas a folga mínima é 0,3 (justa) e 0,6 (boa).
        [TestCase(39.29, MeasureGrade.Exact)]
        [TestCase(39.59, MeasureGrade.Good)]
        [TestCase(39.7, MeasureGrade.Far)]
        public void Release_ShortDimension_HasAMinimumTolerance(double cm, MeasureGrade grade)
        {
            var m = Session("V02");
            ReleaseAt(m, 78);
            ReleaseAt(m, 60);
            Assert.AreEqual(DimensionKind.Rise, m.Current.Kind);
            Assert.AreEqual(39, m.Current.Real);
            Assert.AreEqual(grade, ReleaseAt(m, cm).Grade);
        }

        // V05: raio do compasso em cm: justa a 1, boa a 2.
        [TestCase(1.0, MeasureGrade.Exact)]
        [TestCase(-2.0, MeasureGrade.Good)]
        [TestCase(2.5, MeasureGrade.Far)]
        public void Release_OnTheBeamCompass_GradesInCentimeters(double error, MeasureGrade grade)
        {
            var m = Session("V05");
            foreach (var d in new[] { 0, 1, 2 }) ReleaseAt(m, m.Dimensions[d].Real);
            Assert.AreEqual(MeasuringTool.BeamCompass, m.Current.Tool);
            Assert.AreEqual(grade, ReleaseAt(m, m.Current.Real + error).Grade);
        }

        [Test]
        public void Release_TooFar_KeepsTheStep_AndStepsTheTapeBackTenCentimeters()
        {
            var m = Session("V01");
            var r = ReleaseAt(m, 80);
            Assert.AreEqual(MeasureGrade.Far, r.Grade);
            Assert.IsTrue(r.Short, "faltou");
            Assert.AreEqual(0, m.Step);
            Assert.IsTrue(m.Attached, "o instrumento continua preso");
            Assert.AreEqual(70, m.ReadingAt(m.Position), 1e-9);
            Assert.IsFalse(ReleaseAt(m, 95).Short, "passou");
        }

        [Test]
        public void Release_ThirdTryWithinThreePercent_IsAccepted()
        {
            var m = Session("V01");
            Assert.AreEqual(MeasureGrade.Far, ReleaseAt(m, 92.5).Grade);
            Assert.AreEqual(MeasureGrade.Far, ReleaseAt(m, 92.5).Grade);
            Assert.AreEqual(MeasureGrade.Fair, ReleaseAt(m, 92.5).Grade, "2,5 cm ≤ 3% de 90");
        }

        [Test]
        public void Release_SixthTry_IsAcceptedAnywhere()
        {
            var m = Session("V01");
            for (var i = 0; i < 5; i++) Assert.AreEqual(MeasureGrade.Far, ReleaseAt(m, 60).Grade);
            Assert.AreEqual(MeasureGrade.Fair, ReleaseAt(m, 60).Grade);
            Assert.AreEqual(1, m.Step);
        }

        [Test]
        public void Release_TapOrHalfway_OnlyHints_AndIsNotATry()
        {
            var m = Session("V01");
            m.Attach();
            m.Pull(0.9);
            Assert.AreEqual(MeasureOutcome.HoldAndPull, m.Release(200, false).Outcome, "clique curto");
            Assert.AreEqual(MeasureOutcome.Read, m.Release(200, true).Outcome, "ajustado pelas setas vale");
            m.Pull(0.4);
            Assert.AreEqual(MeasureOutcome.PullFurther, m.Release(1000, false).Outcome);
            m.Pull(0.02);
            Assert.AreEqual(MeasureOutcome.HoldAndPull, m.Release(1000, false).Outcome);
            Assert.AreEqual(1, m.Tries);
        }

        [Test]
        public void Compass_RunsFromAThirdOfTheWidthToPastIt()
        {
            var m = Session("V05");
            foreach (var d in new[] { 0, 1, 2 }) ReleaseAt(m, m.Dimensions[d].Real);
            Assert.AreEqual(0.35 * 57, m.ReadingAt(0), 1e-9);
            Assert.AreEqual(1.25 * 57, m.ReadingAt(1), 1e-9);
            Assert.AreEqual(m.Current.Real, m.ReadingAt(m.TargetPosition), 1e-9);
            Assert.AreEqual(0.9 * 57 / 25, m.HoldSeconds, 1e-9, "25 cm/s");
        }

        [Test]
        public void Gain_SlowsNearTheTarget_AndTheMagnetDoublesEachTry()
        {
            var m = Session("V01");
            m.Attach();
            Assert.AreEqual(2, m.HoldSeconds, 1e-9, "90 cm a 45 cm/s");
            Assert.AreEqual(1, m.Gain(m.PositionOf(80), false, false));
            Assert.AreEqual(0.27, m.Gain(m.PositionOf(85), false, false), 1e-12);
            Assert.AreEqual(5 / 45.0, m.Gain(m.PositionOf(85), true, false), 1e-12);
            Assert.AreEqual(0.27 * 0.6, m.Gain(m.PositionOf(89.5), false, false), 1e-12);
            Assert.AreEqual(0.25, m.Gain(m.PositionOf(80), false, true), 1e-12, "modo fino");
            Assert.AreEqual(1, m.Gain(m.PositionOf(80), true, true), "o modo fino não vale na tecla");
            ReleaseAt(m, 60);
            Assert.AreEqual(0.27 * 0.3, m.Gain(m.PositionOf(89.5), false, false), 1e-12);
            ReleaseAt(m, 60);
            ReleaseAt(m, 60);
            Assert.AreEqual(0.27 * 0.15, m.Gain(m.PositionOf(89.5), false, false), 1e-12);
        }

        [Test]
        public void Tilt_HandOffTheLine_BendsOnlyTheTape_AndReadsLonger()
        {
            var m = Session("V01");
            m.Attach();
            Assert.AreEqual(0, m.TiltFor(18, 400, 1));
            var tilt = m.TiltFor(58, 400, 1);
            Assert.AreEqual(-math.atan(40 / 160.0), tilt, 1e-12);
            m.Pull(1, tilt);
            Assert.IsTrue(m.Bent);
            Assert.AreEqual(90 / math.cos(tilt), m.Reading, 1e-9);
            Assert.IsFalse(m.Touching, "torta não encosta");
            m.Pull(1);
            Assert.IsTrue(m.Touching);
        }

        [Test]
        public void Nudge_MovesOneMillimeter()
        {
            var m = Session("V01");
            m.Attach();
            m.Pull(m.PositionOf(80));
            m.Nudge(1);
            Assert.AreEqual(80.1, m.Reading, 1e-9);
        }

        [Test]
        public void Finish_OnlyAfterEveryDimension_StoresTheGrades()
        {
            var s = Accepted("E01");
            var m = Session("V01", s);
            Assert.IsFalse(m.Finish(out _));
            ReleaseAt(m, 90);
            ReleaseAt(m, 72.6);
            Assert.IsTrue(m.Done);
            Assert.IsTrue(m.Finish(out _));
            Assert.IsTrue(s.Measured);
            Assert.AreEqual(MeasureGrade.Exact, s.MeasureGrades["w"]);
            Assert.AreEqual(MeasureGrade.Good, s.MeasureGrades["h"]);
        }

        [Test]
        public void MeasureAll_WhenTheHouseDoesIt_HasNoSeal()
        {
            var s = Accepted("E01");
            var m = Session("V01", s);
            m.MeasureAll();
            Assert.IsTrue(m.Done);
            Assert.IsTrue(m.Finish(out _));
            Assert.AreEqual(0, s.MeasureGrades.Count, "HTML: tA não grava GWg");
        }

        [Test]
        public void NewDay_AfterDelivery_ForgetsTheMeasure()
        {
            var s = Accepted("E01");
            var m = Session("V01", s);
            ReleaseAt(m, 90);
            ReleaseAt(m, 72);
            m.Finish(out _);
            OrderFlow.Deliver(s, C, "E01");
            DayFlow.NewDay(s, C);
            Assert.IsNull(s.MeasuredDay);
            Assert.AreEqual(0, s.MeasureGrades.Count);
        }
    }
}
