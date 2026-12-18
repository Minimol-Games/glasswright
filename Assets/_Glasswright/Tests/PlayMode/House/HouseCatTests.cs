using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Framework.Reading;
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
    /// C01 · o gato da loja muda de lugar com a hora (HTML: catSync, CASA-05): balcão de manhã, poça de sol do janelão
    /// à tarde, lamparina à noite; olhar o gato mostra a legenda daquele canto.
    /// </summary>
    public sealed class HouseCatTests : InputTestFixture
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
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            Assert.IsNotNull(_boot, "cena da casa sem o bootstrap");
            yield return null;
        }

        private ShopCatView Cat => _boot.House.Find(RoomIds.Shop).Station("gato").GetComponent<ShopCatView>();

        private static void AssertAt(ShopCatView cat, float x, float y, float z)
        {
            var p = cat.transform.position;
            Assert.AreEqual(x, p.x, 0.01f, "x");
            Assert.AreEqual(y, p.y, 0.01f, "y");
            Assert.AreEqual(z, p.z, 0.01f, "z");
        }

        [UnityTest]
        public IEnumerator Cat_Morning_SleepsOnTheCounter()
        {
            yield return LoadScene();

            Assert.AreEqual(ShopCat.Counter, Cat.Spot);
            AssertAt(Cat, 2.65f, 0.98f, -1.6f);

            Cat.GetComponent<Glasswright.Framework.Picking.Hotspot>().Activate();
            var active = _boot.Reading.Active;
            Assert.IsNotNull(active, "legenda do gato");
            Assert.AreEqual(ReadingKind.Caption, active.Kind);
            Assert.AreEqual("O gato dorme no canto quente do balcão.", active.Body.GetLocalizedString());
        }

        [UnityTest]
        public IEnumerator Cat_AfternoonAndNight_MovesToTheSunThenTheLamp()
        {
            yield return LoadScene();

            _boot.House.SetHour(HouseHour.Afternoon);
            _boot.SyncCat();
            Assert.AreEqual(ShopCat.SunPool, Cat.Spot);
            AssertAt(Cat, -0.55f, 0f, 2.5f);
            Assert.AreEqual("O gato foi para a poça de sol do janelão.", Cat.Caption.GetLocalizedString());

            _boot.House.SetHour(HouseHour.Night);
            _boot.SyncCat();
            Assert.AreEqual(ShopCat.Lamp, Cat.Spot);
            AssertAt(Cat, -2.45f, 0.98f, -1.05f);
            Assert.AreEqual("O gato escolheu o canto da lamparina.", Cat.Caption.GetLocalizedString());
        }
    }
}
