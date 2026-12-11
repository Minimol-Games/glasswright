using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D08 · a peça contra a luz na cena da mesa (HTML: contra_luz, ys e ws): segurar Espaço sobre uma peça solta a
    /// ergue, maior, com o véu e a etiqueta do vidro, centrada no ponteiro; soltar a tecla desce; sobre a mesa vazia
    /// nada sobe.
    /// </summary>
    public sealed class BenchCloseUpTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private Mouse _mouse;
        private TablePiecesPreview _preview;
        private TablePieceInput _input;
        private TableCameraRig _rig;
        private BenchCloseUpView _view;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            _preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            _preview.DirtyPieces = 0;
            _preview.ToolLevel = 2;
            _preview.Cut = CutKind.Classic;
            yield return null;
            yield return null;
            _input = Object.FindAnyObjectByType<TablePieceInput>();
            _rig = Object.FindAnyObjectByType<TableCameraRig>();
            _view = Object.FindAnyObjectByType<BenchCloseUpView>();
        }

        private Vector2 Pixel(double2 logical)
        {
            var v = _rig.Viewport;
            return new Vector2((float)(v.Rect.x * v.Width + logical.x * v.Scale),
                (float)(v.Rect.y * v.Height + (TableLayout.ScreenHeight - logical.y) * v.Scale));
        }

        [UnityTest]
        public IEnumerator CloseUp_HoldOverALoosePiece_RaisesItBiggerWithTheLabel_ReleaseLowers()
        {
            yield return Load();
            var table = _preview.Table;
            var cam = _rig.Model;
            var piece = table.Pieces.First(p => !p.Placed && !p.OffTable && !p.IsLead &&
                                                TableMagnifier.PieceUnder(table, p.Position) == p);
            var at = cam.WorldToScreen(piece.Position);
            Set(_mouse.position, Pixel(at));
            yield return null;
            yield return null;
            Assume.That(_input.HoverPiece, Is.SameAs(piece));
            Assert.IsFalse(_view.Shown, "a peça começa na mesa");

            Press(_keyboard.spaceKey);
            yield return null;
            yield return null;
            Assert.AreSame(piece, _input.CloseUp.Piece);
            Assert.IsTrue(_view.Shown);
            var rect = _view.PieceRect;
            var side = math.max(rect.width, rect.height);
            // HTML: ws, o lado maior com pelo menos 220 px e o dobro do zoom.
            Assert.GreaterOrEqual(side, 219.9f);
            var c = TableCloseUp.Center(at, rect.width, rect.height);
            Assert.AreEqual((float)c.x, rect.center.x, .5f);
            Assert.AreEqual((float)c.y, rect.center.y, .5f);
            Assert.IsNotNull(_view.LabelShown, "a etiqueta do vidro (HTML: ftq_etiquetaClose)");

            Release(_keyboard.spaceKey);
            yield return null;
            yield return null;
            Assert.IsNull(_input.CloseUp.Piece);
            Assert.IsFalse(_view.Shown);
        }

        [UnityTest]
        public IEnumerator CloseUp_OverTheEmptyTable_RaisesNothing()
        {
            yield return Load();
            var cam = _rig.Model;
            var empty = new double2(960, 60);
            Assume.That(TableMagnifier.PieceUnder(_preview.Table, cam.ScreenToWorld(empty)), Is.Null);
            Set(_mouse.position, Pixel(empty));
            yield return null;
            Press(_keyboard.spaceKey);
            yield return null;
            yield return null;
            Assert.IsTrue(_input.CloseUp.Holding);
            Assert.IsNull(_input.CloseUp.Piece);
            Assert.IsFalse(_view.Shown);
            Release(_keyboard.spaceKey);
            yield return null;
        }
    }
}
