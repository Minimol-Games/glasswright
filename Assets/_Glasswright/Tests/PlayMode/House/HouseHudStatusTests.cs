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
        public IEnumerator Nail_ListsWhatIsPaidAndNotHere()
        {
            yield return LoadScene();
            var nail = _boot.Nail;
            var s = _boot.State;
            s.Day = 3; // sexta: "amanhã" vira segunda
            s.Pending.Add(new PendingPayment { OrderId = "E01" });
            s.PackagesMailed.Add("lupa");
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsFalse(nail.Shown, "HTML: body.gwHudCedo esconde o prego");

            s.Accepted = true;
            yield return null;
            Assert.IsTrue(nail.Shown);
            Assert.AreEqual(2, nail.Count);
            Assert.AreEqual("Pacote · no correio", nail.TagText(0));
            Assert.IsTrue(nail.TagArrived(0));
            Assert.AreEqual("Vale · segunda", nail.TagText(1));
            Assert.IsFalse(nail.TagArrived(1));

            s.Pending.Clear();
            s.PackagesMailed.Clear();
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsFalse(nail.Shown, "nada a caminho: sem prego");
        }

        [UnityTest]
        public IEnumerator Pills_FollowTheLanguage()
        {
            yield return LoadScene();
            yield return null;
            var pills = Object.FindAnyObjectByType<Glasswright.UI.Hud.HudControlsView>();
            CollectionAssert.Contains(pills.PillTexts, "Y Caderno");
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("en");
            yield return null;
            yield return null;
            CollectionAssert.DoesNotContain(pills.PillTexts, "Y Caderno", "a dica trocou de língua com o resto");
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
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
