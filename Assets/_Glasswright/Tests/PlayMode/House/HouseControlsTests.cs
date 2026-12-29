using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Framework.Picking;
using Glasswright.House;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// A08 · as pílulas de controle e o botão de voltar da casa (HTML: If → Z0, #back): no cômodo, LB/RB e o cômodo
    /// anterior; de perto, a ação ou o carinho e o voltar. A pílula de uma tecla clica como a tecla.
    /// </summary>
    public sealed class HouseControlsTests : InputTestFixture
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
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            Assert.IsNotNull(_boot, "cena da casa sem o bootstrap");
            yield return null;
        }

        private Hotspot Station(string room, string id) => _boot.House.Find(room).Station(id);

        [UnityTest]
        public IEnumerator Rooms_ShowTheRoomsPillAndTheBackButton_AndBackWalksToTheShop()
        {
            yield return LoadScene();
            Assert.IsNull(_boot.Controls.BackText, "na loja não há para onde voltar");
            CollectionAssert.IsEmpty(_boot.Controls.PillTexts.Where(t => t.Contains("Cômodos")), "um cômodo visitado só");

            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            CollectionAssert.Contains(_boot.Controls.PillTexts, "Q E Cômodos");
            CollectionAssert.Contains(_boot.Controls.PillTexts, "Esc Loja");
            Assert.AreEqual("Esc Loja", _boot.Controls.BackText);

            _boot.Controls.ClickBack();
            yield return null;
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current);
        }

        [UnityTest]
        public IEnumerator Pills_NameTheButtons_AsThePadInHand()
        {
            yield return LoadScene();
            var pad = InputSystem.AddDevice<DualShockGamepad>();
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            Press(pad.dpad.right);
            yield return null;
            Release(pad.dpad.right);
            yield return null;
            CollectionAssert.Contains(_boot.Controls.PillTexts, "L1 R1 C\u00F4modos");
            Assert.AreEqual("\u25CB Loja", _boot.Controls.BackText, "HTML: Ji.ps.B");
        }

        [UnityTest]
        public IEnumerator CloseUp_TheTin_ShakeAndBackPills_ClickLikeTheKeys()
        {
            yield return LoadScene();
            _boot.State.Coins = 40;
            var tin = Station(RoomIds.Shop, "lata");
            tin.Activate();
            yield return null;
            CollectionAssert.AreEqual(new[] { "Enter Chacoalhar", "Esc Voltar" }, _boot.Controls.PillTexts.ToArray());
            Assert.AreEqual("Esc Voltar", _boot.Controls.BackText);

            _boot.Reading.Close(Time.realtimeSinceStartupAsDouble);
            _boot.Controls.ClickPill(0);
            Assert.IsNotNull(_boot.Reading.Active, "chacoalhar mostra o saldo");

            _boot.Controls.ClickPill(1);
            yield return null;
            Assert.IsNull(_boot.House.Zoomed);
        }

        [UnityTest]
        public IEnumerator CloseUp_TheCat_StrokeShowsThePurr()
        {
            yield return LoadScene();
            _boot.State.Ftue = 2;
            Station(RoomIds.Shop, "gato").Activate();
            yield return null;
            CollectionAssert.AreEqual(new[] { "Enter Carinho", "Esc Voltar" }, _boot.Controls.PillTexts.ToArray());

            _boot.Controls.ClickPill(0);
            Assert.AreEqual("<b>Rrrrr\u2026</b> <i>pequeno prazer, sem recompensa.</i>",
                _boot.Reading.Active?.Body.GetLocalizedString(), "HTML: j_");
        }

        [UnityTest]
        public IEnumerator CloseUp_ThePhoto_TurnsOverThenBack()
        {
            yield return LoadScene();
            Station(RoomIds.Shop, "foto").Activate();
            yield return null;
            Assert.AreEqual("Enter Virar o retrato", _boot.Controls.PillTexts[0]);
            _boot.Controls.ClickPill(0);
            yield return null;
            Assert.AreEqual("Enter Desvirar o retrato", _boot.Controls.PillTexts[0]);
        }

        [UnityTest]
        public IEnumerator CloseUp_TheStove_HeatsTheKettle()
        {
            // HTML: forno act GWchaleira (o balanço fica com o Juice).
            yield return LoadScene();
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            Station(RoomIds.Workshop, "forno").Activate();
            yield return null;
            CollectionAssert.AreEqual(new[] { "Enter Esquentar a chaleira", "Esc Voltar" }, _boot.Controls.PillTexts.ToArray());

            _boot.Controls.ClickPill(0);
            Assert.AreEqual("A \u00E1gua canta no fog\u00E3o. Um ch\u00E1, na caneca que a Ada deixou.",
                _boot.Reading.Active?.Body.GetLocalizedString());
            Assert.IsTrue(_boot.House.Current.GetComponentInChildren<Glasswright.House.StoveView>().Boiling, "o vapor sobe");
        }
    }
}
