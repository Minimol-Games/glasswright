using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D08 · a barra de ferramentas da mesa na cena da mesa (prefab Hud_BenchToolbar): os botões pelo nível, a borda
    /// que passa aos cantos e desliga, a faixa "Ver todas", a dica da loja nos trancados e o Estojo.
    /// </summary>
    public sealed class BenchToolbarViewTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        private static Vector2 PanelToPixel(VisualElement e, Vector2 panelPoint)
        {
            var p0 = RuntimePanelUtils.ScreenToPanel(e.panel, Vector2.zero);
            var p1 = RuntimePanelUtils.ScreenToPanel(e.panel, new Vector2(100, 100));
            var scale = (p1 - p0) / 100;
            var screen = new Vector2((panelPoint.x - p0.x) / scale.x, (panelPoint.y - p0.y) / scale.y);
            return new Vector2(screen.x, Screen.height - screen.y);
        }

        private IEnumerator Click(VisualElement e)
        {
            Assert.IsNotNull(e);
            var picked = e.panel.Pick(e.worldBound.center);
            Assert.IsTrue(picked == e || e.Contains(picked), $"o painel pega {picked?.name} em {e.worldBound}");
            Set(_mouse.position, PanelToPixel(e, e.worldBound.center));
            yield return null;
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Toolbar_BorderCyclesShowAllTipsAndKit()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            yield return LocalizationSettings.InitializationOperation;
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            preview.DirtyPieces = 0;
            preview.ToolLevel = 2;
            preview.OwnedTools = new string[0];
            preview.Cut = CutKind.Classic;
            yield return null;
            yield return null;
            var view = Object.FindAnyObjectByType<BenchToolbarView>();
            Assert.IsNotNull(view, "cena sem a barra de ferramentas");
            Assert.IsTrue(view.Shown);
            var table = preview.Table;

            // HTML: R1 com nível 2 e sem a loja: borda, referência, espalhar, juntar, chumbo, montes, os trancados e o
            // estojo.
            var bar = view.Element("tools-bar");
            CollectionAssert.AreEqual(
                new[]
                {
                    "tools-border", "tools-reference", "tools-spread", "tools-gather", "tools-lead", "tools-piles",
                    "tools-locator",
                    "tools-magnifier",
                    "tools-kit-button",
                },
                bar.Children().Select(c => c.name).ToArray());

            // A borda: borda → cantos → nada (gw103_cicloBorda), com a faixa do filtro.
            yield return Click(view.Element("tools-border"));
            Assert.AreEqual(TableFilter.Border, table.Filter);
            Assert.AreEqual("Vendo só as bordas · as outras peças ficam travadas", view.FilterText);
            Assert.IsTrue(view.Element("tools-border").ClassListContains("t06-ferr__botao--apertado"));
            yield return Click(view.Element("tools-border"));
            Assert.AreEqual(TableFilter.Corners, table.Filter);
            Assert.AreEqual("Só os quatro cantos. Mais um clique desliga.", view.FilterText);
            yield return Click(view.Element("tools-filter-all"));
            Assert.AreEqual(TableFilter.None, table.Filter, "Ver todas desliga");
            Assert.IsNull(view.FilterText);
            Assert.IsFalse(view.Element("tools-border").ClassListContains("t06-ferr__botao--apertado"));

            // Juntar pela barra mexe as soltas; o clique na barra não pega peça.
            var before = table.Pieces.Where(p => !p.Placed).ToDictionary(p => p, p => p.Position);
            yield return Click(view.Element("tools-gather"));
            table.FinishMotion();
            Assert.IsNull(table.Held);
            Assert.IsTrue(before.Any(kv => !kv.Key.Position.Equals(kv.Value)), "o juntar mexeu as soltas");

            // A dica: a ferramenta com a tecla; a trancada com a loja.
            Set(_mouse.position, PanelToPixel(bar, view.Element("tools-lead").worldBound.center));
            yield return null;
            yield return null;
            Assert.AreEqual("Ver só: chumbo", view.TipText);
            yield return Click(view.Element("tools-locator"));
            Assert.AreEqual("Localizador · Merrowby Glass Co. · 150 xelins", view.TipText);
            Assert.AreEqual(TableFilter.None, table.Filter);

            // O estojo: as 12 fichas, a da lupa na cor da loja; Esc fecha.
            yield return Click(view.Element("tools-kit-button"));
            Assert.IsTrue(view.KitOpen);
            var rows = view.Element("tools-kit-rows").Query(className: "gw103-estojo__linha").ToList();
            Assert.AreEqual(12, rows.Count);
            Assert.IsTrue(rows[10].ClassListContains("gw103-estojo__linha--loja"), "a lupa falta comprar");
            Assert.IsFalse(rows[0].ClassListContains("gw103-estojo__linha--loja"));
            Assert.AreEqual("Glass Co. · 80 xelins", rows[10].Q(className: "gw103-estojo__de").Q<Label>().text);
            Press(_keyboard.escapeKey);
            yield return null;
            Release(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(view.KitOpen);

            // Com a lupa comprada, ela sai da tranca e o estojo diz que já é sua.
            preview.OwnedTools = new[] { "L04" };
            yield return null;
            yield return null;
            var magnifier = view.Element("tools-magnifier");
            Assert.IsNotNull(magnifier, "a lupa comprada tem o seu botão (fatia 6b)");
            Assert.IsFalse(magnifier.ClassListContains("gw103-tranc"), "e sai da tranca");
            Assert.IsNotNull(view.Element("tools-locator"));
        }
    }
}
