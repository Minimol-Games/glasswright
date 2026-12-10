using System.Collections;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D08 · a referência na cena da mesa: o cartão no canto abre com a mesa (opção "janela"), Q, a legenda do canto e o
    /// botão da barra o escondem e mostram, a moldura tracejada fica no lugar dele, as peças evitam o canto só com ele
    /// aberto; na opção "mesa" o desenho vai ao tabuleiro e o canto só tem a legenda.
    /// </summary>
    public sealed class BenchReferenceTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private Mouse _mouse;
        private TablePiecesPreview _preview;
        private BenchToolbarView _view;
        private TableSurface _surface;
        private TableCameraRig _rig;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Load(ReferenceMode mode)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            yield return LocalizationSettings.InitializationOperation;
            _preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            _preview.DirtyPieces = 0;
            _preview.Reference = mode;
            _preview.Cut = CutKind.Classic;
            yield return null;
            yield return null;
            _view = Object.FindAnyObjectByType<BenchToolbarView>();
            _surface = Object.FindAnyObjectByType<TableSurface>();
            _rig = Object.FindAnyObjectByType<TableCameraRig>();
        }

        private static Vector2 PanelToPixel(VisualElement e, Vector2 panelPoint)
        {
            var p0 = RuntimePanelUtils.ScreenToPanel(e.panel, Vector2.zero);
            var p1 = RuntimePanelUtils.ScreenToPanel(e.panel, new Vector2(100, 100));
            var scale = (p1 - p0) / 100;
            var screen = new Vector2((panelPoint.x - p0.x) / scale.x, (panelPoint.y - p0.y) / scale.y);
            return new Vector2(screen.x, Screen.height - screen.y);
        }

        private IEnumerator Click(VisualElement e)
        {
            Set(_mouse.position, PanelToPixel(e, e.worldBound.center));
            yield return null;
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
        }

        private IEnumerator TapQ()
        {
            Press(_keyboard.qKey);
            yield return null;
            Release(_keyboard.qKey);
            yield return null;
            yield return null;
        }

        private bool FrameShown => !_view.Element("tools-ref-frame").ClassListContains("gw-escondido");

        [UnityTest]
        public IEnumerator Window_QLabelAndButton_ToggleTheCard()
        {
            yield return Load(ReferenceMode.Window);
            var table = _preview.Table;
            Assert.IsTrue(_view.ReferenceCardShown, "a mesa abre com o cartão");
            Assert.AreEqual("esconder o desenho", _view.ReferenceText);
            Assert.IsFalse(FrameShown);
            Assert.IsTrue(table.Setup.ReferenceWindow, "as peças evitam o canto");
            Assert.IsTrue(_rig.Model.ReferenceWindowOpen);
            Assert.IsFalse(_surface.ReferenceOnBoard);
            var card = _view.Element("tools-ref");
            Assert.IsTrue(_view.IsOver(PanelToPixel(card, card.worldBound.center)), "o cartão segura o clique");

            yield return TapQ();
            Assert.IsFalse(_view.ReferenceCardShown);
            Assert.AreEqual("ver o desenho", _view.ReferenceText);
            Assert.IsTrue(FrameShown, "a moldura tracejada fica no lugar");
            Assert.IsFalse(table.Setup.ReferenceWindow);
            Assert.IsFalse(_rig.Model.ReferenceWindowOpen);

            yield return Click(_view.Element("tools-ref-label"));
            Assert.IsTrue(_view.ReferenceCardShown, "a legenda mostra de novo");

            yield return Click(_view.Element("tools-reference"));
            Assert.IsFalse(_view.ReferenceCardShown, "o botão da barra esconde");
            Assert.IsFalse(_view.Element("tools-reference").ClassListContains("t06-ferr__botao--apertado"));
        }

        [UnityTest]
        public IEnumerator Table_DrawsOnTheBoard_CornerWithoutFrame()
        {
            yield return Load(ReferenceMode.Table);
            Assert.IsTrue(_surface.ReferenceOnBoard);
            Assert.IsFalse(_view.ReferenceCardShown);
            Assert.AreEqual("esconder o desenho", _view.ReferenceText);
            Assert.IsFalse(FrameShown);
            Assert.IsFalse(_preview.Table.Setup.ReferenceWindow);
            Assert.IsTrue(_view.Element("tools-reference").ClassListContains("t06-ferr__botao--apertado"));

            yield return TapQ();
            Assert.IsFalse(_surface.ReferenceOnBoard);
            Assert.AreEqual("ver o desenho", _view.ReferenceText);
            Assert.IsFalse(FrameShown, "sem moldura no modo da mesa");
        }

        [UnityTest]
        public IEnumerator Off_NoButtonNoCorner_QDoesNothing()
        {
            yield return Load(ReferenceMode.Off);
            Assert.IsNull(_view.Element("tools-reference"));
            Assert.IsNull(_view.ReferenceText);
            yield return TapQ();
            Assert.IsFalse(_surface.ReferenceOnBoard);
            Assert.IsFalse(_view.ReferenceCardShown);
        }
    }
}
