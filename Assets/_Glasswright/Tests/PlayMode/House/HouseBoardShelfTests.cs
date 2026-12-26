using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.UI.Hud;
using Glasswright.UI.Paper;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// E06 · a estante de pranchas: abre pelo cavalete, leva uma prancha à mesa, diz por que não dá e desfaz com pergunta
    /// (HTML: SCR.pran).
    /// </summary>
    public sealed class HouseBoardShelfTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Keyboard _keyboard;
        private Gamepad _gamepad;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
        }

        private BoardShelfView Screen => _boot.BoardsScreen;

        private BoardShelfPage Page => Screen.Page;

        private IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            yield return null;
            var s = _boot.State;
            s.Sheets.Clear();
            s.Mail.Clear();
            s.Coins = 90;
            s.CurrentOrder = null;
            s.ActiveBoard = null;
            s.BoardRack.Clear();
            _boot.Navigation.Enter(RoomIds.Workshop);
        }

        private static GalleryBoard Board(string glass, bool debited, bool copy = false) => new GalleryBoard
        {
            StainedGlass = glass, Cut = "classico", Size = 48, Scale = "real", Pieces = 48, Value = 55, Debited = debited, AlreadySold = copy,
            Need = new GlassAmounts().Set("rb", 0.4),
        };

        private static float PanelOrder(Component view) => view.GetComponent<UIDocument>().panelSettings.sortingOrder;

        private IEnumerator Wait(float seconds)
        {
            var until = Time.unscaledTimeAsDouble + seconds;
            while (Time.unscaledTimeAsDouble < until) yield return null;
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stand_OpensTheRack_AndTheNewBoardWaitsForTheFirstDelivery()
        {
            yield return Load();
            _boot.State.GalleryUnlocked = false;
            _boot.House.Find(RoomIds.Workshop).Station("cav").Activate();
            yield return null;
            Assert.IsTrue(Screen.Shown);
            Assert.AreEqual("Uma prancha nova", Screen.TextOf("pran-nome"));
            StringAssert.Contains("depois da primeira entrega", Screen.TextOf("pran-pequeno"));
            Assert.IsNull(Screen.TextOf("pran-levar-texto"));
            yield return Tap(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(Screen.Shown);
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current, "o Esc não atravessa para a casa");
        }

        [UnityTest]
        public IEnumerator Boards_AreListed_TakenToTheTable_AndRefusedWithoutGlass()
        {
            yield return Load();
            var s = _boot.State;
            s.Orders["E03"] = OrderStage.Accepted;
            s.CurrentOrder = "E03";
            s.Measured = s.Built = false;
            s.Panels = PanelsLocation.None;
            s.BoardRack.Add(Board("V02", false, true));
            s.BoardRack.Add(Board("V01", true));
            GlassFlow.Init(s, _boot.Content);
            s.Glass.Stock.Set("rb", 0);
            s.Glass.Ordered = s.Glass.Cargo = null;
            _boot.OpenBoards();
            yield return null;
            Assert.AreEqual(4, Page.Cards.Count);
            Assert.AreEqual("ENCOMENDA DE AGATHA PENROSE", Screen.TextOf("pran-cab"));
            CollectionAssert.AreEqual(new[] { "69", "50 xelins na entrega", "Falta medir a janela" }, Page.Cards[0].Facts.Select(f => f.Value));
            Assert.IsNull(Screen.TextOf("pran-levar-texto"), "a encomenda não tem botões");

            yield return Tap(_keyboard.rightArrowKey);
            CollectionAssert.AreEqual(new[] { "0 de 48", "Cópia · Bath paga 55 xelins", "Falta vidro" }, Page.Cards[1].Facts.Select(f => f.Value));
            Assert.AreEqual("Bandeira · Clássico", Screen.TextOf("pran-lugar"));
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(Screen.Shown);
            StringAssert.StartsWith("Ainda falta vidro para esta prancha: Rubis 0,4", Screen.TextOf("pran-aviso"));

            yield return Tap(_gamepad.dpad.right);
            Assert.IsNull(Screen.TextOf("pran-aviso"));
            yield return Tap(_gamepad.buttonSouth);
            yield return null;
            Assert.IsFalse(Screen.Shown);
            Assert.AreEqual("V01", s.ActiveBoard.StainedGlass);
            Assert.AreSame(_boot.House.Find(RoomIds.Workshop).Station("mesa"), _boot.Input.Focused);
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            Assert.AreSame(s.ActiveBoard, _boot.BenchBoard, "HTML: NV.prsLevar → NV.galMesa");
        }

        [UnityTest]
        public IEnumerator Undo_Asks_AndGivesTheGlassBack()
        {
            yield return Load();
            var s = _boot.State;
            s.GlassMode = GlassMode.On;
            GlassFlow.Init(s, _boot.Content);
            s.Glass.Stock.Set("rb", 0);
            s.BoardRack.Add(Board("V01", true));
            _boot.OpenBoards();
            yield return null;
            yield return Tap(_keyboard.deleteKey);
            Assert.IsTrue(_boot.Confirm.Shown);
            Assert.Greater(PanelOrder(_boot.Confirm), PanelOrder(Screen), "a pergunta fica por cima do papel");
            yield return Wait(ConfirmView.AcceptDelay + 0.1f);
            yield return Tap(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(_boot.Confirm.Shown);
            Assert.IsTrue(Screen.Shown, "o Esc fecha só a pergunta");
            Assert.AreEqual(1, s.BoardRack.Count);

            yield return Tap(_keyboard.deleteKey);
            yield return Wait(ConfirmView.AcceptDelay + 0.1f);
            yield return Tap(_keyboard.leftArrowKey);
            yield return Tap(_keyboard.enterKey);
            yield return null;
            CollectionAssert.IsEmpty(s.BoardRack);
            Assert.AreEqual(0.4, s.Glass.Stock.Get("rb"), 1e-9);
            Assert.IsTrue(Screen.Shown, "o Enter da pergunta não abre a pasta");
            Assert.IsTrue(Page.Cards.Single().New);
        }
    }
}
