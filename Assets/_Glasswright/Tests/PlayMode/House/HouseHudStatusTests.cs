using System.Collections;
using Glasswright.App.House;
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
    /// E10 · o canto do HUD da casa: a lata e a data, escondidas até a primeira encomenda aceita, o cantinho dobrado
    /// com nada pendente e o clique na data que abre o painel do calendário (HTML: #gwHud, #gwCoins, #gwDatePill).
    /// </summary>
    public sealed class HouseHudStatusTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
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

        [UnityTest]
        public IEnumerator Status_HiddenUntilTheFirstOrder_ThenCoinsAndDate()
        {
            yield return LoadScene();
            var status = _boot.Status;
            Assert.IsFalse(status.Shown, "HTML: body.gwHudCedo antes de aceitar");

            _boot.State.Accepted = true;
            _boot.State.Coins = 42;
            _boot.State.Day = 2;
            yield return null;
            Assert.IsTrue(status.Shown);
            Assert.AreEqual("42", status.CountText);
            Assert.AreEqual("xelins", status.UnitText);
            Assert.AreEqual("4 de abril", status.DateText, "HTML: NV.dataTxt(dia).curto");
            Assert.IsTrue(status.Folded, "nada pendente no dia 2 sem encomenda: o cantinho dobra");

            _boot.State.Mail.Add(new MailItem { Kind = MailKind.Payment });
            yield return null;
            Assert.IsFalse(status.Folded, "carta na mesa: há o que fazer");
        }

        [UnityTest]
        public IEnumerator DatePill_OpensTheCalendarPanel()
        {
            yield return LoadScene();
            _boot.State.Accepted = true;
            yield return null;
            _boot.Status.ClickDate();
            yield return null;
            Assert.IsTrue(_boot.Confirm.Shown, "HTML: NV.calPainel");
            StringAssert.StartsWith("<color=#8A6A3A>HOJE</color>", _boot.Confirm.Text);
        }
    }
}
