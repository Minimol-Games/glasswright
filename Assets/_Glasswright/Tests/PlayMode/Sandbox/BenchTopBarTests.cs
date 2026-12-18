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
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D11 · a barra do topo na cena da mesa (HTML: .t06-topo, T2, Y2; prefab Hud_BenchTopBar): o vitral, "Modo livre ·
    /// corte · peças", o contador que sobe com a peça no lugar e segue a opção, e o relógio que o clique esconde ("Tempo")
    /// e mostra de novo, sem pegar peça.
    /// </summary>
    public sealed class BenchTopBarTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        [UnityTest]
        public IEnumerator TopBar_ShowsTitleCounterAndClock_AndAClickHidesTheClock()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            preview.DirtyPieces = 0;
            preview.ToolIntroOn = false;
            preview.WindowId = "V04";
            preview.Cut = CutKind.Classic;
            preview.Size = 48;
            preview.IntroState.ClockHidden = false;
            var view = Object.FindAnyObjectByType<BenchTopBarView>();
            Assert.IsNotNull(view, "cena sem a barra do topo");
            for (var k = 0; k < 120 && view.Text("glass.name.V04") == null; k++) yield return null;
            yield return null;
            yield return null;

            var table = preview.Table;
            var n = table.Pieces.Count;
            Assert.IsTrue(view.Shown);
            Assert.AreEqual(view.Text("glass.name.V04"), view.TextOf("topo-title"));
            Assert.AreEqual(view.Text("bench.top.freeMode") + " · " + view.Text("bench.cut.name.classico") + " · " +
                            view.Text("bench.end.pieces", n), view.TextOf("topo-line"));
            Assert.AreEqual(view.Text("bench.top.counter", 0, n), view.TextOf("topo-count"));
            Assert.IsNull(view.TextOf("topo-in-place"), "sem peças fixas");
            StringAssert.EndsWith(" s", view.TextOf("topo-clock"), "HTML: t3, \"42 s\"");

            table.PlaceDirect(table.Pieces.First(p => !p.Placed));
            yield return null;
            yield return null;
            Assert.AreEqual(view.Text("bench.top.counter", 1, n), view.TextOf("topo-count"));

            preview.CounterOption = false;
            yield return null;
            yield return null;
            Assert.IsNull(view.TextOf("topo-count"), "HTML: mesa.contador desligado");
            preview.CounterOption = true;

            // O clique no relógio o esconde, e não chega à mesa.
            var bound = Rect.zero;
            for (var k = 0; k < 60; k++)
            {
                yield return null;
                var b = view.ClockButton.worldBound;
                if (b.width > 0 && b == bound) break;
                bound = b;
            }
            yield return Click(PanelToPixel(view.ClockButton, bound.center));
            Assert.IsTrue(preview.IntroState.ClockHidden);
            Assert.AreEqual(view.Text("bench.top.clockHidden"), view.TextOf("topo-clock"));
            Assert.IsFalse(table.Pieces.Any(p => p.Held), "o clique não pegou peça");

            yield return Click(PanelToPixel(view.ClockButton, view.ClockButton.worldBound.center));
            Assert.IsFalse(preview.IntroState.ClockHidden);
            StringAssert.EndsWith(" s", view.TextOf("topo-clock"));
        }

        private IEnumerator Click(Vector2 pixel)
        {
            Set(_mouse.position, pixel);
            yield return null;
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
        }

        // Do ponto do painel do elemento ao pixel da janela (y para cima), pela escala do painel.
        private static Vector2 PanelToPixel(VisualElement e, Vector2 panelPoint)
        {
            var p0 = RuntimePanelUtils.ScreenToPanel(e.panel, Vector2.zero);
            var p1 = RuntimePanelUtils.ScreenToPanel(e.panel, new Vector2(100, 100));
            var scale = (p1 - p0) / 100;
            var screen = new Vector2((panelPoint.x - p0.x) / scale.x, (panelPoint.y - p0.y) / scale.y);
            return new Vector2(screen.x, Screen.height - screen.y);
        }
    }
}
