using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// H · os símbolos de cor na cena da mesa (HTML: simbolos = Alt segurado com acesso.simbolos ligados): segurar Alt
    /// mostra um símbolo por vidro solto, com o da família; soltar some; com a opção desligada, Alt não mostra nada.
    /// </summary>
    public sealed class BenchSymbolsTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private TablePiecesPreview _preview;
        private BenchSymbolsView _view;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Load(bool on)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            _preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            _preview.DirtyPieces = 0;
            _preview.Cut = CutKind.Classic;
            _preview.ColorSymbolsOn = on;
            yield return null;
            yield return null;
            _view = Object.FindAnyObjectByType<BenchSymbolsView>();
        }

        [UnityTest]
        public IEnumerator HoldingAlt_ShowsOneSymbolPerLooseGlass_AndReleasingHides()
        {
            yield return Load(true);
            Assert.IsNotNull(_view, "a cena tem a view dos símbolos");
            Assert.AreEqual(0, _view.Count);
            Press(_keyboard.leftAltKey);
            yield return null;
            yield return null;
            var loose = _preview.Table.Pieces.Where(ColorSymbols.Shows).ToList();
            Assert.Greater(loose.Count, 0);
            Assert.AreEqual(loose.Count, _view.Count);
            CollectionAssert.AreEquivalent(loose.Select(p => ColorSymbols.For(p.Shape.Family.Value)),
                _view.Shown.Select(s => s.Symbol));
            Release(_keyboard.leftAltKey);
            yield return null;
            yield return null;
            Assert.AreEqual(0, _view.Count);
        }

        [UnityTest]
        public IEnumerator OptionOff_AltShowsNothing()
        {
            yield return Load(false);
            Press(_keyboard.leftAltKey);
            yield return null;
            yield return null;
            Assert.AreEqual(0, _view.Count);
            Release(_keyboard.leftAltKey);
        }
    }
}
