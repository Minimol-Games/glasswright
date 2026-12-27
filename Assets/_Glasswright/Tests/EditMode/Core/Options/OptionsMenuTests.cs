using System.Collections.Generic;
using System.IO;
using System.Linq;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Flow;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Options
{
    /// <summary>E11 · a lista das Opções contra a tela do HTML (options-screen.json) e a troca dos valores.</summary>
    public sealed class OptionsMenuTests
    {
        private static readonly Dictionary<OptionTab, string> HtmlTabs = new Dictionary<OptionTab, string>
        {
            [OptionTab.Craft] = "Of\u00EDcio", [OptionTab.Table] = "Mesa", [OptionTab.Accessibility] = "Acessibilidade",
            [OptionTab.Display] = "Visual e acesso", [OptionTab.Controls] = "Controles", [OptionTab.Language] = "Idioma",
        };

        private static List<JToken> HtmlRows(OptionTab tab) =>
            JObject.Parse(File.ReadAllText("Assets/_Glasswright/Data/Html/common/options-screen.json"))["tabs"]!["pt"]!
                .First(t => (string)t["id"] == HtmlTabs[tab])["rows"]!.Where(r => (string)r["kind"] == "option").ToList();

        [Test]
        public void Of_EveryTab_FollowsTheHtmlOrderValuesAndDefaults([Values] OptionTab tab)
        {
            var html = HtmlRows(tab);
            var rows = OptionsCatalog.Of(tab);

            Assert.IsNotEmpty(rows);
            CollectionAssert.AreEqual(html.Select(r => (string)r["id"]).Where(id => rows.Any(o => o.Id == id)),
                rows.Select(o => o.Id));
            foreach (var o in rows)
            {
                var r = html.First(x => (string)x["id"] == o.Id);
                CollectionAssert.AreEqual(r["values"]!.Select(v => (string)v), o.Values, o.Id);
            }
        }

        [Test]
        public void ValueOf_NewGame_MatchesTheHtmlScreen([Values] OptionTab tab)
        {
            var menu = new OptionsMenu(NewGameFactory.Create(HtmlContent.Instance), HtmlContent.Instance, tab);

            foreach (var o in menu.Rows)
                Assert.AreEqual((string)HtmlRows(tab).First(r => (string)r["id"] == o.Id)["now"], menu.ValueOf(o), o.Id);
        }

        [Test]
        public void Step_WrapsAroundTheValues_AndMarksTheChange()
        {
            var s = NewGameFactory.Create(HtmlContent.Instance);
            var menu = new OptionsMenu(s, HtmlContent.Instance);
            Assert.IsFalse(menu.Changed);

            Assert.IsTrue(menu.Step(-1), "completa → automatica, em roda");
            Assert.IsTrue(CraftFlow.IsAuto(s, CraftStage.Visit));
            Assert.IsTrue(menu.Changed);
            Assert.IsTrue(menu.Step(1));
            Assert.IsFalse(CraftFlow.IsAuto(s, CraftStage.Visit));
        }

        [Test]
        public void Choose_SameValue_ChangesNothing()
        {
            var menu = new OptionsMenu(NewGameFactory.Create(HtmlContent.Instance), HtmlContent.Instance);

            Assert.IsFalse(menu.Choose(2, 0));
            Assert.AreEqual(2, menu.Index, "o foco vai à linha tocada");
            Assert.IsFalse(menu.Changed);
        }

        [Test]
        public void Move_StopsAtTheEnds_AndTabsWrap()
        {
            var menu = new OptionsMenu(NewGameFactory.Create(HtmlContent.Instance), HtmlContent.Instance);

            menu.Move(-1);
            Assert.AreEqual(0, menu.Index);
            for (var i = 0; i < 30; i++) menu.Move(1);
            Assert.AreEqual(menu.Rows.Count - 1, menu.Index);

            menu.MoveTab(-1);
            Assert.AreEqual(OptionTab.Language, menu.Tab);
            Assert.AreEqual(0, menu.Index);
            menu.MoveTab(1);
            Assert.AreEqual(OptionTab.Craft, menu.Tab);
        }

        [Test]
        public void IsGamepadOn_NewGame_IsOn_UntilTurnedOff()
        {
            var s = NewGameFactory.Create(HtmlContent.Instance);
            Assert.IsTrue(OptionsCatalog.IsGamepadOn(s, HtmlContent.Instance));
            s.Options.Remove(OptionsCatalog.Gamepad);
            Assert.IsTrue(OptionsCatalog.IsGamepadOn(s, HtmlContent.Instance));

            var menu = new OptionsMenu(s, HtmlContent.Instance, OptionTab.Controls);
            menu.Focus(menu.Rows.Count - 1);
            Assert.AreEqual(OptionsCatalog.Gamepad, menu.Selected.Id);
            Assert.AreEqual("ligado", menu.ValueOf(menu.Selected));
            menu.Step(1);
            Assert.IsFalse(OptionsCatalog.IsGamepadOn(s, HtmlContent.Instance));
        }

        [Test]
        public void Choose_AccessibilityAndControls_ReachTheTable()
        {
            var c = HtmlContent.Instance;
            var s = NewGameFactory.Create(c);
            var menu = new OptionsMenu(s, c, OptionTab.Accessibility);
            void Set(string id, string value)
            {
                for (var row = 0; row < menu.Rows.Count; row++)
                    if (menu.Rows[row].Id == id) menu.Choose(row, menu.Rows[row].Values.ToList().IndexOf(value));
            }
            Set("acesso.simbolos", "ligados");
            Set("acesso.movimento", "ligado");
            Set("acesso.tempo_gestos", "sem_pressa");
            Set("acesso.alternar", "ligado");
            Set("acesso.gestos_clique", "ligado");
            menu.Open(OptionTab.Controls);
            menu.Choose(0, 0);

            var table = BenchTableOptions.From(s, c);
            Assert.IsTrue(table.ColorSymbols && table.ToggleHold && table.ClickGestures && table.InvertWheel && table.ReducedMotion);
            Assert.AreEqual(GestureTime.NoRush, table.GestureTime);
        }

        [Test]
        public void NeedsPurchase_OnlyWhenBoughtValueWithoutTheTool()
        {
            var none = new HashSet<string>();

            Assert.IsTrue(OptionsCatalog.NeedsPurchase("mesa.lupa", "comprada", none));
            Assert.IsFalse(OptionsCatalog.NeedsPurchase("mesa.lupa", "ligada", none));
            Assert.IsFalse(OptionsCatalog.NeedsPurchase("mesa.bandejas", "compradas", new HashSet<string> { "L02" }));
            Assert.IsFalse(OptionsCatalog.NeedsPurchase("oficio.corte", "completa", none));
        }
    }
}
