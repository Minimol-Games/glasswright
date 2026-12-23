using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.House;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// C18, E12 · a placa "Fechado" vira o dia: a legenda, o cartão do dia com a folha do calendário e a data, e a loja
    /// de manhã com a legenda da manhã (HTML: NV.vidCloseDay → NV.virarDia, NV.dayCard, NV.manhaLegenda).
    /// </summary>
    public sealed class HouseDayCardTests : InputTestFixture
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
        public IEnumerator Sign_TurnsTheDay_ShowsTheDayCard_AndOpensTheShopInTheMorning()
        {
            yield return LoadScene();
            _boot.State.Hour = 2;
            _boot.House.Find(RoomIds.Shop).Station("placa").Activate();
            yield return null;
            CollectionAssert.AreEqual(new[] { "Enter Virar a placa: Fechado", "Esc Voltar" },
                _boot.Controls.PillTexts.ToArray(), "HTML: placa.verbo");

            _boot.Navigation.Enter(RoomIds.Workshop); // a virada volta à loja de qualquer cômodo
            yield return null;
            _boot.CloseDay();
            yield return null;
            var card = _boot.DayCardScreen;
            Assert.IsTrue(card.Shown, "o cartão do dia aparece");
            Assert.AreEqual(2, _boot.State.Day, "o dia virou");
            Assert.AreEqual("4", card.NumberText, "a folha do dia 2 é 4 de abril");
            StringAssert.Contains("4 de abril", card.DateText);
            Assert.AreEqual("Fechado por hoje. A luz baixa, a oficina descansa.",
                _boot.Reading.Active?.Body.GetLocalizedString(), "HTML: placa.fechar");

            card.Press();
            Assert.IsTrue(card.Shown, "o toque só vale depois de 350 ms");
            yield return new WaitForSecondsRealtime(DayCardViewDelay);
            Assert.IsTrue(card.TapShown, "a dica de toque aparece em 1,5 s");
            card.Press();
            yield return null;
            Assert.IsFalse(card.Shown);
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current, "de manhã, na loja");
            Assert.AreEqual(0, _boot.State.Hour, "manhã");

            yield return new WaitForSecondsRealtime(0.8f);
            StringAssert.StartsWith("Manhã nova.", _boot.Reading.Active?.Body.GetLocalizedString(),
                "HTML: NV.manhaLegenda");
        }

        [UnityTest]
        public IEnumerator DayCardLine_CountsTheMorningMail_AndTheMondayLine()
        {
            yield return LoadScene();
            var s = _boot.State;
            var before = s.Mail.ToList();
            s.Mail.Add(new Glasswright.Core.State.MailItem { Kind = Glasswright.Core.State.MailKind.Payment });
            s.Mail.Add(new Glasswright.Core.State.MailItem { Kind = Glasswright.Core.State.MailKind.Payment });
            s.Mail.Add(Glasswright.Core.State.MailItem.LetterFrom("hale"));
            Assert.AreEqual("No correio: 2 vales, 1 cartão", _boot.DayCardLine(before));

            s.Day = 4; // segunda, 8 de abril, depois do primeiro fim de semana (NV.fdsLinha)
            Assert.AreEqual("O fim de semana passou na beira do mar.\nNo correio: 2 vales, 1 cartão",
                _boot.DayCardLine(before));
        }

        private const float DayCardViewDelay = 1.6f;
    }
}
