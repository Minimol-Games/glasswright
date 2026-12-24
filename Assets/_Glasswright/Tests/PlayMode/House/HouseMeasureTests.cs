using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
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
            for (var i = 0; i < 3; i++) _boot.Reading.Advance(clock += 5);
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
        public IEnumerator TheHouseMeasures_NotesEverythingByItself()
        {
            yield return Open(measureOption: "automatica");
            Assert.AreEqual("Anotar as medidas (a casa faz)", _boot.Input.Focused.Verb.GetLocalizedString(), "48743fdc");
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.IsTrue(_boot.Measuring.Done);
            Assert.AreEqual("Medida anotada: 90 × 72 cm.", Caption, "3b1fe73c");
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
