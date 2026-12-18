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
    /// O marcador do próximo passo na casa: sobre a estação do cômodo atual, ou sobre a porta que leva ao cômodo
    /// dela; escondido quando não há o que apontar. HTML: Sw, Q_, ev (L26050).
    /// </summary>
    public sealed class HouseMarkerTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            Assert.IsNotNull(_boot, "cena da casa sem o bootstrap");
            yield return null;
        }

        private void AssertMarkerOver(string stationId, float? height = null)
        {
            var station = _boot.House.Current.Station(stationId);
            Assert.IsNotNull(station, "estação " + stationId);
            Assert.AreSame(station, _boot.House.MarkedStation);
            var marker = _boot.House.Marker;
            Assert.IsTrue(marker.gameObject.activeInHierarchy, "marcador à vista");
            var box = station.GetComponent<Collider>().bounds;
            Assert.AreEqual(box.center.x, marker.position.x, 1e-3f);
            Assert.AreEqual(box.center.z, marker.position.z, 1e-3f);
            Assert.AreEqual(height ?? box.max.y + 0.32f, marker.position.y, 1e-3f, "altura do marcador");
        }

        [UnityTest]
        public IEnumerator Marker_NothingToDo_StaysHidden()
        {
            yield return LoadScene();

            Assert.IsNull(_boot.House.MarkedStation);
            Assert.IsFalse(_boot.House.Marker.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator Marker_PanelsInTheYard_DoorsLeadToTheCrate()
        {
            yield return LoadScene();
            _boot.State.Accepted = true;
            _boot.State.Measured = true;
            _boot.State.Panels = PanelsLocation.Yard;

            _boot.RefreshMarker();
            AssertMarkerOver("ofi");

            _boot.Navigation.Enter(RoomIds.Workshop);
            AssertMarkerOver("patio");

            _boot.Navigation.Enter(RoomIds.Yard);
            AssertMarkerOver("caixote");
        }

        [UnityTest]
        public IEnumerator Marker_OnTheCartInTheYard_SitsAtTheGateHeight()
        {
            yield return LoadScene();
            _boot.State.Accepted = true;
            _boot.State.Measured = true;
            _boot.State.Panels = PanelsLocation.Cart;

            _boot.Navigation.Enter(RoomIds.Yard);
            AssertMarkerOver("portao", 2.65f);
        }

        [UnityTest]
        public IEnumerator Marker_NewLetter_SitsOverTheMail()
        {
            yield return LoadScene();
            _boot.State.Mail.Add(new MailItem());

            _boot.RefreshMarker();
            AssertMarkerOver("cor");
        }
    }
}
