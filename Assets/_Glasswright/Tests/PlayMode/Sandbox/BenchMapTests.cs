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
    /// D11 · a mesa grande na cena da mesa (prefab Hud_BenchMap; HTML: ftq_mapa, ftq_rolarBorda): o mapa aparece no
    /// canto com o tabuleiro e as peças soltas, clicar nele leva a câmera; a peça arrastada até a borda leva a mesa e a
    /// seta aparece.
    /// </summary>
    public sealed class BenchMapTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Mouse _mouse;
        private TablePiecesPreview _preview;
        private TableCameraRig _rig;
        private BenchMapView _map;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Load(int size)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            _preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            _preview.DirtyPieces = 0;
            _preview.ToolIntroOn = false;
            _preview.Cut = CutKind.Classic;
            _preview.Size = size;
            yield return null;
            yield return null;
            _rig = Object.FindAnyObjectByType<TableCameraRig>();
            _map = Object.FindAnyObjectByType<BenchMapView>();
            Assert.IsNotNull(_map, "cena sem o mapa da mesa");
            yield return new WaitForSeconds(.4f);
        }

        private Vector2 Pixel(double2 logical)
        {
            var p = _rig.Viewport.ToPixel(logical);
            return new Vector2((float)p.x, (float)p.y);
        }

        [UnityTest]
        public IEnumerator Map_BigTable_DrawsAndClickMovesTheCamera()
        {
            yield return Load(432);
            var table = _preview.Table;
            Assert.IsNotNull(table.BigTableZoom, "432 peças é mesa grande");
            Assert.IsTrue(_map.MapShown, "o mapa no canto");
            var loose = table.Pieces.Count(p => !p.Placed && !p.OffTable);
            Assert.AreEqual(loose, _map.Picture.Pieces.Count, "um ponto por peça solta");
            var t = TableMinimap.Fit(table.BigTableZoom.Value);
            var board = t.MapRect(TableLayout.Board);
            Assert.AreEqual((float)board.x, _map.Picture.Board.x, 1e-3f);

            // Clica no canto de cima à esquerda do mapa: a câmera vai para lá (dentro dos limites).
            var cam = _rig.Model;
            var x0 = cam.TargetX;
            var r = _map.MapRect;
            Set(_mouse.position, Pixel(new double2(r.x + 10, r.y + 10)));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            Assert.Greater(cam.TargetX, x0, "a câmera foi para a esquerda da mesa");
            Assert.IsNull(table.Held, "o clique no mapa não pega peça");
        }

        [UnityTest]
        public IEnumerator Map_SmallTable_StaysHidden()
        {
            yield return Load(48);
            Assert.IsNull(_preview.Table.BigTableZoom);
            Assert.IsFalse(_map.MapShown);
        }

        [UnityTest]
        public IEnumerator EdgeScroll_DraggingAPieceToTheLeftEdge_MovesTheTableAndShowsTheArrow()
        {
            yield return Load(432);
            var table = _preview.Table;
            var cam = _rig.Model;
            var piece = table.Pieces.First(p => !p.Placed && !p.OffTable &&
                                                math.all(cam.WorldToScreen(p.Position) > new double2(400, 300)) &&
                                                math.all(cam.WorldToScreen(p.Position) < new double2(1400, 900)));
            var at = cam.WorldToScreen(piece.Position);
            Set(_mouse.position, Pixel(at));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Assert.IsNotNull(table.Held, "pegou a peça");
            // Arrasta pelo meio até a borda da esquerda (dentro da faixa de 56 px da área útil).
            Set(_mouse.position, Pixel(new double2(800, at.y)));
            yield return null;
            yield return null;
            var grab = cam.WorldToScreen(table.Held.Position).x - 800;
            var x0 = cam.X;
            Set(_mouse.position, Pixel(new double2(160, at.y)));
            yield return new WaitForSeconds(.4f);
            Assert.Greater(cam.X, x0 + 20, "a mesa andou para a direita");
            Assert.IsTrue(_map.ArrowShown, "a seta na borda");
            var under = cam.WorldToScreen(table.Held.Position);
            Release(_mouse.leftButton);
            yield return null;
            Assert.AreEqual(160 + grab, under.x, 20, $"a peça seguiu o ponteiro (pega a {grab:0.#} px)");
            yield return new WaitForSeconds(.5f);
            Assert.IsFalse(_map.ArrowShown, "parou depois de soltar");
        }
    }
}
