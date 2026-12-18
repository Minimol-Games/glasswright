using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D13 · o rótulo "VIDROS" da tampa da caixa (HTML: _desenharCaixaVidros): no corte de estrutura com a caixa fechada
    /// ele aparece com a tinta de ,75; quando a rede fecha e a caixa abre, some com a tampa. Fora do corte de estrutura
    /// não aparece.
    /// </summary>
    public sealed class BenchBoxLabelTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        [UnityTest]
        public IEnumerator BoxLabel_OnTheClosedLid_FadesWhenTheBoxOpens()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            preview.ToolIntroOn = false;
            var view = Object.FindAnyObjectByType<BenchBoxLabelView>();
            Assert.IsNotNull(view, "a cena sem o rótulo da caixa");
            for (var k = 0; k < 120 && string.IsNullOrEmpty(view.LabelText); k++) yield return null;
            yield return null;
            Assert.IsFalse(view.Shown, "o corte clássico não tem caixa");

            preview.Cut = CutKind.Structure;
            yield return null;
            yield return null;
            Assert.IsTrue(view.Shown, "a tampa fechada com o rótulo");
            Assert.AreEqual("VIDROS", view.LabelText);
            Assert.AreEqual(.75f, view.LabelAlpha, 1e-3f);

            var table = preview.Table;
            foreach (var p in table.Pieces.Where(p => p.IsLead))
            {
                while (p.Rotation != 0) table.Rotate(p);
                table.MoveTo(p, p.Target);
                Assert.IsTrue(table.TrySnap(p), "a tira encaixa");
            }
            table.FinishMotion();
            var start = Time.realtimeSinceStartupAsDouble;
            while (table.GlassBoxOpen < 1 && Time.realtimeSinceStartupAsDouble - start < 5) yield return null;
            yield return null;
            Assert.AreEqual(1, table.GlassBoxOpen, 1e-9, "a caixa abriu");
            Assert.IsFalse(view.Shown, "a tampa e o rótulo sumiram");
        }
    }
}
