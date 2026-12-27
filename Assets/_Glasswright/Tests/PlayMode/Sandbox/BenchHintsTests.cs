using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D04 · a barra de dicas da montagem na cena da mesa (HTML: .gw-dicas, gwDicasTick; prefab Hud_BenchHints): as
    /// teclas no começo, os botões depois do gamepad, as teclas de novo depois do mouse, e a barra que some na
    /// terceira peça encaixada.
    /// </summary>
    public sealed class BenchHintsTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";
        private Mouse _mouse;
        private Gamepad _gamepad;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
        }

        [UnityTest]
        public IEnumerator Hints_KeysThenGamepadThenKeys_AndHiddenAfterThreePieces()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            preview.ToolIntroOn = false;
            preview.DirtyPieces = 0;
            var view = Object.FindAnyObjectByType<BenchHintsView>();
            Assert.IsNotNull(view, "cena sem a barra de dicas");
            for (var k = 0; k < 120 && view.Text("bench.hints.drag") == null; k++) yield return null;
            yield return null;
            yield return null;

            // No começo: arrastar, Esc e Q.
            Assert.IsTrue(view.Shown);
            CollectionAssert.AreEqual(new[]
            {
                view.Text("bench.hints.drag"), view.Text("bench.hints.pause"), view.Text("bench.hints.reference"),
            }, view.ItemTexts);
            CollectionAssert.AreEqual(new[] { "Esc", "Q" }, view.KeyTexts);
            Assert.IsFalse(view.ShowsGamepad);

            // O gamepad troca para A, B, LB · RB e Y.
            Press(_gamepad.rightShoulder);
            yield return null;
            Release(_gamepad.rightShoulder);
            yield return null;
            Assert.IsTrue(view.ShowsGamepad);
            CollectionAssert.AreEqual(new[] { "A", "B", "LB", "RB", "Y" }, view.KeyTexts);
            Assert.AreEqual(view.Text("bench.hints.rotate"), view.ItemTexts[2]);

            // Outro controle na mão: os nomes são os da marca dele (HTML: mo e Z8).
            var dualShock = InputSystem.AddDevice<DualShockGamepad>();
            Press(dualShock.rightShoulder);
            yield return null;
            Release(dualShock.rightShoulder);
            yield return null;
            CollectionAssert.AreEqual(new[] { "\u2715", "\u25CB", "L1", "R1", "\u25B3" }, view.KeyTexts);
            Press(_gamepad.rightShoulder);
            yield return null;
            Release(_gamepad.rightShoulder);
            yield return null;
            CollectionAssert.AreEqual(new[] { "A", "B", "LB", "RB", "Y" }, view.KeyTexts);

            // O mouse que anda volta às teclas.
            Set(_mouse.delta, new Vector2(12, 0));
            yield return null;
            Assert.IsFalse(view.ShowsGamepad);

            // A terceira peça encaixada tira a barra.
            var table = preview.Table;
            foreach (var p in table.Pieces.Where(p => !p.Placed).Take(2).ToList()) table.PlaceDirect(p);
            yield return null;
            Assert.IsTrue(view.Shown);
            table.PlaceDirect(table.Pieces.First(p => !p.Placed));
            yield return null;
            Assert.IsFalse(view.Shown, "HTML: v.feitas − gwD.base < 3");
        }
    }
}
