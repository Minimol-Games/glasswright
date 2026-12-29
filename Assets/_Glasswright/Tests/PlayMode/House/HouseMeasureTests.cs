using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Windows;
using Glasswright.UI.House;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// C09 · medir a janela da Lucy com a fita de linho, pelo mouse e pelo teclado: prender, puxar, soltar, ler e guardar
    /// a ficha (HTML: ln("medicao")).
    /// </summary>
    public sealed class HouseMeasureTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Keyboard _keyboard;
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        private string Caption => _boot.Reading.Active?.Body.GetLocalizedString();

        private IEnumerator Open(string orderId = "E01", string measureOption = null)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            yield return null;
            var s = _boot.State;
            s.Sheets.Clear();
            s.Mail.Clear();
            s.Day = 2;
            s.CurrentOrder = orderId;
            s.CurrentKind = OrderKind.City;
            s.Accepted = true;
            s.Orders[orderId] = OrderStage.Accepted;
            if (measureOption != null) s.Options[CraftFlow.OptionId(CraftStage.Measure)] = measureOption;
            _boot.Navigation.OpenScreen(ScreenIds.Map);
            _boot.Navigation.OpenScreen(ScreenIds.Visit);
            var clock = Time.realtimeSinceStartupAsDouble;
            // Três falas, e cada uma pede até dois cliques: completar a digitação e passar adiante (F03).
            for (var i = 0; i < 6 && !_boot.Visit.CanMeasure; i++) _boot.Reading.Advance(clock += 5);
            Assert.IsTrue(_boot.Visit.CanMeasure);
            _boot.VisitRoom.Window.Activate();
            yield return null;
        }

        private Vector2 OnTheLine(double position, float below = 0)
        {
            var m = _boot.Measuring;
            var view = _boot.MeasureView;
            var a = view.LinePoint(m.Current.Kind, false);
            var b = view.LinePoint(m.Current.Kind, true);
            return (Vector2)Camera.main.WorldToScreenPoint(Vector3.LerpUnclamped(a, b, (float)position)) + Vector2.down * below;
        }

        private IEnumerator Click(Vector2 at)
        {
            Move(_mouse.position, at);
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Mouse_PinPullAndRelease_ReadsTheWidth()
        {
            yield return Open();
            Assert.AreEqual(ScreenIds.Measure, _boot.Navigation.Screen, "HTML: \"Medir a janela\" → St.go(\"medicao\")");
            Assert.AreSame(_boot.MeasureView.TapeSpot, _boot.Input.Focused);
            Assert.AreEqual("Prender a ponta da fita", _boot.Input.Focused.Verb.GetLocalizedString(), "0f98fde4");
            Assert.AreEqual(16, Camera.main.fieldOfView, 1e-3, "HTML: H.CAM.med");

            yield return Click(OnTheLine(0));
            Assert.IsTrue(_boot.Measuring.Attached, "o clique na ponta prende a fita");
            Assert.AreEqual("Medir: largura", _boot.Input.Focused.Verb.GetLocalizedString(), "91ea5100");

            // Puxa quase até o canto: 88 cm fica longe e a fita recua 10 cm.
            Move(_mouse.position, OnTheLine(0.02));
            Press(_mouse.leftButton);
            yield return null;
            Assert.IsTrue(_boot.Input.GestureActive);
            Move(_mouse.position, OnTheLine(0.92));
            yield return null;
            Assert.AreEqual(0.9, _boot.Measuring.Position, 0.02, "arrasto relativo, 1 para 1 longe do alvo");
            Assert.AreEqual(0.9f * (float)_boot.Measuring.Position, _boot.MeasureView.Tape.Length, 1e-4, "a fita estica com a mão");
            yield return new WaitForSecondsRealtime(0.3f);
            Release(_mouse.leftButton);
            yield return null;
            Assert.AreEqual(1, _boot.Measuring.Tries);
            Assert.AreEqual(0, _boot.Measuring.Step);
            Assert.AreEqual("Faltou um pouco. Meça de novo, sem pressa.", Caption, "f2d1b853");
            Assert.IsTrue(_boot.Measuring.Attached, "HTML: o instrumento continua onde está");
        }

        [UnityTest]
        public IEnumerator Mouse_HandOffTheLine_BendsTheTape()
        {
            yield return Open();
            _boot.MeasureView.TapeSpot.Activate();
            Move(_mouse.position, OnTheLine(0.02));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Move(_mouse.position, OnTheLine(0.7, Screen.height * 0.1f));
            yield return null;
            Assert.IsTrue(_boot.Measuring.Bent, "HTML: n.GWnivel, mais de 18 px fora da linha");
            var tilt = Mathf.DeltaAngle(0, _boot.MeasureView.Tape.transform.localEulerAngles.z);
            Assert.Less(tilt, -1, "a fita desce com a mão");
            Move(_mouse.position, OnTheLine(0.7));
            yield return null;
            Assert.IsFalse(_boot.Measuring.Bent);
            Release(_mouse.leftButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Keyboard_HoldEnterAndArrows_ThenAShortTapOnlyHints()
        {
            yield return Open();
            Press(_keyboard.enterKey);
            yield return null;
            Release(_keyboard.enterKey);
            yield return null;
            Assert.IsTrue(_boot.Measuring.Attached, "Enter prende a ponta");
            Press(_keyboard.enterKey);
            yield return null;
            Release(_keyboard.enterKey);
            yield return null;
            Assert.AreEqual("Segure e puxe a fita.", Caption, "5785afe8");
            Press(_keyboard.enterKey);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.Greater(_boot.Measuring.Position, 0.1, "HTML: 45 cm/s em 90 cm");
            var before = _boot.Measuring.Tries;
            Press(_keyboard.rightArrowKey);
            yield return null;
            Release(_keyboard.rightArrowKey);
            yield return null;
            Release(_keyboard.enterKey);
            yield return null;
            Assert.AreEqual("Puxe a fita até o canto da madeira e solte ali.", Caption, "03cf8d11, antes da metade");
            Assert.AreEqual(before, _boot.Measuring.Tries, "a dica não é tentativa");
        }

        [UnityTest]
        public IEnumerator BothDimensions_ThenKeepTheCard_GoesBackToTheShop()
        {
            yield return Open();
            foreach (var next in new[] { 1, 2 })
            {
                _boot.MeasureView.TapeSpot.Activate();
                Move(_mouse.position, OnTheLine(0));
                yield return null;
                Press(_mouse.leftButton);
                yield return null;
                _boot.Measuring.Pull(1); // a mão certa no canto
                yield return new WaitForSecondsRealtime(0.3f);
                Release(_mouse.leftButton);
                yield return null;
                Assert.AreEqual(next, _boot.Measuring.Step);
                Assert.AreEqual("Bem no canto. A Ada ia gostar dessa.", Caption, "0a77e3cb");
                Assert.IsFalse(_boot.State.Measured, "o soltar não guarda a ficha sozinho (HTML: n.GWsup)");
            }
            Assert.AreEqual("Guardar a ficha", _boot.Input.Focused.Verb.GetLocalizedString(), "bedda6d0");
            yield return Click(new Vector2(Screen.width * 0.2f, Screen.height * 0.3f));
            Assert.IsTrue(_boot.State.Measured);
            Assert.AreEqual(OrderStage.Measured, _boot.State.Orders["E01"]);
            Assert.AreEqual(MeasureGrade.Exact, _boot.State.MeasureGrades["h"]);
            Assert.IsNull(_boot.Navigation.Screen, "HTML: St.go(\"frente\", { from: \"porta\" })");
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current);
        }

        [UnityTest]
        public IEnumerator SecondMeasure_AdasNote_OpensTheOptions()
        {
            yield return Open("E01", "automatica");
            _boot.State.StageRepeats[CraftStage.Measure.ToString()] = 1;
            for (var i = 0; i < 600 && _boot.Input.Focused?.Verb?.GetLocalizedString() != "Guardar a ficha"; i++) yield return null;
            _boot.Input.Focused.Activate();
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current);
            Assert.IsFalse(_boot.State.CraftNoteShown, "sair durante a espera não perde o bilhete");
            yield return new WaitForSecondsRealtime(4.3f);
            Assert.IsTrue(_boot.Confirm.Shown, "HTML: Bt(4, NV.conf)");
            StringAssert.Contains("Se a medi\u00E7\u00E3o cansar a m\u00E3o", _boot.Confirm.Text);
            Assert.AreEqual("Abrir Op\u00E7\u00F5es", _boot.Confirm.OkText);
            Assert.IsTrue(_boot.State.CraftNoteShown);
            yield return new WaitForSecondsRealtime(0.5f);
            _boot.Confirm.MoveFocus();
            if (_boot.Confirm.FocusIndex != 0) _boot.Confirm.MoveFocus();
            _boot.Confirm.PressFocused();
            Assert.IsTrue(_boot.OptionsScreen.Shown);
            Assert.AreEqual(0, _boot.OptionsScreen.Page.Tab, "HTML: aba Of\u00EDcio");
        }

        // Mede a cota da vez com a mão certa e devolve o passo seguinte.
        private IEnumerator MeasureRight()
        {
            var m = _boot.Measuring;
            _boot.MeasureView.Spot(m.Current.Tool).Activate();
            yield return null;
            Move(_mouse.position, OnTheLine(m.Position));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Assert.IsTrue(_boot.Input.GestureActive, "o instrumento se pega na ponta: " + m.Current.Tool);
            m.Pull(m.TargetPosition);
            yield return new WaitForSecondsRealtime(0.3f);
            Release(_mouse.leftButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ElleryArch_TheRuleUnfoldsUpToTheTop()
        {
            yield return Open("E02");
            var view = _boot.MeasureView;
            yield return MeasureRight();
            yield return MeasureRight();
            Assert.AreEqual(DimensionKind.Rise, _boot.Measuring.Current.Kind);
            Assert.IsTrue(view.Rule.gameObject.activeInHierarchy, "HTML: reg.visible = q.inst === \"regua\"");
            Assert.IsFalse(view.Tape.gameObject.activeInHierarchy);
            Assert.AreEqual("Prender o pé da régua na corda", _boot.Input.Focused.Verb.GetLocalizedString(), "0caa7736");

            yield return Click(OnTheLine(0));
            Assert.AreEqual("Medir a flecha", _boot.Input.Focused.Verb.GetLocalizedString(), "6c3cfb37");
            Move(_mouse.position, OnTheLine(0));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Move(_mouse.position, OnTheLine(0.3));
            yield return new WaitForSecondsRealtime(0.3f);
            var rise = _boot.Measuring.Current.Real / 100f;
            Assert.AreEqual(0.3f * rise, view.Rule.Length, 0.02f, "a régua desdobra com a mão");
            Release(_mouse.leftButton);
            yield return null;
            Assert.AreEqual("Desdobre a régua até o vértice do arco e solte ali.", Caption, "63cc2171");

            Press(_mouse.leftButton);
            yield return null;
            _boot.Measuring.Pull(1);
            yield return new WaitForSecondsRealtime(0.3f);
            Release(_mouse.leftButton);
            yield return null;
            Assert.IsTrue(_boot.Measuring.Done, "HTML: arco = largura, nascente e flecha");
        }

        [UnityTest]
        public IEnumerator IreneLancet_TheCompassDrawsTheChalkOnTheStone()
        {
            yield return Open("E05");
            var view = _boot.MeasureView;
            for (var i = 0; i < 3; i++) yield return MeasureRight();
            var m = _boot.Measuring;
            Assert.AreEqual(DimensionKind.Radius, m.Current.Kind);
            Assert.IsTrue(view.Compass.gameObject.activeInHierarchy);
            Assert.IsFalse(view.Rule.gameObject.activeInHierarchy);
            Assert.AreEqual("Pousar a ponta seca na corda", _boot.Input.Focused.Verb.GetLocalizedString(), "d95612dc");
            Assert.IsFalse(view.Compass.OnTheStone);

            yield return Click(OnTheLine(0));
            Assert.AreEqual("Medir o raio", _boot.Input.Focused.Verb.GetLocalizedString(), "4440e3a4");
            var before = view.Compass.Radius;
            Move(_mouse.position, OnTheLine(0));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Move(_mouse.position, OnTheLine(0.5));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(0.3, m.Position, 0.02, "HTML: ganho 0,6 no compasso");
            Assert.Greater(view.Compass.Radius, before);
            Release(_mouse.leftButton);
            yield return null;
            Assert.AreEqual("O giz ficou curto. Corra a ponta seca de novo, sem pressa.", Caption, "28ba22ad");

            // O compasso recuou: pega-se a ponta seca onde ela está agora.
            Move(_mouse.position, OnTheLine(m.Position));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            m.Pull(m.TargetPosition);
            yield return new WaitForSecondsRealtime(0.3f);
            Release(_mouse.leftButton);
            yield return null;
            Assert.IsTrue(m.Done, "HTML: ogiva = largura, nascente, flecha e raio");
        }

        [UnityTest]
        public IEnumerator TheHouseMeasures_NotesEverythingByItself()
        {
            yield return Open(measureOption: "automatica");
            Assert.AreEqual("Anotar as medidas (a casa faz)", _boot.Input.Focused.Verb.GetLocalizedString(), "48743fdc");
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.IsTrue(_boot.Measuring.Done);
            Assert.AreEqual("Medida anotada: 90 × 72 cm.", Caption, "3b1fe73c");
        }

        [UnityTest]
        public IEnumerator Lens_FollowsTheHand_AndLeavesWithTheScreen()
        {
            yield return Open();
            var lens = Object.FindAnyObjectByType<MeasureLensView>();
            Assert.IsTrue(lens.Shown, "HTML: n.place → B0(0)");
            Assert.AreEqual("0 cm", lens.ValueText);
            Assert.AreEqual("largura", lens.NameText);
            _boot.MeasureView.TapeSpot.Activate();
            Move(_mouse.position, OnTheLine(0.02));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Move(_mouse.position, OnTheLine(0.72));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(_boot.Measuring.Reading.ToString("0") + " cm", lens.ValueText);
            Assert.AreEqual("", lens.MissText);
            Release(_mouse.leftButton);
            yield return null;
            Assert.AreEqual("faltou ›", lens.MissText, "HTML: o risco de lápis da tentativa anterior");
            _boot.GoBack();
            yield return null;
            yield return null;
            Assert.IsFalse(lens.Shown);
        }

        private void ReadAt(double centimeters)
        {
            // Solta pela sessão, com o aviso da casa, sem depender do pixel do mouse.
            var m = _boot.Measuring;
            m.Attach();
            m.Pull(m.PositionOf(centimeters));
            _boot.OnMeasureReleased(m.Release(500, false));
        }

        [UnityTest]
        public IEnumerator Card_FillsInAsYouMeasure_WithTheSeals()
        {
            yield return Open();
            var card = Object.FindAnyObjectByType<MeasureCardView>();
            Assert.IsTrue(card.Shown);
            Assert.AreEqual("JANELA · PADARIA DA LUCY", card.TitleText);
            Assert.AreEqual("?", card.ValueText(0));
            Assert.AreEqual("Sem pressa. Dá para conferir de novo.", card.FooterText, "b01fc4e7");

            ReadAt(89.2);
            Assert.AreEqual("89,2", card.ValueText(0), "HTML: o número lido entra a lápis");
            Assert.AreEqual("", card.SealText);
            yield return new WaitForSecondsRealtime(0.7f);
            Assert.AreEqual("90 cm", card.ValueText(0), "e o certo a tinta por cima");
            Assert.AreEqual("±1%", card.PrecisionText(0));
            Assert.AreEqual("±1% · BOA MEDIDA", card.SealText, "4ff4254e");

            ReadAt(72);
            Assert.AreEqual("72 cm", card.ValueText(1));
            Assert.AreEqual("· ±0,5%", card.PrecisionText(1));
            Assert.AreEqual("±0,5% · MEDIDA JUSTA", card.SealText, "632108e0");
            Assert.AreEqual("", card.SumText, "sem arco não há soma");
            StringAssert.EndsWith("Guardar a ficha · vai para o caderno e para a oficina", card.FooterText);
            yield return null;
            Assert.IsNull(_boot.Captions.CurrentLabel, "HTML: G0(), sem etiqueta");
            CollectionAssert.Contains(_boot.Controls.PillTexts, "Enter Guardar a ficha");
            Assert.IsTrue(_boot.Controls.OnTheLeft, "HTML: #pills.left");
            _boot.MeasureView.KeepSpot.Activate();
            yield return null;
            yield return null;
            Assert.IsFalse(card.Shown);
        }

        [UnityTest]
        public IEnumerator Card_PointedArch_AddsUpTheHeight_AndNamesTheArch()
        {
            yield return Open("E05");
            var card = Object.FindAnyObjectByType<MeasureCardView>();
            var dims = _boot.Measuring.Dimensions;
            foreach (var d in dims) ReadAt(d.Real);
            Assert.AreEqual($"{dims[1].Real} + {dims[2].Real} = {dims[1].Real + dims[2].Real} de altura|ogiva · raio 57", card.SumText);
            Assert.AreEqual("±1 CM · MEDIDA JUSTA", card.SealText, "o compasso lê em cm");
        }

        [UnityTest]
        public IEnumerator Back_GoesToTheVisit_AndTheTapeLeavesTheWindow()
        {
            yield return Open();
            _boot.GoBack();
            yield return null;
            Assert.AreEqual(ScreenIds.Visit, _boot.Navigation.Screen, "HTML: backTo \"visita\"");
            Assert.IsFalse(_boot.MeasureView.Tape.gameObject.activeInHierarchy);
        }
    }
}
