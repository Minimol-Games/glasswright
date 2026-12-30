using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cutting;
using Glasswright.Core.Bench.Cuts;
using Glasswright.UI.Bench;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D02 · a tela da mesa de corte na cena da mesa (prefab Screen_CuttingTable): abre por cima de tudo com os textos
    /// da Localization, escolhe a folha pelo teclado, risca, e "A casa corta" pelo mouse leva as peças e fecha.
    /// </summary>
    public sealed class CuttingTableViewTests : InputTestFixture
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

        private static double2[] Square(double x, double y, double s) =>
            new[] { new double2(x, y), new double2(x + s, y), new double2(x + s, y + s), new double2(x, y + s) };

        // Um desenho de duas cores (azul e vermelho) com 5 peças quadradas.
        private static (CuttingTable, CuttingArt) Table()
        {
            var regions = new[]
            {
                new StainedGlassRegion(Square(0, 0, 50), "#2F5FA8", "catedral", "campo"),
                new StainedGlassRegion(Square(50, 0, 50), "#B8322E", "catedral", "campo"),
            };
            var glass = new StainedGlass("T01", "retangular", 100, 50, Square(0, 0, 100), regions);
            var polygons = new Dictionary<int, IReadOnlyList<double2[]>>();
            var patterns = new List<CutPattern>();
            for (var i = 0; i < 5; i++)
            {
                var s = 10 + i * 3;
                polygons[i] = new[] { Square(0, 0, s) };
                patterns.Add(new CutPattern(i, i < 3 ? ColorFamily.Blues : ColorFamily.Reds, s * s,
                    new double4(0, 0, s, s)));
            }
            return (new CuttingTable(patterns, null, false), new CuttingArt(glass, polygons));
        }

        private static Vector2 PanelToPixel(VisualElement e, Vector2 panelPoint)
        {
            var p0 = RuntimePanelUtils.ScreenToPanel(e.panel, Vector2.zero);
            var p1 = RuntimePanelUtils.ScreenToPanel(e.panel, new Vector2(100, 100));
            var scale = (p1 - p0) / 100;
            var screen = new Vector2((panelPoint.x - p0.x) / scale.x, (panelPoint.y - p0.y) / scale.y);
            return new Vector2(screen.x, Screen.height - screen.y);
        }

        [TestCase(150, 560, TestName = "UsageBar_ShortText_KeepsTheHtmlWidth")]
        [TestCase(300, 468, TestName = "UsageBar_LongText_Shrinks")]
        [TestCase(900, 280, TestName = "UsageBar_NeverUnderHalf")]
        public void UsageBar(float text, float bar) => Assert.AreEqual(bar, CuttingTableCanvas.UsageBarFor(text), 0.01f);

        [UnityTest]
        public IEnumerator UsageText_StaysOnTheMat([Values("pt-BR", "en", "es")] string language)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(language);
            yield return null;
            var view = Object.FindAnyObjectByType<CuttingTableView>();
            var (table, art) = Table();
            view.Open(table, art, "A cozinha");
            for (var i = 0; i < 4; i++) yield return null;
            var text = view.Element("cut-usage-text");
            Assert.Greater(text.layout.width, 0);
            Assert.LessOrEqual(text.layout.xMax, 1440, "a frase acaba no tapete, sem entrar no painel das folhas");
        }

        [UnityTest]
        public IEnumerator Open_ChooseScoreAndHouseCut_ClosesWithTheSheets()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            yield return LocalizationSettings.InitializationOperation;
            var view = Object.FindAnyObjectByType<CuttingTableView>();
            Assert.IsNotNull(view, "cena sem a tela da mesa de corte");
            yield return null;
            Assert.IsFalse(view.Shown, "fechada até a bancada abrir");

            var (table, art) = Table();
            view.Open(table, art, "A cozinha");
            yield return null;
            yield return null;
            Assert.IsTrue(view.Shown);
            Assert.IsNull(view.SwatchOf(0), "sem as folhas da bancada, a cor lisa");
            Assert.AreEqual("Mesa de corte", view.TextOf("cut-title"));
            Assert.AreEqual("A cozinha · escolha a folha de cada cor e corte os moldes", view.TextOf("cut-subtitle"));
            Assert.AreEqual("Vermelhos", view.TextOf("cut-family-0-name"), "a ordem da mesa: vermelhos antes de azuis");
            Assert.AreEqual("2 moldes", view.TextOf("cut-family-0-line"));
            Assert.AreEqual("Azuis", view.TextOf("cut-family-1-name"));
            Assert.IsNull(view.TextOf("cut-family-2-name"), "só duas cores");
            Assert.AreEqual("Riscar e destacar", view.TextOf("cut-main"));
            Assert.AreEqual("Transparente: a luz passa limpa.", view.TextOf("cut-sheet-phrase"));

            // HTML: tecla 2, a opalescente; Enter risca.
            Press(_keyboard.digit2Key);
            yield return null;
            Release(_keyboard.digit2Key);
            yield return null;
            Assert.AreEqual(1, table.Chosen(ColorFamily.Reds));
            Assert.AreEqual("Leitoso: a cor fica macia.", view.TextOf("cut-sheet-phrase"));
            Press(_keyboard.enterKey);
            yield return null;
            Release(_keyboard.enterKey);
            yield return null;
            Assert.AreEqual(CuttingPhase.Scoring, table.Phase);
            Assert.AreEqual("Riscando…", view.TextOf("cut-main"));

            // HTML: "A casa corta" pelo mouse corta o resto e leva.
            var house = view.Element("cut-house");
            var picked = house.panel.Pick(house.worldBound.center);
            Assert.AreSame(house, picked, $"o painel pega {picked?.name} em {house.worldBound}");
            Set(_mouse.position, PanelToPixel(house, house.worldBound.center));
            yield return null;
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
            Assert.IsTrue(table.Finished, "a casa cortou e levou");
            Assert.AreEqual(1, table.Sheets[ColorFamily.Reds]);
            Assert.AreEqual(0, table.Sheets[ColorFamily.Blues]);
            var start = Time.realtimeSinceStartupAsDouble;
            while (view.Shown && Time.realtimeSinceStartupAsDouble - start < 3) yield return null;
            Assert.IsFalse(view.Shown, "a tela some depois de levar");
            Assert.IsNull(view.Table);
            Assert.IsTrue(table.Closed);
        }
    }
}
