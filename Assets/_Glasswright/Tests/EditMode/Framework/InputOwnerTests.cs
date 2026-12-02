using Glasswright.Framework.Input;
using NUnit.Framework;
using UnityEngine;

namespace Glasswright.Framework.Tests
{
    /// <summary>
    /// A04 · dono do clique: camada de UI aberta é dona do clique; o gesto que fecha uma camada não vaza; a cena só
    /// aceita clique com a câmera parada; arrasto de mais de 14 px não é clique. HTML: GWINPUT (app.js L1018).
    /// </summary>
    public sealed class InputOwnerTests
    {
        [Test]
        public void Top_NoLayer_IsNull()
        {
            Assert.IsNull(new InputOwner().Top);
        }

        [Test]
        public void Top_SeveralLayers_FollowsTheHtmlPriority()
        {
            // HTML: topo() testa bancada, pausa, dia, conf, avulso, papel, próximo, banner e fala, nessa ordem.
            var input = new InputOwner();
            input.Open(InputLayer.Dialogue);
            input.Open(InputLayer.Paper);
            Assert.AreEqual(InputLayer.Paper, input.Top);

            using (input.Open(InputLayer.Pause))
                Assert.AreEqual(InputLayer.Pause, input.Top);

            Assert.AreEqual(InputLayer.Paper, input.Top);
        }

        [Test]
        public void Open_SameLayerTwice_NeedsTwoCloses()
        {
            var input = new InputOwner();
            var a = input.Open(InputLayer.Confirm);
            var b = input.Open(InputLayer.Confirm);

            a.Dispose();
            Assert.AreEqual(InputLayer.Confirm, input.Top);
            b.Dispose();
            a.Dispose(); // fechar duas vezes o mesmo não fecha a camada de outro dono
            Assert.IsNull(input.Top);
        }

        [Test]
        public void SceneAccepts_OnlyOnTheSceneWithNoLayerAndStillCamera()
        {
            var input = new InputOwner();
            Assert.IsTrue(input.SceneAccepts(onScene: true));
            Assert.IsFalse(input.SceneAccepts(onScene: false), "fora do canvas da cena");

            input.CameraStill = false;
            Assert.IsFalse(input.SceneAccepts(true), "câmera andando");

            input.CameraStill = true;
            using (input.Open(InputLayer.NextStep))
                Assert.IsFalse(input.SceneAccepts(true), "camada aberta");
        }

        [Test]
        public void SceneClick_GestureStartedCleanOnTheScene_Counts()
        {
            var input = new InputOwner();
            input.PointerDown(true, new Vector2(100, 100));

            Assert.IsTrue(input.SceneClick(onScene: true, isClick: true));
        }

        [Test]
        public void SceneClick_GestureThatClosedALayer_DoesNotLeakToTheScene()
        {
            var input = new InputOwner();
            var card = input.Open(InputLayer.Day);
            input.PointerDown(true, new Vector2(100, 100));
            card.Dispose(); // o clique fecha o cartão do dia

            Assert.IsFalse(input.SceneClick(true, true));
            Assert.AreEqual(InputLayer.Day, input.Gesture.Layer);
        }

        [Test]
        public void SceneClick_GestureStartedWhileCameraMoved_DoesNotCount()
        {
            var input = new InputOwner { CameraStill = false };
            input.PointerDown(true, Vector2.zero);
            input.CameraStill = true;

            Assert.IsFalse(input.SceneClick(true, true));
        }

        [Test]
        public void SceneClick_ReleasedOffTheScene_DoesNotCount()
        {
            var input = new InputOwner();
            input.PointerDown(true, Vector2.zero);

            Assert.IsFalse(input.SceneClick(onScene: false, isClick: true));
        }

        [Test]
        public void SceneClick_DragOverFourteenPixels_IsNotAClick_ButPointerUpStillCounts()
        {
            var input = new InputOwner();
            input.PointerDown(true, new Vector2(100, 100));
            input.PointerMove(new Vector2(110, 110), pressed: true); // 14,1 px

            Assert.IsTrue(input.Gesture.Drag);
            Assert.IsFalse(input.SceneClick(true, isClick: true));
            Assert.IsTrue(input.SceneClick(true, isClick: false), "o soltar do arrasto continua da cena");
        }

        [Test]
        public void PointerMove_WithinFourteenPixelsOrNotPressed_IsNotADrag()
        {
            var input = new InputOwner();
            input.PointerDown(true, new Vector2(100, 100));
            input.PointerMove(new Vector2(110, 109), pressed: true); // 13,5 px
            input.PointerMove(new Vector2(300, 300), pressed: false);

            Assert.IsFalse(input.Gesture.Drag);
        }

        [Test]
        public void SceneClick_PauseOpenedDuringTheGesture_ClickDoesNotCount()
        {
            var input = new InputOwner();
            input.PointerDown(true, Vector2.zero);
            input.Open(InputLayer.Pause);

            Assert.IsFalse(input.SceneClick(true, isClick: true));
            Assert.IsTrue(input.SceneClick(true, isClick: false));
        }

        [Test]
        public void SceneClick_WithoutAGesture_DoesNotCount()
        {
            Assert.IsFalse(new InputOwner().SceneClick(true, true));
        }
    }
}
