using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.Characters;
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
            Assert.AreEqual(44, Camera.main.fieldOfView, 1e-3, "HTML: H.CAM.front.fov na capela");
            Next();
            Next();
            Next();
            Assert.IsTrue(_boot.Visit.CanMeasure);
            Assert.AreEqual("Olhar a corda do sino", _boot.VisitRoom.Story.Verb.GetLocalizedString(), "f2f23779");
            _boot.VisitRoom.Story.Activate();
            yield return null;
            StringAssert.StartsWith("“Essa é a corda do sino", Caption, "HTML: H.storyLine (191bb66b)");
        }

        [UnityTest]
        public IEnumerator Lucy_StandsInTheKitchen_AndTypesHerLineInTheBalloon()
        {
            yield return OpenLucysVisit();
            var stage = _boot.Characters;
            Assert.AreEqual(CharacterId.Lucy, stage.Current, "HTML: visOf().pt");
            Assert.AreEqual(CharacterExpression.Worried, stage.Expression, "HTML: VIS.E01.ex.ante[0]");
            yield return null;
            yield return null;
            Assert.IsTrue(stage.BalloonShown);
            Assert.AreEqual("LUCY BUNTING · PADEIRA", stage.BalloonName, "8c085f36");
            StringAssert.Contains("<alpha=#00>", stage.BalloonText, "ainda digita");
            Assert.IsTrue(string.IsNullOrEmpty(_boot.Captions.CurrentText), "a fala sai no balão, não na legenda");
            Assert.Less(stage.BalloonRect.yMax, stage.FigureRect.yMin + stage.FigureRect.height * 0.12f, "o balão em cima da cabeça");
            var foot = _boot.VisitRoom.ClientSpot.position;
            Assert.AreEqual(Camera.main.WorldToViewportPoint(foot).x, stage.FigureRect.center.x / 1920f, 0.01f, "o pé no lugar da H.fig");

            _boot.Reading.Advance(_clock += 5);
            yield return null;
            Assert.AreEqual(Caption, stage.BalloonText, "o 1º clique completa a fala");
            Next();
            Next();
            Assert.AreEqual(CharacterExpression.Smile, stage.Expression, "HTML: VIS.E01.ex.ante[2]");
            Next();
            yield return null;
            Assert.IsFalse(stage.BalloonShown, "a conversa acabou");
            Assert.AreEqual(CharacterId.Lucy, stage.Current, "ela continua na cozinha");
            _boot.GoBack();
            yield return null;
            Assert.IsNull(stage.Current, "HTML: exit, Oe.portrait(null)");
        }

        [UnityTest]
        public IEnumerator TheRooms_KeepTheStepLadderByTheWindow()
        {
            yield return OpenLucysVisit();
            foreach (var room in _boot.VisitView.Rooms)
            {
                var ladder = room.transform.Find("Prop_StepLadder");
                Assert.IsNotNull(ladder, room.Id + ": HTML: o grupo da escada em buildClient");
                var half = room.Id == "cozinha" ? 0.45f : room.Id == "sala" ? 0.39f : 0.285f;
                Assert.AreEqual(room.WindowOrigin.x + half + 0.75f, ladder.localPosition.x, 0.01f, "HTML: r.cx + r.w / 2 + 0,75");
                Assert.AreEqual(2.38f, ladder.localPosition.z, 1e-3f, "HTML: i + 0,62");
                Assert.AreEqual(1.74f, ladder.GetComponentsInChildren<Renderer>(true).Max(r => r.transform.localPosition.y), 0.03f, "o topo a 1,72 m");
            }
            Assert.IsNotNull(_boot.VisitRoom.transform.Find("Cat/Tail"), "HTML: mkCat, a cauda");
        }

        [UnityTest]
        public IEnumerator TheKitchen_IsLitByTheHour()
        {
            yield return OpenLucysVisit();
            var room = _boot.VisitRoom;
            var hour = _boot.State.Hour;
            var lights = room.transform.Find("Lights");
            Assert.AreEqual(7.5 / System.Math.PI, lights.Find("WindowLight").GetComponent<Light>().intensity, 1e-3, "HTML: 5 · 1,5");
            Assert.AreEqual(ClientRoomLight.Fire(hour, ClientRoomMode.Visit, room.Id) / System.Math.PI,
                lights.Find("OvenLight").GetComponent<Light>().intensity, 1e-3, "HTML: H.ovenL");
            Assert.IsTrue(lights.Find("WorkLight").GetComponent<Light>().enabled, "HTML: H.work 2,1 na visita");
            Assert.IsTrue(lights.Find("BounceLight").GetComponent<Light>().enabled, "HTML: H.bounce 2,2 na cozinha");
            var glow = new MaterialPropertyBlock();
            room.transform.Find("Oven/Glow").GetComponent<Renderer>().GetPropertyBlock(glow);
            Assert.AreEqual(0, RenderSettings.reflectionIntensity, "HTML: sem scene.environment");
            Assert.AreEqual((float)ClientRoomLight.Ember(hour).x, glow.GetVector("_BaseColor").x, 1e-4, "HTML: H.ovenMat");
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
