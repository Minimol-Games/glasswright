using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Tools;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D10 · as ferramentas que a Ada apresenta na cena da mesa (HTML: ftxA, ftxTut, na, is, ftxA_isso): o bilhete da
    /// referência e o objetivo ao abrir, o "Isso." na primeira peça, a borda só depois da terceira, com a tecla no
    /// bilhete, e o botão que só entra na barra depois de apresentado.
    /// </summary>
    public sealed class BenchToolIntroTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private TablePiecesPreview _preview;
        private TablePieceInput _input;
        private BenchToolbarView _view;
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Load(bool intro, bool tutorial)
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
            _preview.ToolLevel = 0;
            _preview.OwnedTools = new string[0];
            _preview.Cut = CutKind.Classic;
            _preview.ToolIntroOn = intro;
            _preview.ToolTutorial = tutorial;
            yield return null;
            yield return null;
            _input = Object.FindAnyObjectByType<TablePieceInput>();
            _view = Object.FindAnyObjectByType<BenchToolbarView>();
            // HTML: setTimeout(ftxA_prox, 400) depois de pôr a mesa.
            yield return new WaitForSeconds(.5f);
        }

        private IEnumerator PlaceOne()
        {
            var table = _preview.Table;
            table.PlaceDirect(table.Pieces.First(p => !p.Placed && !p.Fixed && !p.OffTable && table.CanPlace(p)));
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Tutorial_ReferenceNoteObjectiveThenBorderAfterThreePieces()
        {
            yield return Load(true, true);
            var intro = _preview.Intro;
            CollectionAssert.AreEqual(new[] { ToolIntro.Reference }, intro.Current, "a referência abre sem cartão");
            Assert.AreEqual("Deixe o desenho sempre à vista. Olhar o cartão não é cola, é ofício.", _view.AdaNoteText);
            Assert.IsTrue(_view.IsNew(BenchTool.Reference), "o botão do bilhete fica destacado");
            Assert.IsNull(_view.Element("tools-border"), "a borda ainda não foi apresentada");
            Assert.AreEqual(
                "Arraste as peças para a moldura. A peça certa encaixa sozinha quando chega perto do lugar.",
                _view.ObjectiveText);

            yield return PlaceOne();
            Assert.IsNull(_view.ObjectiveText, "o objetivo some na primeira peça");
            Assert.AreEqual("Isso.", _view.FloatText);
            Assert.IsTrue(_preview.IntroState.ObjectiveSeen);
            Assert.IsTrue(_preview.IntroState.ToolIntros[ToolIntro.Reference].Used, "o encaixe usa a referência");
            Assert.IsNull(_view.AdaNoteText);
            Assert.IsFalse(_view.IsNew(BenchTool.Reference));

            yield return new WaitForSeconds(.4f);
            Assert.IsNull(intro.Current, "a borda espera a terceira peça");
            yield return PlaceOne();
            yield return PlaceOne();
            yield return new WaitForSeconds(.4f);
            // E08 · a borda pede o cartão de ferramenta nova; o bilhete só vem no "Entendi".
            var card = Object.FindAnyObjectByType<ToolCardView>();
            Assert.IsTrue(card.Shown, "o cartão da borda");
            Assert.IsNull(intro.Current);
            yield return new WaitForSeconds(.7f);
            Press(_keyboard.enterKey);
            yield return null;
            Release(_keyboard.enterKey);
            yield return null;
            yield return null;
            CollectionAssert.AreEqual(new[] { ToolIntro.Border }, intro.Current);
            Assert.IsNotNull(_view.Element("tools-border"), "apresentada, a borda entra na barra");
            Assert.AreEqual("Comece pela borda. Quem cerca o desenho já sabe onde ele mora.", _view.AdaNoteText);
            Assert.AreEqual("Tecla B", _view.AdaNoteKey);

            _input.UseTool(BenchTool.Border);
            yield return null;
            Assert.IsTrue(_preview.IntroState.ToolIntros[ToolIntro.Border].Used);
            Assert.IsNull(_view.AdaNoteText, "usar fecha o bilhete");
        }

        [UnityTest]
        public IEnumerator Off_NoNoteAndEveryButton()
        {
            yield return Load(false, false);
            Assert.IsFalse(_preview.Intro.On);
            Assert.IsNull(_view.AdaNoteText);
            Assert.IsNull(_view.ObjectiveText);
            Assert.IsNotNull(_view.Element("tools-border"));
        }
    }
}
