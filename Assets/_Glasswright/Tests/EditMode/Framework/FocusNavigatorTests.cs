using Glasswright.Framework.Picking;
using NUnit.Framework;
using UnityEngine;

namespace Glasswright.Framework.Tests
{
    /// <summary>A06 · foco pelas setas: cone, peso lateral e volta pela lista. HTML: Z2 (app.js L2617).</summary>
    public sealed class FocusNavigatorTests
    {
        private static readonly Vector2[] Row = { new Vector2(-0.5f, 0), new Vector2(0, 0), new Vector2(0.5f, 0) };

        [Test]
        public void Next_NoFocus_PicksTheFirst()
        {
            Assert.AreEqual(0, FocusNavigator.Next(Row, -1, Vector2.right));
        }

        [Test]
        public void Next_EmptyList_IsMinusOne()
        {
            Assert.AreEqual(-1, FocusNavigator.Next(new Vector2[0], -1, Vector2.right));
        }

        [Test]
        public void Next_Right_PicksTheNearestToTheRight()
        {
            Assert.AreEqual(2, FocusNavigator.Next(Row, 1, Vector2.right));
            Assert.AreEqual(0, FocusNavigator.Next(Row, 1, Vector2.left));
        }

        [Test]
        public void Next_LateralOffsetWeighsDouble()
        {
            // B está mais perto em avanço, mas desviado: 0,3 + 2·0,4 = 1,1 contra 0,6 + 2·0 = 0,6.
            var p = new[] { Vector2.zero, new Vector2(0.3f, 0.4f), new Vector2(0.6f, 0) };
            Assert.AreEqual(2, FocusNavigator.Next(p, 0, Vector2.right));
        }

        [Test]
        public void Next_OutsideTheCone_IsSkipped()
        {
            // Desvio 0,3 > 2,5 · avanço 0,1: fora do cone; sem outro alvo, anda na lista.
            var p = new[] { Vector2.zero, new Vector2(0.1f, 0.3f), new Vector2(-0.4f, 0) };
            Assert.AreEqual(1, FocusNavigator.Next(p, 0, Vector2.right), "volta da lista: direita avança 1");
            Assert.AreEqual(1, FocusNavigator.Next(p, 0, Vector2.up), "acima, dentro do cone");
        }

        [Test]
        public void Next_NobodyThatWay_WrapsThroughTheList()
        {
            Assert.AreEqual(0, FocusNavigator.Next(Row, 2, Vector2.right), "direita na ponta volta ao início");
            Assert.AreEqual(2, FocusNavigator.Next(Row, 0, Vector2.left), "esquerda no início vai ao fim");
            Assert.AreEqual(0, FocusNavigator.Next(Row, 2, Vector2.down), "baixo avança");
            Assert.AreEqual(1, FocusNavigator.Next(Row, 2, Vector2.up), "cima volta");
        }
    }
}
