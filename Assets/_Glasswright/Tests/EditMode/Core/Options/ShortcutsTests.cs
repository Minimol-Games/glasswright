using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Options
{
    /// <summary>H · os atalhos de teclado (HTML: c4, setAtalho, restaurarAtalhos, sl).</summary>
    public sealed class ShortcutsTests
    {
        private static string First(GameState s, string id) => Shortcuts.Keys(s, id)[0];

        [Test]
        public void Keys_NewGame_AreTheDefaults()
        {
            var s = new GameState();

            Assert.AreEqual(17, Shortcuts.All.Count);
            CollectionAssert.AreEqual(new[] { "equals", "numpadPlus" }, Shortcuts.Keys(s, Shortcuts.ZoomIn));
            Assert.AreEqual(Shortcuts.Border, Shortcuts.ActionOf(s, "b"));
            Assert.IsNull(Shortcuts.ActionOf(s, "g"));
            CollectionAssert.AllItemsAreUnique(Shortcuts.All.SelectMany(a => a.DefaultKeys));
            Assert.IsFalse(Shortcuts.All.SelectMany(a => a.DefaultKeys).Any(Shortcuts.IsReserved));
        }

        [Test]
        public void Set_FreeKey_MovesOnlyThatAction()
        {
            var s = new GameState();

            Assert.IsNull(Shortcuts.Set(s, Shortcuts.Border, "g"));
            Assert.AreEqual("g", First(s, Shortcuts.Border));
            Assert.IsNull(Shortcuts.ActionOf(s, "b"));
            Assert.AreEqual("q", First(s, Shortcuts.Reference));
        }

        [Test]
        public void Set_KeyInUse_SwapsWithTheOldOne()
        {
            var s = new GameState();

            Assert.AreEqual(Shortcuts.Reference, Shortcuts.Set(s, Shortcuts.Border, "q"));
            Assert.AreEqual("q", First(s, Shortcuts.Border));
            Assert.AreEqual("b", First(s, Shortcuts.Reference));
        }

        [Test]
        public void Set_NumpadKeys_FollowTheHtml()
        {
            var s = new GameState();

            Assert.AreEqual(Shortcuts.ZoomIn, Shortcuts.Set(s, Shortcuts.Border, "numpadPlus"));
            CollectionAssert.AreEqual(new[] { "equals", "b" }, Shortcuts.Keys(s, Shortcuts.ZoomIn));
            Assert.IsNull(Shortcuts.Set(s, Shortcuts.ZoomOut, "numpadMinus"), "a segunda tecla da própria ação");
            CollectionAssert.AreEqual(new[] { "numpadMinus" }, Shortcuts.Keys(s, Shortcuts.ZoomOut));
        }

        [Test]
        public void Restore_GoesBackToTheDefaults()
        {
            var s = new GameState();
            Shortcuts.Set(s, Shortcuts.Border, "q");
            Shortcuts.Restore(s);

            Assert.AreEqual("b", First(s, Shortcuts.Border));
            Assert.AreEqual("q", First(s, Shortcuts.Reference));
        }

        [Test]
        public void Relabel_ChangesOnlyTheKeysInTheText()
        {
            var s = new GameState();
            Shortcuts.Set(s, Shortcuts.Spread, "g");
            Shortcuts.Set(s, Shortcuts.CloseUp, "v");
            var labels = new ShortcutLabels(s, k => k == "space" ? "Espaço" : k.ToUpperInvariant());

            Assert.AreEqual("G \u00B7 J", labels.Relabel("E \u00B7 J"));
            Assert.AreEqual("V (segurar)", labels.Relabel("Espaço (segurar)"));
            Assert.AreEqual("Roda \u00B7 Shift", labels.Relabel("Roda \u00B7 Shift"));
            Assert.IsNull(labels.Relabel(null));
        }

        [Test]
        public void Menu_MovesThroughTheListInTwoColumns()
        {
            var s = NewGameFactory.Create(HtmlContent.Instance);
            var menu = new OptionsMenu(s, HtmlContent.Instance, OptionTab.Controls);
            Assert.AreEqual(-1, menu.Shortcut);

            menu.Move(1);
            Assert.AreEqual(OptionsCatalog.KeyboardShortcuts, menu.Selected.Id);
            Assert.AreEqual(0, menu.Shortcut);
            Assert.IsFalse(menu.Step(1));
            Assert.AreEqual(1, menu.Shortcut);
            menu.Move(1);
            Assert.AreEqual(3, menu.Shortcut);
            menu.FocusShortcut(15);
            menu.Move(1);
            Assert.AreEqual(16, menu.Shortcut, "a última linha só tem uma");
            menu.Move(1);
            Assert.AreEqual(OptionsMenu.RestoreShortcuts, menu.Shortcut);
            menu.Move(1);
            Assert.AreEqual(OptionsCatalog.Gamepad, menu.Selected.Id);
            Assert.AreEqual(-1, menu.Shortcut);
            menu.Move(-1);
            Assert.AreEqual(OptionsMenu.RestoreShortcuts, menu.Shortcut);
            menu.Move(-1);
            Assert.AreEqual(16, menu.Shortcut);
            menu.FocusShortcut(1);
            menu.Move(-1);
            Assert.AreEqual(0, menu.Index);
            Assert.AreEqual(-1, menu.Shortcut);
            Assert.IsFalse(menu.Changed);

            menu.FocusShortcut(1);
            Assert.AreEqual(Shortcuts.Reference, menu.SetShortcut("q"));
            Assert.IsTrue(menu.Changed);
            menu.ResetShortcuts();
            Assert.AreEqual("b", First(s, Shortcuts.Border));
        }
    }
}
