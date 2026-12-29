using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.Glass;
using Glasswright.Core.Characters;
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
    /// C15 · o caixote do pátio: com os painéis no cavalete, a casa embala tudo de uma vez e o Sr. Tobin fala; depois o
    /// caixote vai para a carroça (HTML: ln("expedicao") "Embalar tudo de uma vez", NV.tobinLine, hLoad e a fala
    /// e59be300 da encomenda presencial).
    /// </summary>
    public sealed class HouseCrateTests : InputTestFixture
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

        private string Caption => _boot.Reading.Active?.Body.GetLocalizedString();

        // A fala no balão: um clique completa a digitação e o outro passa adiante.
        private void FinishSpeech()
        {
            var clock = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < 2 && _boot.Reading.Active is { InBalloon: true }; i++) _boot.Reading.Advance(clock += 5);
        }

        [UnityTest]
        public IEnumerator Crate_PacksEverything_ThenLoadsTheCart()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.Day = 2;
            s.Accepted = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Built;
            s.Measured = true;
            s.Built = true;
            s.Lit = true;
            s.Panels = PanelsLocation.Yard;
            _boot.Navigation.Enter(RoomIds.Yard);
            yield return null;
            var crate = _boot.House.Find(RoomIds.Yard).Station("caixote");
            yield return null;
            Assert.AreEqual("Embalar tudo de uma vez", crate.Verb.GetLocalizedString());

            crate.Activate();
            yield return null;
            yield return null;
            Assert.AreEqual(PanelsLocation.Crate, s.Panels, "HTML: Embalar tudo de uma vez");
            Assert.AreEqual("Carregar na carroça", crate.Verb.GetLocalizedString(), "HTML: hLoad");
            StringAssert.Contains("Painéis na palha, tampa pregada.", _boot.Captions.CurrentScreenHint, "HTML: NV.etapaDiz(\"cx\"), enquanto ele fala");
            Assert.AreEqual(CharacterId.Tobin, _boot.Characters.Current);
            Assert.AreEqual(CharacterExpression.Smile, _boot.Characters.Expression);
            Assert.IsTrue(_boot.Characters.BalloonShown);
            StringAssert.Contains("“Dois painéis para a Padaria da Lucy? Eles vão em pé e bem amarrados", Caption, "HTML: NV.tobinBase");
            StringAssert.Contains("Esse vento é de sudoeste.", Caption, "HTML: NV.FALAS.cam[(dia − 1) % 6]");

            FinishSpeech();
            Assert.IsNull(_boot.Captions.CurrentScreenHint);
            yield return null;
            Assert.AreEqual(CharacterId.Tobin, _boot.Characters.Current, "ele espera com o caixote");
            crate.Activate();
            yield return null;
            Assert.AreEqual(PanelsLocation.Cart, s.Panels, "HTML: hLoad, de.panels = \"carroca\"");
            Assert.IsTrue(s.Shipped);
            StringAssert.Contains("Pronto, tá na carroça!", Caption);
            StringAssert.Contains("Padaria da Lucy", Caption, "HTML: NV.lugar");
        }

        [UnityTest]
        public IEnumerator LetterOrder_TobinTakesTheCrate_AndTheDayTurns()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.Day = 2;
            s.Accepted = true;
            s.CurrentOrder = "E03";
            s.Orders["E03"] = OrderStage.Built;
            s.Built = true;
            s.Lit = true;
            s.Panels = PanelsLocation.Yard;
            _boot.Navigation.Enter(RoomIds.Yard);
            yield return null;
            var crate = _boot.House.Find(RoomIds.Yard).Station("caixote");

            crate.Activate();
            yield return null;
            StringAssert.Contains("Para Brackenford? Esse vai no trem das quatro", Caption, "HTML: NV.tobinBase da carta (825d7a52)");
            _boot.Reading.Close(Time.realtimeSinceStartupAsDouble);

            crate.Activate();
            yield return null;
            Assert.AreEqual(PanelsLocation.Cart, s.Panels);
            StringAssert.Contains("cuido dele feito filho", Caption, "HTML: abf1d06e");
            Assert.AreNotEqual(OrderStage.Delivered, s.Orders["E03"], "a entrega vem quando a fala acaba");

            FinishSpeech();
            yield return null;
            Assert.AreEqual(OrderStage.Delivered, s.Orders["E03"], "HTML: NV.depart → NV.deliver(eid)");
            var banner = _boot.Banner;
            Assert.IsTrue(banner.Shown);
            Assert.IsTrue(banner.IsCard, "HTML: Oe.banner(…, \"side\"), o cartão na borda direita");
            Assert.AreEqual("Despachado", banner.TitleText);
            StringAssert.Contains("O caixote seguiu. A resposta vem pelo correio.", banner.TotalText);
            StringAssert.Contains("manda os xelins amanhã, pelo correio.", banner.TotalText, "HTML: GWentregaCorpo");
            Assert.AreEqual("Voltar para casa", banner.ButtonText);

            banner.Press();
            yield return null;
            Assert.AreEqual(3, s.Day, "HTML: NV.goHomeNextDay → NV.newDay");
        }

        [UnityTest]
        public IEnumerator LetterOrder_WithANewTitle_PromisesTheGazette_OnMonday()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.Day = 3;
            s.Accepted = true;
            s.CurrentOrder = "E03";
            s.Orders["E03"] = OrderStage.Built;
            s.Built = true;
            s.Lit = true;
            s.Panels = PanelsLocation.Yard;
            s.Prestige = _boot.Content.TitleThresholds[1] - 1;
            _boot.Navigation.Enter(RoomIds.Yard);
            yield return null;
            var crate = _boot.House.Find(RoomIds.Yard).Station("caixote");
            crate.Activate();
            yield return null;
            _boot.Reading.Close(Time.realtimeSinceStartupAsDouble);
            crate.Activate();
            yield return null;
            FinishSpeech();
            yield return null;
            Assert.AreEqual("E03", s.PendingTitleOrder);
            StringAssert.EndsWith("\nSegunda a cidade inteira vai saber: isso sai na <b>Gazeta de Merrowby</b>.", _boot.Banner.TotalText,
                "HTML: GWentregaCorpo com tituloNovo, numa sexta");
        }

        [UnityTest]
        public IEnumerator GalleryPanel_IsPacked_AndSentToBath_AndTheDayTurns()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.Mail.Clear();
            s.Day = 2;
            s.CurrentOrder = null;
            s.ActiveBoard = new GalleryBoard { StainedGlass = "V02", Cut = "classico", Size = 48, Pieces = 48, Value = 55, Stage = BoardStage.Built };
            _boot.Navigation.Enter(RoomIds.Yard);
            yield return null;
            yield return null;
            var yard = _boot.House.Find(RoomIds.Yard);
            Assert.AreEqual("Embalar para Bath", yard.Station("caixote").Verb.GetLocalizedString());
            yard.Station("caixote").Activate();
            yield return null;
            yield return null;
            Assert.AreEqual(BoardStage.Crate, s.ActiveBoard.Stage, "HTML: NV.galCaixoteFim");
            Assert.AreEqual("Tampa pregada. Na etiqueta: Pembroke, Bath.", Caption);
            Assert.AreEqual("Ver o caixote", yard.Station("caixote").Verb.GetLocalizedString());
            Assert.AreEqual("Despachar para Bath", yard.Station("carroca").Verb.GetLocalizedString());
            _boot.Reading.Close(Time.realtimeSinceStartupAsDouble);

            yard.Station("carroca").Activate();
            yield return null;
            Assert.IsTrue(_boot.Confirm.Shown, "HTML: confirma_despacho");
            Assert.AreEqual(0, s.GalleryShipments);
            yield return new WaitForSecondsRealtime(0.5f);
            Press(Keyboard.current.leftArrowKey);
            yield return null;
            Release(Keyboard.current.leftArrowKey);
            yield return null;
            Press(Keyboard.current.enterKey);
            yield return null;
            Release(Keyboard.current.enterKey);
            yield return null;
            Assert.IsFalse(_boot.Confirm.Shown);
            StringAssert.StartsWith("“Esse é pra Bath?", Caption, "HTML: galeria.tobin_bath");
            Assert.AreEqual(CharacterId.Tobin, _boot.Characters.Current);
            FinishSpeech();
            yield return null;
            Assert.IsNull(s.ActiveBoard);
            Assert.IsNull(_boot.Characters.Current, "sem carga no pátio, ele vai embora");
            Assert.AreEqual(55, s.Pending.Find(p => p.Gallery).Total);
            Assert.AreEqual("O caixote foi para Bath. O vale vem amanhã, pelo correio.", Caption);
            Assert.AreEqual(2, s.Day, "o dia vira depois do clique");
            _boot.Reading.Advance(Time.realtimeSinceStartupAsDouble + 10);
            yield return null;
            Assert.AreEqual(3, s.Day, "HTML: NV.virarDia(\"galeria\")");
            Assert.IsTrue(s.Mail.Exists(m => m.Gallery), "o vale chega no correio");
        }

        [UnityTest]
        public IEnumerator GalleryCrate_MakesTheOrderWait_AndTheGlassComesFirst()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.CurrentOrder = "E01";
            s.Accepted = s.Measured = s.Built = true;
            s.Orders["E01"] = OrderStage.Built;
            s.Panels = PanelsLocation.Yard;
            s.ActiveBoard = new GalleryBoard { StainedGlass = "V02", Pieces = 48, Value = 55, Stage = BoardStage.Crate };
            Glasswright.Core.Flow.GlassFlow.Init(s, _boot.Content);
            s.Glass.Cargo = new GlassAmounts().Set("az", 0.2);
            _boot.Navigation.Enter(RoomIds.Yard);
            yield return null;
            var yard = _boot.House.Find(RoomIds.Yard);
            yard.Station("caixote").Activate();
            yield return null;
            Assert.AreEqual(PanelsLocation.Yard, s.Panels);
            StringAssert.EndsWith("antes de embalar a encomenda de Lucy.", Caption);
            _boot.Reading.Close(Time.realtimeSinceStartupAsDouble);
            yard.Station("carroca").Activate();
            yield return null;
            Assert.IsFalse(_boot.Confirm.Shown);
            FinishSpeech();
            StringAssert.Contains("Descarregue primeiro.", Caption, "HTML: charrete_com_vidro");
        }
    }
}
