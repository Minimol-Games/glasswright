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
    /// <summary>C02, C05: a janela da oficina. HTML: me.win, me.paneMat, r.outMat, r.doneMat, me.beam e me.sun.</summary>
    public sealed class HouseWorkshopWindowTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private static Vector3 Light(Renderer r)
        {
            var props = new MaterialPropertyBlock();
            r.GetPropertyBlock(props);
            return props.GetVector("_BaseColor");
        }

        [UnityTest]
        public IEnumerator Window_FollowsTheHour_WithTheSunThroughIt()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            var boot = Object.FindAnyObjectByType<HouseBootstrap>();
            boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;

            var room = boot.House.Current;
            var window = room.GetComponentInChildren<WorkshopWindowView>();
            var pane = window.transform.Find("Pane").GetComponent<Renderer>();
            var sample = window.transform.Find("Sample/Leaning/Glass").GetComponent<Renderer>();
            var outside = room.transform.Find("Scenery/Outside").GetComponent<Renderer>();
            var beam = window.transform.Find("Beam").GetComponent<Renderer>();

            Assert.IsNotNull(window.Sun.cookie, "o sol projeta a janela");
            Assert.AreEqual(1.45f * 0.7f, Light(pane).x, 1e-4f, "HTML: ENV[0].pane × 0,7");
            Assert.AreEqual(1.36f, Light(outside).z, 1e-4f, "HTML: ENV[0].out");
            Assert.AreEqual(0.12f + 1.3f * 0.14f, Light(sample).x, 1e-4f, "HTML: 0,12 + glass × 0,14");
            Assert.IsTrue(beam.enabled);
            // HTML: 6 m a 47° de altura.
            Assert.AreEqual(0.9f - 6 * Mathf.Sin(47 * Mathf.Deg2Rad), beam.bounds.min.y, 0.01f);
            var morning = beam.bounds.center;

            boot.House.SetHour(HouseHour.Night);
            yield return null;
            Assert.AreEqual(0.46f * 0.7f, Light(pane).z, 1e-4f);
            Assert.AreEqual(0.2f, Light(outside).z, 1e-4f);
            Assert.AreEqual(0.12f + 0.42f * 0.14f, Light(sample).x, 1e-4f);
            Assert.AreNotEqual(morning, beam.bounds.center, "o feixe segue a lua");
            Assert.IsNotNull(window.Sun.cookie);
        }
    }
}
