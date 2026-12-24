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
    /// C08 · a visita ao cliente: o alfinete da Lucy no mapa abre a cozinha, as três falas passam uma por clique e
    /// depois a janela e o gato respondem; Esc volta ao mapa (HTML: ln("visita"), backTo "mapa").
    /// </summary>
    public sealed class HouseVisitTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private double _clock;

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
            _clock = Time.realtimeSinceStartupAsDouble;
            yield return null;
        }

        private string Caption => _boot.Reading.Active?.Body.GetLocalizedString();

        // O clique que fecha a fala (o 1º completa a digitação, se houver).
        private void Next()
        {
            var before = _boot.Reading.Active;
            for (var i = 0; i < 3 && _boot.Reading.Active == before; i++)
                _boot.Reading.Advance(_clock += 5);
        }

        private IEnumerator OpenLucysVisit()
        {
            yield return LoadScene();
            yield return OpenLucysVisitKeepingOptions();
        }

        [UnityTest]
        public IEnumerator LucysPin_OpensTheKitchen_AndTheLinesComeOneByOne()
        {
            yield return OpenLucysVisit();
            Assert.AreEqual(ScreenIds.Visit, _boot.Navigation.Screen, "HTML: rt E01 → St.go(\"visita\")");
            Assert.AreEqual("cozinha", _boot.VisitRoom.Id, "HTML: NV.cidade.E01");
            StringAssert.StartsWith("“Que bom que você veio!", Caption, "HTML: VIS.E01.ante[0] (8ae1924f)");
            Assert.IsFalse(_boot.Visit.CanMeasure, "a janela só depois da última fala");
            Next();
            StringAssert.StartsWith("“E de manhã a luz entra sem cor", Caption, "833e101c");
            Next();
            StringAssert.StartsWith("“Pode medir à vontade", Caption, "6ff9e240");
            Next();
            Assert.IsTrue(_boot.Visit.CanMeasure, "HTML: n.GWfim");
            Assert.AreSame(_boot.VisitRoom.Window, _boot.Input.Focused, "a janela em foco");
            Assert.AreEqual("Medir a janela", _boot.VisitRoom.Window.Verb.GetLocalizedString(), "c59fce9c");
            Assert.AreEqual("Olhar o gato", _boot.VisitRoom.Story.Verb.GetLocalizedString(), "e47ccb38");
            _boot.VisitRoom.Story.Activate();
            yield return null;
            StringAssert.StartsWith("“O gato também sente falta do sol", Caption, "HTML: H.storyLine (dc4c6718)");
        }

        [UnityTest]
        public IEnumerator TheHouseTalks_OneSummaryLine_ThenBackToTheMap()
        {
            yield return LoadScene();
            _boot.State.Options[CraftFlow.OptionId(CraftStage.Visit)] = "automatica";
            yield return OpenLucysVisitKeepingOptions();
            Assert.AreEqual("Lucy contou o que quer. Falta medir.", Caption, "HTML: NV.etapaLinha(\"vis\") (cfe4bbec)");
            Next();
            Assert.IsTrue(_boot.Visit.CanMeasure);
            _boot.GoBack();
            yield return null;
            Assert.AreEqual(ScreenIds.Map, _boot.Navigation.Screen, "HTML: backTo \"mapa\"");
        }

        [UnityTest]
        public IEnumerator EllerysPin_OpensTheParlour_WithTheArchedWindowAndDavysBall()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.Mail.Clear();
            s.Day = 2;
            s.CurrentOrder = "E02";
            s.CurrentKind = OrderKind.City;
            s.Accepted = true;
            s.Orders["E01"] = OrderStage.Delivered;
            s.Orders["E02"] = OrderStage.Accepted;
            _boot.House.Find(RoomIds.Shop).Station("porta").Activate();
            yield return null;
            _boot.MapView.Pin("E02").Hotspot.Activate();
            yield return null;
            Assert.AreEqual(ScreenIds.Visit, _boot.Navigation.Screen);
            Assert.AreEqual("sala", _boot.VisitRoom.Id, "HTML: NV.cidade.E02");
            Assert.IsFalse(_boot.VisitView.Rooms[0].gameObject.activeSelf, "só o cômodo da encomenda fica ligado");
            StringAssert.StartsWith("“Entre, por favor", Caption, "HTML: VIS.E02.ante[0]");
            var wall = _boot.VisitRoom.GetComponentInChildren<Glasswright.House.WindowOpeningMesh>();
            Assert.IsNotNull(wall.GetComponent<MeshFilter>().sharedMesh, "a parede com o vão em arco (HTML: ff com winPath)");
            Next();
            Next();
            Next();
            Assert.IsTrue(_boot.Visit.CanMeasure);
            Assert.AreEqual("Olhar a bola", _boot.VisitRoom.Story.Verb.GetLocalizedString(), "ecf1ed49");
            _boot.VisitRoom.Story.Activate();
            yield return null;
            StringAssert.StartsWith("“Essa é a bola do Davy", Caption, "HTML: H.storyLine (44cbcfc8)");
        }

        [UnityTest]
        public IEnumerator IrenesPin_OpensTheChapel_WithItsOwnCameraAndTheBellRope()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.Mail.Clear();
            s.Day = 5;
            s.CurrentOrder = "E05";
            s.CurrentKind = OrderKind.City;
            s.Accepted = true;
            s.Orders["E01"] = OrderStage.Delivered;
            s.Orders["E02"] = OrderStage.Delivered;
            s.Orders["E05"] = OrderStage.Accepted;
            _boot.House.Find(RoomIds.Shop).Station("porta").Activate();
            yield return null;
            _boot.MapView.Pin("E05").Hotspot.Activate();
            yield return null;
            Assert.AreEqual(ScreenIds.Visit, _boot.Navigation.Screen);
            Assert.AreEqual("capela", _boot.VisitRoom.Id, "HTML: NV.cidade.E05");
            StringAssert.StartsWith("“Que bom que você veio. Desde o inverno", Caption, "HTML: VIS.E05.ante[0]");
            var cam = Camera.main.transform;
            Assert.AreEqual(_boot.VisitRoom.CameraAnchor.position.y, cam.position.y, 1e-4,
                "HTML: H.CAM.front sobe com o centro da janela alta da capela");
            Next();
            Next();
            Next();
            Assert.IsTrue(_boot.Visit.CanMeasure);
            Assert.AreEqual("Olhar a corda do sino", _boot.VisitRoom.Story.Verb.GetLocalizedString(), "f2f23779");
            _boot.VisitRoom.Story.Activate();
            yield return null;
            StringAssert.StartsWith("“Essa é a corda do sino", Caption, "HTML: H.storyLine (191bb66b)");
        }

        // Sem recarregar a cena, para a opção de Ofício ficar.
        private IEnumerator OpenLucysVisitKeepingOptions()
        {
            var s = _boot.State;
            s.Sheets.Clear();
            s.Mail.Clear();
            s.Day = 2;
            s.CurrentOrder = "E01";
            s.CurrentKind = OrderKind.City;
            s.Accepted = true;
            s.Orders["E01"] = OrderStage.Accepted;
            _boot.House.Find(RoomIds.Shop).Station("porta").Activate();
            yield return null;
            _boot.MapView.Pin("E01").Hotspot.Activate();
            yield return null;
        }
    }
}
