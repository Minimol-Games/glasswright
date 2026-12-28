using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.UI.House;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>C01, C02 e C03: as placas com texto da casa. HTML: yf, gwPlacaM, me.st patio.</summary>
    public sealed class HouseSignTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Load(string locale)
        {
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(locale);
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator BackToPortuguese()
        {
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            yield return null;
        }

        private IEnumerator AssertSign(string room, string path, string text, bool glows = true)
        {
            _boot.Navigation.Enter(room);
            yield return null;
            yield return null;
            var sign = _boot.House.Current.transform.Find(path)?.GetComponentInChildren<SignPaperView>();
            Assert.IsNotNull(sign, path);
            Assert.AreEqual(text, sign.Shown, path);
            Assert.IsNotNull(sign.Texture, path);
            foreach (var r in sign.GetComponentsInChildren<Renderer>())
            {
                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                if (block.GetTexture("_BaseMap") != sign.Texture) continue;
                if (glows) Assert.IsTrue(r.sharedMaterial.IsKeywordEnabled("_EMISSION"), path + ": HTML: emissiveIntensity 0,25");
                yield break;
            }
            Assert.Fail(path + ": nenhuma face mostra o texto");
        }

        private IEnumerator AssertSigns(string workshop, string shop, string yard, string sample)
        {
            yield return AssertSign(RoomIds.Shop, "Stations/Station_DoorWorkshop", workshop);
            yield return AssertSign(RoomIds.Workshop, "Stations/Station_DoorShop", shop);
            yield return AssertSign(RoomIds.Workshop, "Stations/Station_DoorYard", yard);
            yield return AssertSign(RoomIds.Workshop, "Shell/Prop_WorkshopWindow", sample, false);
            yield return AssertSign(RoomIds.Yard, "Stations/Station_WorkshopEntrance", workshop);
            // A volta ao cômodo refaz o painel.
            yield return AssertSign(RoomIds.Shop, "Stations/Station_DoorWorkshop", workshop);
        }

        [UnityTest]
        public IEnumerator Signs_InPortuguese_SayWhereTheDoorsLead()
        {
            yield return Load("pt-BR");
            yield return AssertSigns("OFICINA", "LOJA", "PÁTIO", "Amostra da Ada");
        }

        [UnityTest]
        public IEnumerator Signs_InEnglish_FollowTheLanguage()
        {
            yield return Load("en");
            yield return AssertSigns("WORKSHOP", "SHOP", "YARD", "Ada’s sample");
        }

        [UnityTest]
        public IEnumerator DoorSign_FirstOrderAccepted_TurnsToOpen()
        {
            yield return Load("pt-BR");
            yield return AssertSign(RoomIds.Shop, "Stations/Station_DoorSign", "FECHADO", false);
            _boot.State.Orders["E01"] = OrderStage.Accepted;
            yield return null;
            yield return null;
            yield return AssertSign(RoomIds.Shop, "Stations/Station_DoorSign", "ABERTO", false);
        }
    }
}
