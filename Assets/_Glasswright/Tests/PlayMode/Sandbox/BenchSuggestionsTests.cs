using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D08 · as sugestões de montes na cena da mesa (HTML: a1, U2 e T2): "Sugerir montes…" só com Montes pela cor ou
    /// pela forma; o diálogo abre com o foco na primeira linha (a prévia), o clique troca a marca e o botão Criar
    /// acompanha; o Esc fecha sem guardar; Criar guarda e mostra o trilho; "Arrumar a mesa" só com a cor no Aconchego.
    /// </summary>
    public sealed class BenchSuggestionsTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private Mouse _mouse;
        private TablePiecesPreview _preview;
        private TablePieceInput _input;
        private BenchPilesView _view;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Load(string[] owned, bool cozy)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            yield return LocalizationSettings.InitializationOperation;
            _preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            _preview.DirtyPieces = 0;
            _preview.ToolLevel = 2;
            _preview.Cut = CutKind.Classic;
            _preview.OwnedTools = owned;
            _preview.CozyPreset = cozy;
            yield return null;
            yield return null;
            _input = Object.FindAnyObjectByType<TablePieceInput>();
            _view = Object.FindAnyObjectByType<BenchPilesView>();
            _input.PilesShown = true;
            yield return null;
            yield return null;
            Assert.IsTrue(_view.Visible, "o trilho não apareceu");
        }

        private static Vector2 Center(VisualElement e)
        {
            var c = e.worldBound.center;
            var p0 = RuntimePanelUtils.ScreenToPanel(e.panel, Vector2.zero);
            var p1 = RuntimePanelUtils.ScreenToPanel(e.panel, new Vector2(100, 100));
            var scale = (p1 - p0) / 100;
            var screen = new Vector2((c.x - p0.x) / scale.x, (c.y - p0.y) / scale.y);
            return new Vector2(screen.x, Screen.height - screen.y);
        }

        private IEnumerator ClickAt(Vector2 pixel)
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

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
            yield return null;
        }

        private static bool Shown(VisualElement e) => e != null && !e.ClassListContains("gw-escondido");

        [UnityTest]
        public IEnumerator Suggest_MarkPreviewCancelAndCreate()
        {
            yield return Load(new[] { "L01", "L02" }, false);
            var table = _preview.Table;
            Assert.IsFalse(Shown(_view.Element("piles-tidy")), "sem o Aconchego não há Arrumar a mesa");
            var suggest = (Button)_view.Element("piles-suggest");
            Assert.IsTrue(Shown(suggest));
            Assert.AreEqual("Sugerir montes…", suggest.text);

            yield return ClickAt(Center(suggest));
            var panel = _view.Element("piles-suggest-panel");
            Assert.IsTrue(Shown(panel), "o diálogo não abriu");
            Assert.IsTrue(_view.Busy && _view.SuggestionsOpen);
            Assert.AreEqual("Sugerir montes", ((Label)_view.Element("piles-suggest-title")).text);
            var rows = panel.Query(className: "t06-sugestoes__linha").ToList();
            Assert.Greater(rows.Count, 1);
            yield return null;
            Assert.IsNotNull(_view.SuggestionPreview, "a primeira linha com o foco é a prévia");

            // O clique na linha troca a marca e o botão Criar acompanha (HTML: W9 e criar).
            var suggestions = _input.Suggestions;
            var group = _view.SuggestionPreview;
            var before = group.Marked;
            var create = (Button)_view.Element("piles-suggest-create");
            yield return ClickAt(Center(rows[0]));
            Assert.AreNotEqual(before, group.Marked);
            var (piles, pieces) = suggestions.Totals();
            Assert.AreEqual(piles == 0 ? "Marque um grupo" : $"Criar {(piles == 1 ? "1 monte" : $"{piles} montes")} · {pieces} peças",
                create.text);

            // Esc fecha sem guardar.
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(Shown(panel));
            Assert.IsFalse(_view.Busy);
            Assert.AreEqual(0, table.Piles.All.Count);

            // De novo, com as marcas de sempre: Criar guarda as peças e o trilho mostra os montes.
            yield return ClickAt(Center(suggest));
            suggestions = _input.Suggestions;
            var expected = suggestions.Totals();
            Assert.Greater(expected.pieces, 0);
            yield return ClickAt(Center(create));
            Assert.IsFalse(Shown(panel));
            Assert.AreEqual(expected.piles, table.Piles.All.Count);
            Assert.AreEqual(expected.pieces, table.Piles.Stored);
            Assert.IsTrue(table.Piles.All.All(p => p.Auto));
            Assert.IsTrue(_view.Visible);
            Assert.AreEqual(expected.piles, _view.Element("piles-rows").Query(className: "t06-trilho__linha").ToList().Count);
        }

        [UnityTest]
        public IEnumerator Tidy_OnlyWithColorInCozyPreset()
        {
            yield return Load(new string[0], true);
            Assert.IsFalse(Shown(_view.Element("piles-suggest")), "sem Montes pela cor ou pela forma, nada a sugerir");
            Assert.IsFalse(Shown(_view.Element("piles-tidy")));

            _preview.OwnedTools = new[] { "L01" };
            yield return null;
            yield return null;
            var tidy = (Button)_view.Element("piles-tidy");
            Assert.IsTrue(Shown(tidy));
            Assert.AreEqual("Arrumar a mesa", tidy.text);
            var expected = PileSuggestions.For(_preview.Table, true, false);
            var piles = expected.Groups.Count(g => g.Marked && expected.Assigned(g).Count > 0);
            yield return ClickAt(Center(tidy));
            var table = _preview.Table;
            Assert.AreEqual(piles, table.Piles.All.Count);
            Assert.Greater(table.Piles.Stored, 0);
            Assert.IsFalse(_view.SuggestionsOpen, "Arrumar não abre o diálogo");

        }
    }
}
