using System.Collections;
using Glasswright.App.House;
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
            StringAssert.Contains("Painéis na palha, tampa pregada.", Caption);
            StringAssert.Contains("“Dois painéis para a Padaria da Lucy? Eles vão em pé e bem amarrados", Caption, "HTML: NV.tobinBase");
            StringAssert.Contains("Esse vento é de sudoeste.", Caption, "HTML: NV.FALAS.cam[(dia − 1) % 6]");

            _boot.Reading.Close(Time.realtimeSinceStartupAsDouble);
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

            _boot.Reading.Advance(Time.realtimeSinceStartupAsDouble + 5);
            yield return null;
            Assert.AreEqual(OrderStage.Delivered, s.Orders["E03"], "HTML: NV.depart → NV.deliver(eid)");
            var banner = _boot.Banner;
            Assert.IsTrue(banner.Shown);
            Assert.AreEqual("Despachado", banner.TitleText);
            StringAssert.Contains("O caixote seguiu. A resposta vem pelo correio.", banner.TotalText);
            StringAssert.Contains("manda os xelins amanhã, pelo correio.", banner.TotalText, "HTML: GWentregaCorpo");
            Assert.AreEqual("Voltar para casa", banner.ButtonText);

            banner.Press();
            yield return null;
            Assert.AreEqual(3, s.Day, "HTML: NV.goHomeNextDay → NV.newDay");
        }
    }
}
