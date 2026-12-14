using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Bench.Tools;
using Glasswright.UI.Bench;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D08 · a lupa na cena da mesa (HTML: w, Cs e ftq_etiquetaLupa): a tecla L e o botão ligam e desligam; ligada,
    /// o círculo segue o ponteiro com a imagem da câmera da lupa e a etiqueta do vidro da peça sob ele; sem a Lupa
    /// comprada ela desliga e a tecla não faz nada.
    /// </summary>
    public sealed class BenchMagnifierTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private Mouse _mouse;
        private TablePiecesPreview _preview;
        private TablePieceInput _input;
        private TableCameraRig _rig;
        private BenchMagnifierView _view;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Load(string[] owned)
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
            _preview.OwnedTools = owned;
            yield return null;
            yield return null;
            _input = Object.FindAnyObjectByType<TablePieceInput>();
            _rig = Object.FindAnyObjectByType<TableCameraRig>();
            _view = Object.FindAnyObjectByType<BenchMagnifierView>();
        }

        private Vector2 Pixel(double2 logical)
        {
            var v = _rig.Viewport;
            return new Vector2((float)(v.Rect.x * v.Width + logical.x * v.Scale),
                (float)(v.Rect.y * v.Height + (TableLayout.ScreenHeight - logical.y) * v.Scale));
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Magnifier_KeyToggles_LensFollowsThePointerWithTheGlassLabel()
        {
            yield return Load(new[] { BenchToolbar.MagnifierId });
            var table = _preview.Table;
            var cam = _rig.Model;
            var piece = table.Pieces.First(p => !p.Placed && !p.OffTable && !p.IsLead &&
                                                TableMagnifier.PieceUnder(table, p.Position) == p);
            var at = cam.WorldToScreen(piece.Position);
            Set(_mouse.position, Pixel(at));
            yield return null;
            Assert.IsFalse(_view.LensShown, "a lupa começa desligada");

            yield return Tap(_keyboard.lKey);
            Assert.IsTrue(_input.MagnifierOn);
            Assert.IsTrue(_view.LensShown);
            Assert.AreEqual((float)at.x, _view.Center.x, .5f);
            Assert.AreEqual((float)at.y, _view.Center.y, .5f);
            Assert.IsNotNull(_view.LabelShown, "a etiqueta da peça sob o ponteiro (HTML: ftq_etiquetaLupa)");
            StringAssert.StartsWith(_view.Label(TableMagnifier.GlassOf(piece), null) + " · ", _view.LabelShown,
                "o vidro e a cor da peça (HTML: ftq_nomeVidro)");

            // Fora das peças a lupa fica, sem etiqueta.
            Set(_mouse.position, Pixel(new double2(960, 60)));
            yield return null;
            yield return null;
            Assume.That(TableMagnifier.PieceUnder(table, cam.ScreenToWorld(new double2(960, 60))), Is.Null);
            Assert.IsTrue(_view.LensShown);
            Assert.IsNull(_view.LabelShown);

            // O botão da barra faz o mesmo (HTML: lupa).
            _input.UseTool(BenchTool.Magnifier);
            yield return null;
            Assert.IsFalse(_input.MagnifierOn);
            Assert.IsFalse(_view.LensShown);
        }

        [UnityTest]
        public IEnumerator Magnifier_WithoutTheTool_TurnsOffAndIgnoresTheKey()
        {
            yield return Load(new[] { BenchToolbar.MagnifierId });
            Set(_mouse.position, Pixel(new double2(960, 540)));
            yield return Tap(_keyboard.lKey);
            Assert.IsTrue(_view.LensShown);

            _preview.OwnedTools = new string[0];
            yield return null;
            yield return null;
            Assert.IsFalse(_input.MagnifierOn, "sem a ferramenta a lupa desliga");
            Assert.IsFalse(_view.LensShown);
            yield return Tap(_keyboard.lKey);
            Assert.IsFalse(_input.MagnifierOn);
        }
    }
}
