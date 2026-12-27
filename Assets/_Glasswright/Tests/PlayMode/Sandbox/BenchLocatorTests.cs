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
    /// D08 · o localizador na cena da mesa (HTML: k2, localizar, _desenharLocalizador e o brilho de ultimaPeca): a
    /// tecla F localiza a peça sob o ponteiro, do quadrante ao contorno; a marca vai para a camada dos tapetes; sem o
    /// Localizador comprado ele se apaga e a tecla não faz nada; com uma peça só faltando, ela brilha.
    /// </summary>
    public sealed class BenchLocatorTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private Mouse _mouse;
        private TablePiecesPreview _preview;
        private TablePieceInput _input;
        private TableCameraRig _rig;
        private BenchMatsView _mats;
        private TableSurface _surface;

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
            _mats = Object.FindAnyObjectByType<BenchMatsView>();
            _surface = Object.FindAnyObjectByType<TableSurface>();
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

        // Uma peça solta que o ponteiro pega no centro dela.
        private TablePiece HoverOne()
        {
            var table = _preview.Table;
            var cam = _rig.Model;
            var piece = table.Pieces.First(p => !p.Placed && !p.OffTable && table.PieceAt(p.Position) == p);
            Set(_mouse.position, Pixel(cam.WorldToScreen(piece.Position)));
            return piece;
        }

        [UnityTest]
        public IEnumerator Locate_KeySteps_DrawsUnderTheMats()
        {
            yield return Load(new[] { BenchToolbar.LocatorId });
            var locator = _preview.Table.Locator;
            Assert.IsNull(_mats.Layer, "sem localizador nem tapetes, nada na camada");
            var piece = HoverOne();
            yield return null;
            yield return null;
            Assert.AreSame(piece, _input.HoverPiece);

            yield return Tap(_keyboard.fKey);
            Assert.AreSame(piece, locator.Piece);
            Assert.AreEqual(1, locator.Step);
            Assert.IsNotNull(_mats.Layer, "a região vai para a camada dos tapetes");
            Assert.AreSame(_mats.Layer, _surface.Mats);

            yield return Tap(_keyboard.fKey);
            Assert.AreEqual(2, locator.Step);
            // O botão da barra faz o mesmo (HTML: k2), com o ponteiro fora da mesa a peça é a última sob ele.
            _input.UseTool(BenchTool.Locator);
            Assert.AreEqual(3, locator.Step);
            yield return Tap(_keyboard.fKey);
            Assert.AreEqual(3, locator.Step, "o contorno é o último passo");
            Assert.Greater(locator.Time, 0, "o pulso anda com a mesa");
        }

        [UnityTest]
        public IEnumerator Locate_WithoutTheTool_ClearsAndIgnoresTheKey()
        {
            yield return Load(new[] { BenchToolbar.LocatorId });
            var locator = _preview.Table.Locator;
            HoverOne();
            yield return null;
            yield return null;
            yield return Tap(_keyboard.fKey);
            Assert.IsNotNull(locator.Piece);

            _preview.OwnedTools = new string[0];
            yield return null;
            yield return null;
            Assert.IsNull(locator.Piece, "sem a ferramenta o localizador se apaga");
            yield return Tap(_keyboard.fKey);
            Assert.IsNull(locator.Piece);
            Assert.IsNull(_mats.Layer);
        }

        [UnityTest]
        public IEnumerator LastPiece_Glows()
        {
            yield return Load(new[] { BenchToolbar.LocatorId });
            var table = _preview.Table;
            var loose = table.Pieces.Where(p => !p.Placed).ToList();
            var last = loose.Last(p => !p.OffTable);
            foreach (var p in loose)
                if (p != last && table.CanPlace(p))
                    table.PlaceDirect(p);
            yield return null;
            yield return null;
            Assume.That(TableLocator.LastPiece(table), Is.SameAs(last), "o corte deixou outras peças sem lugar");
            Assert.IsNotNull(_mats.Layer, "a última peça brilha na camada dos tapetes");
        }

        [UnityTest]
        public IEnumerator RightSpot_HeldPieceNearItsPlace_Glows()
        {
            yield return Load(new string[0]);
            var table = _preview.Table;
            var piece = HoverOne();
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Assert.AreSame(piece, table.Held);
            Assert.IsNull(_preview.RightSpot.Piece, "longe do lugar");
            Set(_mouse.position, Pixel(_rig.Model.WorldToScreen(piece.Target + table.SnapDistance)));
            yield return null;
            yield return null;
            Assert.AreSame(piece, _preview.RightSpot.Piece, "HTML: brilhoAlvo");
            Assert.IsNotNull(_mats.Layer);
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
            Assert.IsNull(_preview.RightSpot.Piece);
        }
    }
}
