using System.Collections;
using Glasswright.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D05 · a interface da mesa no momento de janela (HTML: #palco.gw103-jan): com a última peça posta, as barras, os
    /// montes, o mapa, os avisos e os papeizinhos somem e não pegam o ponteiro; no fim do momento voltam.
    /// </summary>
    public sealed class BenchWindowMomentTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private static bool Hidden<T>() where T : MonoBehaviour
        {
            var view = Object.FindAnyObjectByType<T>();
            Assert.IsNotNull(view, typeof(T).Name);
            return view.GetComponent<UIDocument>().rootVisualElement.resolvedStyle.display == DisplayStyle.None;
        }

        [UnityTest]
        public IEnumerator WindowMoment_HidesTheTableInterface_AndBringsItBack()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            preview.ToolIntroOn = false;
            yield return null;
            yield return null;
            Assert.IsFalse(Hidden<BenchToolbarView>());
            Assert.IsFalse(Hidden<BenchTopBarView>());

            var table = preview.Table;
            foreach (var p in table.Pieces) table.PlaceDirect(p);
            table.FinishMotion();
            yield return null;
            yield return null;
            Assert.IsTrue(preview.WindowMoment);
            Assert.IsTrue(Hidden<BenchToolbarView>(), "a barra de ferramentas some");
            Assert.IsTrue(Hidden<BenchTopBarView>(), "a barra do topo some");
            Assert.IsTrue(Hidden<BenchPhasesView>(), "as fases somem");
            Assert.IsTrue(Hidden<BenchPilesView>(), "os montes somem");
            Assert.IsTrue(Hidden<BenchMapView>(), "o mapa some");
            Assert.IsTrue(Hidden<BenchNoticesView>(), "os avisos somem (#camada-avisos)");
            Assert.IsTrue(Hidden<BenchSecretView>(), "os papeizinhos somem (#ftx-fx)");

            var start = Time.realtimeSinceStartupAsDouble;
            while (preview.WindowMoment && Time.realtimeSinceStartupAsDouble - start < 6) yield return null;
            yield return null;
            yield return null;
            Assert.IsFalse(Hidden<BenchToolbarView>(), "no fim do momento, a interface volta");
            Assert.IsFalse(Hidden<BenchTopBarView>());
            Assert.IsFalse(Hidden<BenchNoticesView>());
        }
    }
}
