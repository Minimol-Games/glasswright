using System.Collections.Generic;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using UnityEngine.InputSystem;

namespace Glasswright.Framework.Input
{
    /// <summary>
    /// H · leva os atalhos do jogo às Input Actions da bancada: troca só as teclas; mouse, gamepad e o Ctrl do desfazer
    /// ficam. O Esc sempre pausa e volta, então não serve a outra ação (HTML: o keydown trata o Escape antes de L.tecla).
    /// </summary>
    public static class ShortcutBindings
    {
        private const string Map = "Bench";
        private const string KeyboardPath = "<Keyboard>/";

        private static readonly Dictionary<string, string> Actions = new Dictionary<string, string>
        {
            [Shortcuts.Rotate] = "RotatePiece", [Shortcuts.Border] = "BorderFilter", [Shortcuts.Reference] = "Reference",
            [Shortcuts.Spread] = "Spread", [Shortcuts.Gather] = "Gather", [Shortcuts.Piles] = "Piles",
            [Shortcuts.Lead] = "LeadFilter", [Shortcuts.Locator] = "Locator", [Shortcuts.Magnifier] = "Magnifier",
            [Shortcuts.Cloth] = "Cloth", [Shortcuts.CloseUp] = "CloseUp", [Shortcuts.ZoomIn] = "ZoomIn",
            [Shortcuts.ZoomOut] = "ZoomOut", [Shortcuts.Pause] = "Pause", [Shortcuts.Fit] = "Fit", [Shortcuts.Undo] = "Undo",
            [Shortcuts.NewPile] = "NewPile",
        };

        public static void Apply(InputActionAsset asset, GameState s)
        {
            var map = asset.FindActionMap(Map, true);
            foreach (var shortcut in Shortcuts.All)
            {
                var action = map.FindAction(Actions[shortcut.Id], true);
                var keys = Shortcuts.Keys(s, shortcut.Id);
                var n = 0;
                for (var i = 0; i < action.bindings.Count; i++)
                {
                    var b = action.bindings[i];
                    if (b.path == null || !b.path.StartsWith(KeyboardPath) || b.isPartOfComposite && b.name == "modifier") continue;
                    var key = n < keys.Count ? keys[n] : null;
                    n++;
                    if (key == Shortcuts.EscapeKey && shortcut.Id != Shortcuts.Pause) key = null;
                    var path = key == null ? "" : KeyboardPath + key;
                    if (path == b.path) action.RemoveBindingOverride(i);
                    else action.ApplyBindingOverride(i, path);
                }
            }
        }
    }
}
