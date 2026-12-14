using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D10 · as mãos dos gestos na cena de teste da bancada (Sandbox_Bench): a do limpar nasce no preparar com peças
    /// sujas e some no primeiro traço do pano; a do soldar nasce quando a solda começa e some quando o ferro desce numa
    /// junta; a do girar nasce ao pegar uma peça girada e some ao soltá-la ou ao girar. Acesas, a camada as desenha (as
    /// formas e a mão); o gesto feito não traz a mão de novo (HTML: A5, k7, n0).
    /// </summary>
    public sealed class BenchGestureHandTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Mouse _mouse;
        private TableCameraRig _rig;
        private TablePiecesPreview _preview;
        private TableGestureHandLayer _layer;

        public override void Setup()
        {
            base.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            _rig = Object.FindAnyObjectByType<TableCameraRig>();
            _preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            _layer = Object.FindAnyObjectByType<TableGestureHandLayer>();
            Assert.IsNotNull(_preview, "cena sem a prévia da mesa");
            Assert.IsNotNull(_layer, "a mesa sem a camada das mãos dos gestos");
            yield return null;
        }

        private Vector2 Pixel(double2 logical)
        {
            var v = _rig.Viewport;
            return new Vector2((float)(v.Rect.x * v.Width + logical.x * v.Scale),
                (float)(v.Rect.y * v.Height + (TableLayout.ScreenHeight - logical.y) * v.Scale));
        }

        [UnityTest]
        public IEnumerator GestureHand_CleanAppearsInThePrepareAndEndsOnTheFirstStroke()
        {
            yield return LoadScene();
            Assert.IsNull(_preview.GestureHand, "sem sujas, sem a mão do limpar");
            _preview.DirtyPieces = 3;
            yield return null;
            var hand = _preview.GestureHand;
            Assert.IsNotNull(hand, "o preparar com sujas traz a mão (HTML: k7(\"limpar\"))");
            Assert.AreEqual(GestureKind.Clean, hand.Kind);
            Assert.AreSame(hand, _layer.Hand);
            Assert.IsFalse(hand.Active);
            yield return null;
            Assert.AreEqual(0, _layer.Shapes.Count, "parada, a camada fica vazia");

            hand.Advance(TableGestureHand.DelayOf(GestureKind.Clean) + .5);
            Assert.IsTrue(hand.Active);
            yield return null;
            Assert.AreEqual(CanvasShapeKind.Arc, _layer.Shapes.Single().Kind, "o círculo do pano");
            Assert.AreEqual(6, _layer.HandIndexCount, "a mão");

            // HTML: n0("limpar") no começo do traço do pano numa suja.
            var table = _preview.Table;
            var piece = TableGestureHand.CleanPiece(table);
            var cam = _rig.Model;
            Set(_mouse.position, Pixel(cam.WorldToScreen(piece.Position)));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Assert.IsTrue(_preview.Cleaning.Stroking, "o traço começou");
            Assert.IsNull(_preview.GestureHand, "a mão some");
            CollectionAssert.Contains(_preview.GestureHandsDone, "limpar");
            Release(_mouse.leftButton);
            yield return null;
            Assert.AreEqual(0, _layer.HandIndexCount, "sem mão, a camada fica vazia");

            // O gesto feito não traz a mão de novo (HTML: flags.maoGesto).
            _preview.Show();
            yield return null;
            Assert.AreEqual(BenchStage.Prepare, _preview.Cleaning.Stage);
            Assert.IsNull(_preview.GestureHand, "limpar já feito");
        }

        [UnityTest]
        public IEnumerator GestureHand_SolderAppearsWhenSolderingStartsAndEndsWhenTheIronGoesDown()
        {
            yield return LoadScene();
            var table = _preview.Table;
            foreach (var p in table.Pieces) table.PlaceDirect(p);
            table.FinishMotion();
            var start = Time.realtimeSinceStartupAsDouble;
            while (_preview.Solder == null && Time.realtimeSinceStartupAsDouble - start < 8) yield return null;
            var solder = _preview.Solder;
            Assert.IsNotNull(solder, "passou a soldar");
            yield return null;
            var hand = _preview.GestureHand;
            Assert.IsNotNull(hand, "a solda traz a mão (HTML: k7(\"soldar\"))");
            Assert.AreEqual(GestureKind.Solder, hand.Kind);

            hand.Advance(TableGestureHand.DelayOf(GestureKind.Solder) + 1.5);
            yield return null;
            Assert.Greater(_layer.Shapes.Count, 0, "o pontilhado da base do ferro até a primeira junta");
            Assert.IsTrue(_layer.Shapes.All(s => s.Kind == CanvasShapeKind.Path && s.Stroke));
            Assert.AreEqual(6, _layer.HandIndexCount, "a mão");

            // HTML: r2.baixo numa junta → n0("soldar").
            var cam = _rig.Model;
            cam.FocusBoard(true);
            var key = solder.Plan.Keys[0];
            Set(_mouse.position, Pixel(cam.WorldToScreen(key.Position)));
            yield return null;
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Assert.AreSame(key, solder.Held, "o ferro desceu na junta");
            yield return null;
            Assert.IsNull(_preview.GestureHand, "a mão some");
            CollectionAssert.Contains(_preview.GestureHandsDone, "soldar");
            Release(_mouse.leftButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator GestureHand_RotateAppearsOnGrabbingATurnedPieceAndEndsOnDropOrTurn()
        {
            yield return LoadScene();
            var table = _preview.Table;
            Assert.IsTrue(table.Setup.Rotation, "a mesa de teste gira");
            var upright = table.Pieces.First(p => !p.Placed && p.Rotation == 0 && p.Cluster == null);
            table.Grab(upright, upright.Position);
            yield return null;
            Assert.IsNull(_preview.GestureHand, "peça em pé não traz a mão");
            table.Drop();
            yield return null;

            var turned = table.Pieces.First(p => !p.Placed && p.Rotation != 0 && p.Cluster == null);
            table.Grab(turned, turned.Position);
            yield return null;
            var hand = _preview.GestureHand;
            Assert.IsNotNull(hand, "peça girada na mão (HTML: k7(\"girar\"))");
            Assert.AreEqual(GestureKind.Rotate, hand.Kind);
            hand.Advance(TableGestureHand.DelayOf(GestureKind.Rotate) + .5);
            yield return null;
            CollectionAssert.AreEqual(new[] { CanvasShapeKind.Arc, CanvasShapeKind.Path },
                _layer.Shapes.Select(s => s.Kind), "o arco e a seta");
            Assert.AreEqual(0, _layer.HandIndexCount, "o girar não tem mão");
            Assert.IsTrue(_layer.LabelPose.Label, "o rótulo acima do arco");

            // HTML: H.tipo === "girar" && !q encerra a mão; o gesto continua por fazer.
            table.Drop();
            yield return null;
            Assert.IsNull(_preview.GestureHand, "solta, a mão some");
            CollectionAssert.DoesNotContain(_preview.GestureHandsDone, "girar");

            table.Grab(turned, turned.Position);
            yield return null;
            Assert.IsNotNull(_preview.GestureHand, "pegar de novo traz a mão");
            table.Rotate(turned);
            yield return null;
            Assert.IsNull(_preview.GestureHand, "girou (HTML: n0(\"girar\"))");
            CollectionAssert.Contains(_preview.GestureHandsDone, "girar");
            table.Drop();
        }
    }
}
