using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D10 · o rótulo do girar na cena da mesa (HTML: A5, a pílula acima do arco): pegar uma peça virada mostra
    /// "R · botão direito" depois de ,9 s parado, some ao soltar, e "LB · RB" depois de um botão do gamepad.
    /// </summary>
    public sealed class BenchGestureLabelTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private Gamepad _pad;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _pad = InputSystem.AddDevice<Gamepad>();
        }

        [UnityTest]
        public IEnumerator Label_KeysThenShoulders_AndHiddenOnDrop()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            preview.ToolIntroOn = false;
            var view = Object.FindAnyObjectByType<BenchGestureLabelView>();
            for (var k = 0; k < 120 && view.Text("bench.gesture.rotate", "R") == null; k++) yield return null;
            yield return null;
            yield return null;
            Assert.IsFalse(view.Shown);

            var table = preview.Table;
            Assert.IsTrue(table.Setup.Rotation, "a mesa de teste gira");
            var piece = table.Pieces.First(p => !p.Placed && p.Rotation != 0 && p.Cluster == null);
            table.Grab(piece, piece.Position);
            yield return null;
            preview.GestureHand.Advance(TableGestureHand.DelayOf(GestureKind.Rotate) + .5);
            yield return null;
            yield return null;
            Assert.IsTrue(view.Shown);
            Assert.AreEqual("R · botão direito", view.PillText);

            table.Drop();
            yield return null;
            yield return null;
            Assert.IsFalse(view.Shown, "solta, o rótulo some");

            // O ombro com a peça na mão giraria; o gamepad entra antes de pegar de novo.
            Press(_pad.leftShoulder);
            yield return null;
            Release(_pad.leftShoulder);
            yield return null;
            table.Grab(piece, piece.Position);
            yield return null;
            preview.GestureHand.Advance(TableGestureHand.DelayOf(GestureKind.Rotate) + .5);
            yield return null;
            yield return null;
            Assert.IsTrue(view.Shown);
            Assert.AreEqual("LB · RB", view.PillText);

            table.Drop();
            yield return null;
            yield return null;
            Assert.IsFalse(view.Shown);
        }
    }
}
