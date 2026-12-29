using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.Characters;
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
        public IEnumerator Sign_BeforeTheFirstDelivery_OnlyLooks()
        {
            // HTML: placa.actLabel com NV.virarLiberado() falso → "Olhar"; NV.proxDia → a legenda da Lucy.
            yield return LoadScene();
            _boot.House.Find(RoomIds.Shop).Station("placa").Activate();
            yield return null;
            CollectionAssert.AreEqual(new[] { "Enter Olhar", "Esc Voltar" }, _boot.Controls.PillTexts.ToArray());
            _boot.ProposeDayTurn();
            Assert.IsFalse(_boot.Confirm.Shown);
            Assert.AreEqual("A Lucy espera a janela. A folha s\u00F3 vira depois da primeira entrega.",
                _boot.Reading.Active?.Body.GetLocalizedString());
        }

        [UnityTest]
        public IEnumerator Sign_WithUnreadLetters_SendsToTheMail()
        {
            yield return LoadScene();
            _boot.State.Day = 2;
            _boot.State.Mail.Add(new Glasswright.Core.State.MailItem { Kind = Glasswright.Core.State.MailKind.Payment });
            _boot.ProposeDayTurn();
            yield return null;
            Assert.IsTrue(_boot.Confirm.Shown);
            Assert.AreEqual("H\u00E1 cartas por abrir.", _boot.Confirm.Text, "HTML: bloqueio_cartas");
            Assert.AreEqual("Ver as cartas", _boot.Confirm.OkText);
            Assert.AreEqual("Ainda n\u00E3o", _boot.Confirm.NoText);
            Assert.AreEqual(1, _boot.Confirm.FocusIndex, "o foco começa no \"não\"");
            yield return new WaitForSecondsRealtime(0.4f);
            _boot.Confirm.PressFocused();
            yield return null;
            Assert.IsFalse(_boot.Confirm.Shown);
            Assert.AreEqual(2, _boot.State.Day, "\"Ainda não\" não vira o dia");
        }

        [UnityTest]
        public IEnumerator Sign_ConfirmsWithWhatArrives_ThenShowsTheDayCard_AndTheShopInTheMorning()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Day = 3;
            s.Beat = 2; // dia livre: amanhã cedo, carta nova
            s.Mail.Clear();
            s.Pending.Add(new Glasswright.Core.State.PendingPayment { OrderId = "E01" });
            s.Hour = 2;
            _boot.Navigation.Enter(RoomIds.Workshop); // a virada volta à loja de qualquer cômodo
            yield return null;

            _boot.ProposeDayTurn();
            yield return null;
            var conf = _boot.Confirm;
            Assert.IsTrue(conf.Shown);
            Assert.AreEqual("Virar a folha? Segunda cedo o carteiro passa com carta nova, e chega: vale de Lucy \u00B7 segunda.",
                conf.Text, "HTML: confirma_livre_itens, com o amanhã da sexta (NV.fds)");
            Assert.AreEqual("Virar a folha", conf.OkText);
            conf.PressFocused();
            Assert.IsTrue(conf.Shown, "nada responde nos primeiros 350 ms");
            yield return new WaitForSecondsRealtime(0.4f);
            conf.MoveFocus();
            Assert.AreEqual(0, conf.FocusIndex);
            conf.PressFocused();
            yield return null;

            var card = _boot.DayCardScreen;
            Assert.IsTrue(card.Shown, "o cartão do dia aparece");
            Assert.AreEqual(4, s.Day, "o dia virou");
            Assert.AreEqual("8", card.NumberText, "a sexta vira para a segunda, 8 de abril");
            Assert.IsNull(card.TitleText, "com a folha não há título");
            Assert.AreEqual("SEGUNDA-FEIRA, 8 DE ABRIL DE 1907", card.DateText);
            Assert.AreEqual("Enter clique para seguir \u25BE", card.TapText);

            card.Press();
            Assert.IsTrue(card.Shown, "o toque só vale depois de 350 ms");
            yield return new WaitForSecondsRealtime(DayCardViewDelay);
            Assert.IsTrue(card.TapShown, "a dica de toque aparece em 1,5 s");
            card.Press();
            yield return null;
            Assert.IsFalse(card.Shown);
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current, "de manhã, na loja");
            Assert.AreEqual(0, s.Hour, "manhã");

            yield return new WaitForSecondsRealtime(1.7f);
            StringAssert.StartsWith("“Toc, toc! Bom dia, é o Pell", _boot.Reading.Active?.Body.GetLocalizedString(), "HTML: GWbatida");
            Assert.AreEqual(CharacterId.Pell, _boot.Characters.Current);
            FinishSpeech();
            Assert.IsNull(_boot.Characters.Current, "ele segue o caminho");
            yield return null;
            yield return null;
            StringAssert.StartsWith("Man", _boot.Reading.Active?.Body.GetLocalizedString(), "HTML: NV.manhaLegenda");
        }

        // A fala no balão: um clique completa a digitação e o outro passa adiante.
        private void FinishSpeech()
        {
            var clock = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < 2 && _boot.Reading.Active is { InBalloon: true }; i++) _boot.Reading.Advance(clock += 5);
        }

        [UnityTest]
        public IEnumerator Morning_WithTheGlass_TobinAnnouncesItAtTheDoor()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Day = 3;
            s.Beat = 2;
            s.Mail.Clear();
            Glasswright.Core.Flow.GlassFlow.Init(s, _boot.Content);
            s.Glass.Ordered = new Glasswright.Core.Glass.GlassAmounts().Set("az", 0.2);
            _boot.TurnDay();
            yield return new WaitForSecondsRealtime(0.5f);
            _boot.DayCardScreen.Press();
            yield return new WaitForSecondsRealtime(1.4f);
            Assert.AreEqual(CharacterId.Tobin, _boot.Characters.Current, "HTML: NV.vidTobin");
            StringAssert.StartsWith("“Isto aqui veio da Glass Co.", _boot.Reading.Active?.Body.GetLocalizedString(), "HTML: nt = 1 → tobin.chega2");
            FinishSpeech();
            yield return null;
            yield return null;
            Assert.IsFalse(_boot.Reading.Active is { InBalloon: true });
            Assert.IsNotNull(_boot.Reading.Active, "HTML: agenda.manha.vidro");
            Assert.IsNull(_boot.Characters.Current);
            _boot.Navigation.Enter(RoomIds.Yard);
            yield return null;
            yield return null;
            Assert.AreEqual(CharacterId.Tobin, _boot.Characters.Current, "ele espera no pátio com a carga");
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
