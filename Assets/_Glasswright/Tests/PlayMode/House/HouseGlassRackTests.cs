using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.House;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// C02 · a estante de vidro da oficina mostra uma folha por 0,15 m² de cada família, até 8 (HTML: T14 #10).
    /// </summary>
    public sealed class HouseGlassRackTests : InputTestFixture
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
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            Assert.IsNotNull(_boot, "cena da casa sem o bootstrap");
            yield return null;
        }

        private GlassRackView Rack =>
            _boot.House.Find(RoomIds.Workshop).Station("vidros").GetComponent<GlassRackView>();

        [UnityTest]
        public IEnumerator Rack_HasFortySheets_AndIsEmptyWithoutStock()
        {
            yield return LoadScene();

            Assert.AreEqual(GlassRack.Sheets, Rack.Count);
            _boot.Navigation.Enter(RoomIds.Workshop);
            Assert.AreEqual(0, Rack.ShownCount());
        }

        [UnityTest]
        public IEnumerator EnteringTheWorkshop_ShowsTheStockPerFamily()
        {
            yield return LoadScene();
            _boot.State.Glass = new GlassState
            {
                Stock = new GlassAmounts().Set("az", 0.3).Set("am", 0.5).Set("cl", 3),
            };

            _boot.Navigation.Enter(RoomIds.Workshop);

            Assert.AreEqual(2 + 4 + 8, Rack.ShownCount(), "azul 2, âmbar 4, claro 8 (cheio)");
            Assert.IsTrue(Rack.IsShown(0, 5), "azul, 2ª folha");
            Assert.IsFalse(Rack.IsShown(0, 10), "azul, 3ª folha");
            Assert.IsFalse(Rack.IsShown(0, 1), "rubi sem estoque");
            Assert.IsTrue(Rack.IsShown(1, 19), "claro, a última folha de cima");
        }
    }
}
