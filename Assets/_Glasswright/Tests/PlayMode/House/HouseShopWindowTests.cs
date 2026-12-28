using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.House;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>C01, C05: o janelão da loja. HTML: ge.win, ge.panelMats, ge.beams, ge.sun e ge.sillRefresh.</summary>
    public sealed class HouseShopWindowTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private ShopWindowView _window;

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
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            _window = _boot.House.Current.GetComponentInChildren<ShopWindowView>();
            yield return null;
        }

        private Renderer Part(string path) => _window.transform.Find(path).GetComponent<Renderer>();

        private static float Light(Renderer r)
        {
            var props = new MaterialPropertyBlock();
            r.GetPropertyBlock(props);
            return props.GetVector("_BaseColor").x;
        }

        [UnityTest]
        public IEnumerator Window_FollowsTheHour_WithTheSunThroughIt()
        {
            yield return LoadScene();
            Assert.IsNotNull(_window.Sun.cookie, "o sol projeta a janela");
            Assert.AreEqual(1.5f, Light(Part("Pane")), 1e-4f, "HTML: ENV[0].pane");
            Assert.AreEqual(1.25f, Light(Part("Panels/Blue/Glass")), 1e-4f, "HTML: ENV[0].panel");
            var beam = Part("Beams/Beam_Blue");
            Assert.IsTrue(beam.enabled);
            Assert.Less(beam.bounds.min.y, 0, "o feixe chega ao chão");
            var morning = beam.bounds.center;
            // HTML: 2,83 m de queda a 40° de altura e 22° de guinada.
            Assert.AreEqual(2.83f / Mathf.Tan(40 * Mathf.Deg2Rad) * Mathf.Cos(22 * Mathf.Deg2Rad), 4.34f - _window.BluePool.z, 0.01f);

            _boot.House.SetHour(HouseHour.Night);
            yield return null;
            Assert.AreEqual(0.12f, Light(Part("Pane")), 1e-4f);
            Assert.AreEqual(0.34f, Light(Part("Panels/Blue/Glass")), 1e-4f);
            Assert.AreNotEqual(morning, beam.bounds.center, "o feixe segue a lua");
            Assert.IsNotNull(_window.Sun.cookie);
        }

        [UnityTest]
        public IEnumerator BlueBeam_Breathes_ButNotWithReducedMotion()
        {
            yield return LoadScene();
            var beam = Part("Beams/Beam_Rosette");
            var props = new MaterialPropertyBlock();
            float Opacity()
            {
                beam.GetPropertyBlock(props);
                return props.GetFloat("_Opacity");
            }

            var before = Opacity();
            Assert.That(before, Is.InRange(0.42f * 0.8f, 0.42f));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreNotEqual(before, Opacity());
            _boot.House.HoldDust(true);
            yield return null;
            Assert.AreEqual(0.42f, Opacity(), 1e-4f, "A10: a luz fica, sem o vaivém");
        }

        [UnityTest]
        public IEnumerator Sill_ShowsTheDeliveredWindows_OneByOne()
        {
            yield return LoadScene();
            Assert.AreEqual(0, _window.DeliveredCount);
            var first = Part("Minis/Mini1/Glass");
            var second = Part("Minis/Mini2/Glass");
            var factory = first.sharedMaterial;

            _boot.State.Orders["E01"] = OrderStage.Delivered;
            _boot.SyncShopWindow();
            yield return null;
            Assert.AreEqual(1, _window.DeliveredCount);
            Assert.AreNotEqual(factory, first.sharedMaterial, "a arte do vitral no lugar do losango");
            Assert.AreEqual("Universal Render Pipeline/Unlit", second.sharedMaterial.shader.name, "as outras esperam");
            Assert.AreEqual(1.25f, Light(first), 1e-4f, "a mesma claridade");

            _boot.State.Orders["E01"] = OrderStage.Built;
            _boot.SyncShopWindow();
            Assert.AreEqual(factory, first.sharedMaterial);
        }
    }
}
