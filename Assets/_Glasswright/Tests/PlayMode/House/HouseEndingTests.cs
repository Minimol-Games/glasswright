using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// B18, E13 · o fim da demo na loja: o postal da Ada, a faixa, as seis janelas e o obrigado (HTML: NV.checkEnd, NV.cenaFinal e a
    /// tela D01).
    /// </summary>
    public sealed class HouseEndingTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Keyboard _keyboard;
        private Gamepad _gamepad;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
        }

        private IEnumerator Load()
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
            s.CurrentOrder = null;
            s.Day = 14;
            s.GalleryUnlocked = true;
            foreach (var e in _boot.Content.OrderSequence) s.Orders[e] = OrderStage.Delivered;
            s.MailDone = true;
        }

        private IEnumerator Until(System.Func<bool> done)
        {
            for (var i = 0; i < 600 && !done(); i++) yield return null;
            Assert.IsTrue(done());
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SixWindowsLit_PostcardThenBannerThenFinaleThenThanks()
        {
            yield return Load();
            var s = _boot.State;
            var end = _boot.EndingScreen;
            yield return null;
            Assert.IsFalse(end.PostcardShown, "a loja fica quieta por 1 s");
            yield return Until(() => end.PostcardShown);
            Assert.AreEqual(InputLayer.Takeover, _boot.Owner.Top);
            Assert.AreEqual("Estrasburgo · abril de 1907", end.TextOf("fim-postal-lugar"));
            StringAssert.StartsWith("Eu soube das seis janelas", end.TextOf("fim-postal-texto"));
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(end.PostcardShown, "o botão espera 0,9 s");
            yield return new WaitForSecondsRealtime(1);
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(end.PostcardShown);
            Assert.IsTrue(s.FinalPostcardRead);
            Assert.IsFalse(s.End);

            yield return Until(() => _boot.Banner.Shown);
            yield return null;
            Assert.AreEqual("As seis janelas acesas", _boot.Banner.TitleText);
            Assert.AreEqual(.72f, _boot.Banner.TopFraction, .002f, "HTML: Oe.banner(…, \"72%\"), a borda de cima");
            Assert.AreEqual("Enter", _boot.Banner.KeyText, "HTML: He(\"A\") no botão");
            Assert.IsTrue(s.End);
            _boot.Banner.Press();
            Assert.IsTrue(end.FinaleShown);
            Assert.AreEqual(InputLayer.Takeover, _boot.Owner.Top);
            Assert.AreEqual(0, end.LitWindows);
            Press(_keyboard.enterKey);
            yield return new WaitForSecondsRealtime(1);
            Assert.IsTrue(end.FinaleShown, "nada conta antes de 1,5 s");
            Release(_keyboard.enterKey);
            yield return Until(() => end.LitWindows == 1);
            Press(_keyboard.enterKey);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(end.FinaleShown, "pular pede 0,6 s");
            yield return Until(() => end.ThanksShown);
            Release(_keyboard.enterKey);
            Assert.AreEqual("Obrigado por jogar a demo do Glasswright.", end.TextOf("fim-obrigado-texto"));

            yield return new WaitForSecondsRealtime(1);
            yield return Tap(_keyboard.rightArrowKey);
            yield return Tap(_keyboard.spaceKey);
            yield return null;
            Assert.IsFalse(end.ThanksShown);
            Assert.IsNull(_boot.Owner.Top);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.IsFalse(end.PostcardShown || _boot.Banner.Shown, "o fim só vem uma vez");
        }

        [UnityTest]
        public IEnumerator FreeMode_OpensTheGalleryFolder()
        {
            yield return Load();
            _boot.State.End = true;
            var end = _boot.EndingScreen;
            _boot.ShowFinale();
            yield return new WaitForSecondsRealtime(1.6f);
            Press(_gamepad.buttonSouth);
            yield return Until(() => end.ThanksShown);
            Release(_gamepad.buttonSouth);
            yield return new WaitForSecondsRealtime(1);
            yield return Tap(_gamepad.buttonSouth);
            yield return null;
            Assert.IsFalse(end.ThanksShown);
            Assert.IsTrue(_boot.FolderScreen.Shown);
        }

        [UnityTest]
        public IEnumerator OutsideTheShop_TheEndWaits()
        {
            yield return Load();
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.IsFalse(_boot.EndingScreen.PostcardShown);
            _boot.Navigation.Enter(RoomIds.Shop);
            yield return Until(() => _boot.EndingScreen.PostcardShown);
        }
    }
}
