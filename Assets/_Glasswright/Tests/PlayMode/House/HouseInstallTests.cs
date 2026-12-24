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
    /// C10 · a instalação: com o caixote na carroça, o alfinete do cliente abre o cômodo com os painéis encostados na
    /// parede, e um toque os põe no vão, de baixo para cima (HTML: ln("instal")).
    /// </summary>
    public sealed class HouseInstallTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Arrive(string orderId, string installOption = null)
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
            s.Measured = true;
            s.Panels = PanelsLocation.Cart;
            s.Orders[orderId] = OrderStage.Built;
            if (installOption != null) s.Options[CraftFlow.OptionId(CraftStage.Install)] = installOption;
            _boot.House.Find(RoomIds.Shop).Station("porta").Activate();
            yield return null;
            _boot.MapView.Pin(orderId).Hotspot.Activate();
            yield return null;
        }

        private string Caption => _boot.Reading.Active?.Body.GetLocalizedString();

        private void CloseLine()
        {
            var clock = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < 3 && _boot.Reading.Active != null; i++) _boot.Reading.Advance(clock += 5);
        }

        private IEnumerator WaitForStep(InstallStep step)
        {
            var until = Time.realtimeSinceStartupAsDouble + 5;
            while (_boot.Installing.Step != step && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Assert.AreEqual(step, _boot.Installing.Step);
        }

        [UnityTest]
        public IEnumerator LucysPin_WithTheCrateOnTheCart_OpensTheInstallation()
        {
            yield return Arrive("E01");
            Assert.AreEqual(ScreenIds.Install, _boot.Navigation.Screen, "HTML: St.go(\"instal\")");
            Assert.AreEqual("cozinha", _boot.VisitRoom.Id);
            StringAssert.StartsWith("“Ela vem em dois pedaços?", Caption, "HTML: VIS.E01.chega (395ee762)");
            Assert.IsFalse(_boot.VisitRoom.Window.gameObject.activeSelf, "sem as tábuas (HTML: H.boards.visible)");
            Assert.AreEqual(0.55f, _boot.InstallView.Panel(0).localPosition.x, 1e-4f, "encostado na parede");
            Assert.AreEqual("Encaixar os painéis", _boot.InstallView.PanelSpot.Verb.GetLocalizedString(), "6abfb797");
            Assert.IsFalse(_boot.InstallView.Panel(2).gameObject.activeSelf, "a janela da Lucy tem dois painéis");
        }

        [UnityTest]
        public IEnumerator OneTap_PutsThePanelsIn_FromTheBottomUp()
        {
            yield return Arrive("E01");
            CloseLine();
            _boot.InstallView.PanelSpot.Activate();
            Assert.AreEqual(1, _boot.Installing.PanelsPlaced);
            var bottom = _boot.InstallView.Panel(0).localPosition;
            Assert.AreEqual(-0.55f, bottom.x, 1e-4f);
            Assert.AreEqual(1.05f, bottom.y, 1e-4f, "o de baixo apoia no peitoril");
            Assert.AreEqual(0.55f + 0.3f, _boot.InstallView.Panel(1).localPosition.x, 1e-4f, "o de cima ainda espera");
            yield return WaitForStep(InstallStep.Putty);
            Assert.AreEqual(1.05f + 0.36f, _boot.InstallView.Panel(1).localPosition.y, 1e-3f);
        }

        [UnityTest]
        public IEnumerator TheHouseInstalls_ByItself_UpToTheCloth()
        {
            yield return Arrive("E02", "automatica");
            Assert.AreEqual("Encaixar os painéis e firmar de uma vez", _boot.InstallView.PanelSpot.Verb.GetLocalizedString(), "52c06e25");
            CloseLine();
            yield return WaitForStep(InstallStep.Cloth);
            Assert.AreEqual("O painel foi assentado no vão.", Caption, "HTML: NV.etapaDiz(\"inst\") (2d2e8cc4)");
        }

        [UnityTest]
        public IEnumerator GoBack_ReturnsToTheMap_AndStartsOverNextTime()
        {
            yield return Arrive("E05");
            CloseLine();
            _boot.InstallView.PanelSpot.Activate();
            _boot.GoBack();
            yield return null;
            Assert.AreEqual(ScreenIds.Map, _boot.Navigation.Screen, "HTML: backTo \"mapa\"");
            Assert.IsFalse(_boot.InstallView.Shown);
            Assert.AreEqual(PanelsLocation.Cart, _boot.State.Panels, "nada foi entregue");
            _boot.MapView.Pin("E05").Hotspot.Activate();
            yield return null;
            Assert.AreEqual(0, _boot.Installing.PanelsPlaced);
        }
    }
}
