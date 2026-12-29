using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.House;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// C04: a casa abre na hora do estado (o dia começa de manhã) e a troca de hora muda o sol, as luzes e o ambiente
    /// de todos os cômodos. HTML: Nh (L26080) com o ENV e o apply de cada cômodo.
    /// </summary>
    public sealed class HouseHourTests : InputTestFixture
    {
        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Mouse>();
        }

        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;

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

        private static void AssertColor(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-3f, what + " r");
            Assert.AreEqual(expected.g, actual.g, 1e-3f, what + " g");
            Assert.AreEqual(expected.b, actual.b, 1e-3f, what + " b");
        }

        private static void AssertRoomAt(Room room, int hour)
        {
            var lighting = room.Lighting;
            Assert.IsNotNull(lighting, room.Id + " sem a luz por hora");
            var h = lighting.Hours[hour];
            Assert.AreEqual(h.SunIntensity, lighting.Sun.intensity, 1e-4f, room.Id + " sol");
            var forward = Quaternion.Euler(h.Elevation, 0, 0) * Vector3.forward;
            Assert.AreEqual(-Mathf.Sin(h.Elevation * Mathf.Deg2Rad), lighting.Sun.transform.forward.y, 1e-3f, room.Id + " elevação");
            Assert.AreEqual(forward.y, lighting.Sun.transform.forward.y, 1e-3f);
            for (var i = 0; i < lighting.Lights.Count; i++)
                Assert.AreEqual(h.Intensities[i], lighting.Lights[i].intensity, 1e-4f, room.Id + " luz " + i);
        }

        [UnityTest]
        public IEnumerator Start_NewDay_EveryRoomInTheMorning()
        {
            yield return LoadScene();

            Assert.AreEqual(HouseHour.Morning, _boot.House.Hour);
            foreach (var room in _boot.House.Rooms) AssertRoomAt(room, HouseHour.Morning);
            var shop = _boot.House.Find(RoomIds.Shop).Lighting.Hours[HouseHour.Morning];
            Assert.AreEqual(5.6f / Mathf.PI, shop.SunIntensity, 1e-4f, "sunI da manhã da loja ÷ pi");
            AssertColor((shop.AmbientSky.linear * (shop.AmbientIntensity / Mathf.PI)).gamma, RenderSettings.ambientSkyColor, "céu do ambiente");
        }

        [UnityTest]
        public IEnumerator Night_EveryLitLampReallyShines()
        {
            yield return LoadScene();
            _boot.House.SetHour(HouseHour.Night);
            foreach (var id in new[] { RoomIds.Shop, RoomIds.Workshop, RoomIds.Yard })
            {
                _boot.Navigation.Enter(id);
                foreach (var light in _boot.House.Find(id).Lighting.Lights)
                    Assert.AreEqual(light.intensity > 0, light.isActiveAndEnabled, $"{id}: {light.name}");
            }
            var lamp = _boot.House.Find(RoomIds.Shop).Lighting.Lights[2];
            Assert.AreNotEqual(LightShadows.None, lamp.shadows, "HTML: lampL faz sombra à noite");
        }

        [UnityTest]
        public IEnumerator SetHour_Night_LightsTheLampsAndDarkensTheRoomOnShow()
        {
            yield return LoadScene();

            _boot.House.SetHour(HouseHour.Night);
            foreach (var room in _boot.House.Rooms) AssertRoomAt(room, HouseHour.Night);
            var shopLamp = _boot.House.Find(RoomIds.Shop).Lighting.Lights[2];
            Assert.AreEqual(4.2f / Mathf.PI, shopLamp.intensity, 1e-4f, "lampião da loja à noite (lamp 4,2 ÷ pi)");
            var shopNight = _boot.House.Find(RoomIds.Shop).Lighting.Hours[HouseHour.Night];
            AssertColor((shopNight.AmbientSky.linear * (shopNight.AmbientIntensity / Mathf.PI)).gamma, RenderSettings.ambientSkyColor, "ambiente da loja");

            _boot.Navigation.Enter(RoomIds.Workshop);
            var workshopNight = _boot.House.Find(RoomIds.Workshop).Lighting.Hours[HouseHour.Night];
            AssertColor((workshopNight.AmbientSky.linear * (workshopNight.AmbientIntensity / Mathf.PI)).gamma, RenderSettings.ambientSkyColor, "ambiente da oficina");

            _boot.House.SetHour(HouseHour.Night + 1);
            Assert.AreEqual(HouseHour.Morning, _boot.House.Hour, "depois da noite volta à manhã");
        }
    }
}
