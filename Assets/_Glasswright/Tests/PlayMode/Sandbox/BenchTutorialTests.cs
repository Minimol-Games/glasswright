using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D10 · os textos do tutorial do montar na cena de teste da bancada (Sandbox_Bench): o objetivo na mesa do
    /// tutorial, que some ao pegar uma peça; a barra de dicas até três peças no lugar; os marcos "Borda completa" e
    /// "Metade"; e a pílula do girar da mão do gesto (HTML: X4, gwD, is, ftx_flutua, A5 girar).
    /// </summary>
    public sealed class BenchTutorialTests
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private TablePiecesPreview _preview;
        private BenchTutorialView _view;

        private IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            yield return LocalizationSettings.InitializationOperation;
            _preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            _view = Object.FindAnyObjectByType<BenchTutorialView>();
            Assert.IsNotNull(_view, "a cena sem o Hud_BenchTutorial");
            _preview.DirtyPieces = 0;
            yield return null;
            yield return null;
        }

        private static void Snap(BenchTable t, TablePiece p)
        {
            p.Position = p.Target;
            p.Rotation = 0;
            p.Back = false;
            Assert.IsTrue(t.TrySnap(p));
            t.FinishMotion();
        }

        [UnityTest]
        public IEnumerator Objective_TutorialTableShowsItAndGrabHidesIt()
        {
            yield return LoadScene();
            Assert.IsNull(_view.ObjectiveText, "fora do tutorial, sem objetivo");
            _preview.AssemblyTutorial = true;
            Assert.IsTrue(_preview.Table.Setup.Objective, "o espaço do objetivo livre de peças");
            yield return null;
            yield return null;
            StringAssert.StartsWith("Arraste as peças para a moldura", _view.ObjectiveText);

            var table = _preview.Table;
            var piece = table.Pieces.First(p => !p.Placed && p.Cluster == null);
            table.Grab(piece, piece.Position);
            yield return null;
            yield return null;
            Assert.IsNull(_view.ObjectiveText, "pegar esconde (HTML: Q7)");
            table.Drop();
            yield return null;
            yield return null;
            Assert.IsNull(_view.ObjectiveText, "e dispensa");
            Assert.IsFalse(_preview.ObjectiveSeen, "pegar não marca como visto");
        }

        [UnityTest]
        public IEnumerator HintBar_MouseItemsUntilThreePieces()
        {
            yield return LoadScene();
            yield return null;
            CollectionAssert.AreEqual(
                new[] { "Arraste as peças", "Esc", "Pausa e levantar da mesa", "Q", "Mostrar ou esconder o desenho" },
                _view.HintTexts.ToArray());
            var table = _preview.Table;
            foreach (var p in table.Pieces.Where(p => !p.Placed).Take(3)) Snap(table, p);
            yield return null;
            yield return null;
            CollectionAssert.IsEmpty(_view.HintTexts, "três peças no lugar");
        }

        [UnityTest]
        public IEnumerator Marks_BorderCompleteFloatsAboveTheBoard()
        {
            yield return LoadScene();
            var table = _preview.Table;
            foreach (var p in table.Pieces.Where(p => p.Shape.Border && !p.Placed)) Snap(table, p);
            yield return null;
            var marks = _preview.Marks.Marks;
            Assert.IsTrue(marks.Any(m => m.Text == TableMarkText.Border), "a borda escreve");
            var start = Time.realtimeSinceStartupAsDouble;
            while (!_view.MarkTexts.Any(m => m.text == "Borda completa") &&
                   Time.realtimeSinceStartupAsDouble - start < 2)
                yield return null;
            Assert.IsTrue(_view.MarkTexts.Any(m => m.text == "Borda completa"), "depois de ,35 s");
        }

        [UnityTest]
        public IEnumerator Rotate_LabelPillOverTheTurnedPiece()
        {
            yield return LoadScene();
            var table = _preview.Table;
            var turned = table.Pieces.First(p => !p.Placed && p.Rotation != 0 && p.Cluster == null);
            table.Grab(turned, turned.Position);
            yield return null;
            var hand = _preview.GestureHand;
            Assert.IsNotNull(hand);
            hand.Advance(TableGestureHand.DelayOf(GestureKind.Rotate) + .5);
            yield return null;
            yield return null;
            Assert.AreEqual("R · botão direito", _view.RotateText);
            table.Drop();
            yield return null;
            yield return null;
            Assert.IsNull(_view.RotateText, "solta, a pílula some");
        }
    }
}
