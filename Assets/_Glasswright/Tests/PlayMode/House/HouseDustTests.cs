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
    /// <summary>C05: a poeira na luz da loja, da oficina, do gramofone e das memórias. HTML: bh e xf.</summary>
    public sealed class HouseDustTests : InputTestFixture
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
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Dust_DriftsInTheShop_FadesAtNight_AndHoldsStillWithReducedMotion()
        {
            yield return LoadScene();
            var dust = _boot.House.Current.GetComponentInChildren<SunDust>();
            Assert.AreEqual(300 * 4, dust.Mesh.vertexCount, "HTML: bh(300, o, 8)");
            Assert.AreEqual(0.42f, dust.Opacity, 1e-4f, "HTML: beam 0,07 × 6");
            var before = dust.Mesh.vertices[0];
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreNotEqual(before, dust.Mesh.vertices[0], "os grãos andam");

            _boot.House.SetHour(HouseHour.Night);
            Assert.AreEqual(0.072f, dust.Opacity, 1e-4f, "HTML: beam 0,012 × 6");

            _boot.House.HoldDust(true);
            yield return null;
            before = dust.Mesh.vertices[0];
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(before, dust.Mesh.vertices[0], "A10: parados no ar");
        }

        [UnityTest]
        public IEnumerator Dust_FloatsInTheOtherPlacesWithAWindow()
        {
            yield return LoadScene();
            var workshop = _boot.House.Show(RoomIds.Workshop).GetComponentInChildren<SunDust>();
            yield return null;
            Assert.AreEqual(260 * 4, workshop.Mesh.vertexCount);
            Assert.AreEqual(0.35f, workshop.Opacity, 1e-4f, "HTML: beam 0,05 × 7");
            foreach (var (id, grains) in new[] { (ScreenIds.Gramophone, 260), (ScreenIds.Memories, 160) })
            {
                var dust = _boot.House.ShowScreen(id).GetComponentInChildren<SunDust>();
                yield return null;
                Assert.AreEqual(grains * 4, dust.Mesh.vertexCount, id);
                Assert.AreEqual(0.5f, dust.Opacity, 1e-4f, id);
            }
        }
    }
}
