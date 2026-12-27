using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Core.State;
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
    /// E11 · a pausa da casa: Esc na loja e a pílula da Pausa abrem; a linha do saldo, do nome na cidade e da data;
    /// Controles abre a ajuda; Caderno leva ao caderno; Arrumar a oficina conserta e avisa; Esc fecha (HTML: #gwPause,
    /// NV.pause).
    /// </summary>
    public sealed class HousePauseTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            Assert.IsNotNull(_boot, "cena da casa sem o bootstrap");
            yield return null;
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EscInTheShop_OpensThePause_AndEscCloses()
        {
            yield return LoadScene();
            _boot.State.Coins = 25;
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current);

            yield return Tap(_keyboard.escapeKey);
            var pause = _boot.Pause;
            Assert.IsTrue(pause.Shown, "HTML: Esc na loja abre a pausa");
            Assert.AreEqual("Pausa", pause.TitleText);
            Assert.AreEqual("25 xelins <color=#9A7432><b>\u00B7</b></color> Nome na cidade: Aprendiz "
                + "<color=#9A7432><b>\u00B7</b></color> 3 de abril", pause.MetaText);
            Assert.AreEqual("Continuar", pause.ButtonText(0));
            Assert.AreEqual("Caderno", pause.ButtonText(1));
            Assert.AreEqual("Algo travou? Arrumar a oficina", pause.ButtonText(2));
            Assert.AreEqual("Controles", pause.ButtonText(3));
            Assert.AreEqual("Op\u00E7\u00F5es", pause.ButtonText(6));
            Assert.AreEqual("Sair \u00E9 seguro. O jogo salva sozinho.", pause.SafeText);
            Assert.AreEqual(0, pause.FocusIndex, "o foco começa no Continuar");
            Assert.IsFalse(pause.HelpShown);

            yield return Tap(_keyboard.upArrowKey);
            Assert.AreEqual(3, pause.FocusIndex, "as setas andam em roda");
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(pause.HelpShown, "Controles abre a ajuda sem fechar");
            Assert.IsTrue(pause.Shown);
            StringAssert.Contains("<b>Esc</b>", pause.HelpText);

            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(pause.Shown);
            yield return null;
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current, "o Esc que fechou não chega à casa");
            Assert.IsNull(_boot.Owner.Top);
        }

        [UnityTest]
        public IEnumerator PausePill_Opens_NotebookAndTidy()
        {
            yield return LoadScene();
            Assert.AreEqual("Pausa", _boot.Status.PauseText);
            _boot.Status.ClickPause();
            Assert.IsTrue(_boot.Pause.Shown, "HTML: #gwPauseBtn");

            _boot.Pause.Press(1);
            Assert.IsFalse(_boot.Pause.Shown);
            Assert.AreSame(_boot.House.Find(RoomIds.Shop).Station("cad"), _boot.Input.Focused, "HTML: St.go(\"caderno\")");
            Assert.IsTrue(_boot.Notebook.Shown, "o caderno abre de fato");
            yield return null;
            yield return null;
            _boot.Notebook.Close();
            yield return null;
            yield return null;

            _boot.State.Accepted = true;
            _boot.State.Prestige = 25;
            _boot.Status.ClickPause();
            StringAssert.Contains("Nome na cidade: Oficial de vitrais", _boot.Pause.MetaText);
            _boot.Pause.Press(2);
            Assert.IsFalse(_boot.Pause.Shown);
            var active = _boot.Reading.Active;
            Assert.IsNotNull(active, "a legenda da oficina arrumada");
            Assert.AreEqual("Oficina arrumada, tudo no lugar. Se ainda n\u00E3o der para seguir, vire a placa e feche o dia.",
                active.Body.GetLocalizedString());
        }
    }
}
