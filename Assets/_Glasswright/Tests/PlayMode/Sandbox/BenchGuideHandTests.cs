using System.Collections;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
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
    /// D10 · a mão-guia do montar na cena de teste da bancada (Sandbox_Bench): nasce ao entrar no montar, aparece depois
    /// de 5 s parado e é desenhada na camada da mão-guia (o fantasma da peça e a mão), zera o tempo com o ponteiro, some
    /// ao pegar uma peça (e não volta no mesmo corte) e segue a opção mesa.mao_guia.
    /// </summary>
    public sealed class BenchGuideHandTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Mouse _mouse;
        private TableCameraRig _rig;
        private TablePiecesPreview _preview;
        private TableGuideHandLayer _layer;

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
            _layer = Object.FindAnyObjectByType<TableGuideHandLayer>();
            Assert.IsNotNull(_preview, "cena sem a prévia da mesa");
            Assert.IsNotNull(_layer, "a mesa sem a camada da mão-guia");
            yield return null;
        }

        private Vector2 Pixel(double2 logical)
        {
            var v = _rig.Viewport;
            return new Vector2((float)(v.Rect.x * v.Width + logical.x * v.Scale),
                (float)(v.Rect.y * v.Height + (TableLayout.ScreenHeight - logical.y) * v.Scale));
        }

        [UnityTest]
        public IEnumerator GuideHand_AppearsAfterIdleAndEndsOnGrab()
        {
            yield return LoadScene();
            var table = _preview.Table;
            var hand = _preview.GuideHand;
            Assert.IsNotNull(hand, "a mão-guia nasce ao entrar no montar");
            Assert.AreEqual(TableGuideHand.Choose(table), hand.Piece, "a peça da mão-guia");
            Assert.IsFalse(hand.Active);
            Assert.AreSame(hand, _layer.Hand, "a camada desenha a mão do montar");
            Assert.AreEqual(0, _layer.IndexCount, "parada, a camada fica vazia");

            // HTML: atualizar, ativa depois de 5 s parado; no meio do laço o fantasma e a mão aparecem.
            hand.Advance(TableGuideHand.Delay + 1);
            Assert.IsTrue(hand.Active);
            yield return null;
            Assert.Greater(_layer.IndexCount, 6, "o fantasma da peça e a mão");

            // HTML: pointermove zera o parado; a mão continua ativa.
            Set(_mouse.position, Pixel(new double2(300, 900)));
            yield return null;
            Set(_mouse.position, Pixel(new double2(320, 910)));
            yield return null;
            Assert.Less(hand.Idle, .5, "o ponteiro zera o parado");
            Assert.IsTrue(hand.Active);

            // HTML: pegar uma peça encerra a mão e marca o corte.
            var piece = hand.Piece;
            table.Grab(piece, piece.Position);
            yield return null;
            Assert.IsTrue(hand.Ended, "pegou");
            Assert.IsNull(_preview.GuideHand, "a mão some");
            Assert.IsNull(_layer.Hand);
            CollectionAssert.Contains(_preview.GuideHandSeen, table.Kind.HtmlId(), "o corte fica visto");
            yield return null;
            Assert.AreEqual(0, _layer.IndexCount, "sem mão, a camada fica vazia");

            // O mesmo corte não traz a mão de novo (HTML: flags.maoGuia[corte]).
            table.Drop();
            _preview.Show();
            yield return null;
            yield return null;
            Assert.IsNull(_preview.GuideHand, "corte já visto");
        }

        [UnityTest]
        public IEnumerator GuideHand_FollowsTheOption()
        {
            yield return LoadScene();
            Assert.IsNotNull(_preview.GuideHand);
            _preview.GuideHandOption = false;
            Assert.IsNull(_preview.GuideHand, "desligada, a mão some (HTML: s2 = null)");
            _preview.GuideHandOption = true;
            Assert.IsNotNull(_preview.GuideHand, "ligada de novo, nasce (HTML: j7)");
            yield return null;
        }

        [UnityTest]
        public IEnumerator GuideHand_EndsWhenTheTableIsComplete()
        {
            yield return LoadScene();
            var table = _preview.Table;
            Assert.IsNotNull(_preview.GuideHand);
            foreach (var p in table.Pieces) table.PlaceDirect(p);
            table.FinishMotion();
            yield return null;
            Assert.IsTrue(table.Complete);
            Assert.IsNull(_preview.GuideHand, "a mesa completa apaga a mão (HTML: ns)");
            Assert.AreEqual(CutKind.Classic, table.Kind);
            CollectionAssert.DoesNotContain(_preview.GuideHandSeen, table.Kind.HtmlId(), "sem pegar, o corte não fica visto");
        }
    }
}
