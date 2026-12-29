using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Core.State;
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
        public IEnumerator Label_NamesTheStationOverIt_AndThePillSaysTheVerb()
        {
            // HTML: #label do hub (nome e tecla, no topo da caixa do objeto) e If (GWverboCasa).
            yield return LoadScene();
            var door = Station(RoomIds.Shop, "porta");
            _boot.Input.Focus(door);
            yield return null;
            yield return null;
            Assert.AreEqual("Porta da rua \u00B7 Mapa Enter", _boot.Captions.CurrentLabel);
            Assert.AreEqual("Enter Abrir o mapa", _boot.Controls.PillTexts[0]);

            Assert.IsTrue(door.TryGetVisibleBounds(out var box));
            var top = _boot.Input.Camera.WorldToViewportPoint(new Vector3(box.center.x, box.max.y, box.center.z));
            Assert.AreEqual(top.x, _boot.Captions.LabelPoint.x, .01f);
            Assert.AreEqual(1 - top.y, _boot.Captions.LabelPoint.y, .01f);

            _boot.Input.Focus(Station(RoomIds.Shop, "ofi"));
            yield return null;
            Assert.AreEqual("PORTA Oficina Enter", _boot.Captions.CurrentLabel, "HTML: st.kind room");
            Assert.AreEqual("Enter Atravessar", _boot.Controls.PillTexts[0]);
        }

        [UnityTest]
        public IEnumerator Label_FollowsTheState()
        {
            yield return LoadScene();
            _boot.State.Coins = 40;
            _boot.Input.Focus(Station(RoomIds.Shop, "lata"));
            yield return null;
            Assert.AreEqual("Lata \u00B7 40 xelins Enter", _boot.Captions.CurrentLabel, "HTML: be05d51f");

            _boot.State.MailDone = true;
            _boot.Input.Focus(Station(RoomIds.Shop, "cor"));
            yield return null;
            Assert.AreEqual("Correspond\u00EAncia \u00B7 sem cartas novas", _boot.Captions.CurrentLabel, "sem a tecla");
            Assert.IsFalse(_boot.Controls.PillTexts.Any(t => t.Contains("Abrir")), "HTML: dyn sem dynA, sem a p\u00EDlula");

            _boot.State.Sheets["vit"] = 1;
            _boot.Input.Focus(Station(RoomIds.Shop, "vit"));
            yield return null;
            Assert.AreEqual("Puxar o len\u00E7ol \u00B7 Gramofone Enter", _boot.Captions.CurrentLabel);
            Assert.AreEqual("Enter Puxar o len\u00E7ol", _boot.Controls.PillTexts[0]);
        }

        [UnityTest]
        public IEnumerator Label_OnTheMailDesk_StaysAtTheFoot_WithTheKeyFirst()
        {
            // HTML: lblX 50, lblY 99, para n\u00E3o cobrir a carta.
            yield return LoadScene();
            _boot.State.MailDone = false;
            _boot.State.Mail.Clear();
            _boot.State.Mail.Add(MailItem.LetterFrom("ada2"));
            Station(RoomIds.Shop, "cor").Activate();
            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            yield return null;
            Assert.AreEqual("Enter Abrir a carta", _boot.Captions.CurrentLabel);
            Assert.AreEqual(new Vector2(.5f, .99f), _boot.Captions.LabelPoint);
        }

        [UnityTest]
        public IEnumerator Screens_ShowTheBackButton_AndHideTheStatusCorner()
        {
            // HTML: j0, #back "Voltar" em toda tela 3D e #gwHud s\u00F3 na cena "A".
            yield return LoadScene();
            _boot.State.Accepted = true;
            yield return null;
            Assert.IsTrue(_boot.Status.Shown);
            _boot.Navigation.OpenScreen(ScreenIds.Map);
            yield return null;
            yield return null;
            Assert.AreEqual("Esc Voltar", _boot.Controls.BackText);
            Assert.IsFalse(_boot.Status.Shown);
            Assert.IsFalse(_boot.Status.PauseShown);
            Assert.IsNull(_boot.Captions.Frame, "HTML: noFrame nos alfinetes");

            yield return new WaitForSecondsRealtime(.4f);
            Assert.IsNull(_boot.Owner.Top);
            _boot.Controls.ClickBack();
            yield return null;
            yield return null;
            Assert.IsNull(_boot.Navigation.Screen, "o bot\u00E3o clica como o Esc");
            Assert.IsTrue(_boot.Status.Shown);
        }

        [UnityTest]
        public IEnumerator Frame_SurroundsTheFocus_OnTheScreensOnly()
        {
            // HTML: GWfocoForma, a moldura tracejada; nos c\u00F4modos basta o contorno.
            yield return LoadScene();
            _boot.Input.Focus(Station(RoomIds.Shop, "porta"));
            yield return null;
            yield return null;
            Assert.IsNull(_boot.Captions.Frame);

            _boot.Navigation.OpenScreen(ScreenIds.Gramophone);
            yield return null;
            yield return null;
            var focus = _boot.Input.Focused;
            Assert.IsNotNull(focus);
            Assert.IsTrue(focus.TryGetVisibleBounds(out var bounds));
            var frame = _boot.Captions.Frame;
            Assert.IsNotNull(frame, focus.name);
            var center = _boot.Input.Camera.WorldToViewportPoint(bounds.center);
            Assert.IsTrue(frame.Value.Contains(new Vector2(center.x * 100, (1 - center.y) * 100)));

            // HTML: obj: a.crank com hit: v, a moldura segue a manivela e n\u00E3o a caixa do clique.
            _boot.Gramophone.CrankSpot.SetFocused(true);
            Assert.IsTrue(_boot.Gramophone.CrankSpot.TryGetVisibleBounds(out var crank));
            var drawn = _boot.Gramophone.Crank.GetComponentInChildren<Renderer>().bounds;
            foreach (var r in _boot.Gramophone.Crank.GetComponentsInChildren<Renderer>()) drawn.Encapsulate(r.bounds);
            Assert.Less(Vector3.Distance(drawn.size, crank.size), 1e-3f);
            _boot.Gramophone.CrankSpot.SetFocused(false);

            _boot.Confirm.Show("?", "Sim", () => { }, "N\u00E3o", () => { });
            yield return null;
            yield return null;
            Assert.IsNull(_boot.Captions.Frame, "HTML: body.gwNextOpen");
            Assert.IsNull(_boot.Captions.CurrentLabel);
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
            StringAssert.EndsWith(" \u2715", _boot.Captions.CurrentLabel, "HTML: Ji.ps.A");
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
