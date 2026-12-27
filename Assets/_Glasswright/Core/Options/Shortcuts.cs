using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.State;

namespace Glasswright.Core.Options
{
    /// <summary>
    /// H · os atalhos de teclado da bancada e a troca deles (HTML: c4, setAtalho, restaurarAtalhos, sl). As teclas são os
    /// nomes do Input System ("r", "space", "numpadPlus"); o save só guarda a lista depois da primeira troca.
    /// </summary>
    public static class Shortcuts
    {
        public const string Rotate = "girar";
        public const string Border = "borda";
        public const string Reference = "referencia";
        public const string Spread = "espalhar";
        public const string Gather = "juntar";
        public const string Piles = "bandejas";
        public const string Lead = "chumbo";
        public const string Locator = "localizador";
        public const string Magnifier = "lupa";
        public const string Cloth = "pano";
        public const string CloseUp = "contra_luz";
        public const string ZoomIn = "zoom_mais";
        public const string ZoomOut = "zoom_menos";
        public const string Pause = "pausa";
        public const string Fit = "ajustar";
        public const string Undo = "desfazer";
        public const string NewPile = "novo_monte";

        public const string EscapeKey = "escape";

        /// <summary>As ações, na ordem da tela (HTML: c4).</summary>
        public static IReadOnlyList<ShortcutEntry> All { get; } = new[]
        {
            new ShortcutEntry(Rotate, "r"),
            new ShortcutEntry(Border, "b"),
            new ShortcutEntry(Reference, "q"),
            new ShortcutEntry(Spread, "e"),
            new ShortcutEntry(Gather, "j"),
            new ShortcutEntry(Piles, "t"),
            new ShortcutEntry(Lead, "k"),
            new ShortcutEntry(Locator, "f"),
            new ShortcutEntry(Magnifier, "l"),
            new ShortcutEntry(Cloth, "c"),
            new ShortcutEntry(CloseUp, "space"),
            new ShortcutEntry(ZoomIn, "equals", "numpadPlus"),
            new ShortcutEntry(ZoomOut, "minus", "numpadMinus"),
            new ShortcutEntry(Pause, EscapeKey),
            new ShortcutEntry(Fit, "0", "numpad0"),
            new ShortcutEntry(Undo, "z"),
            new ShortcutEntry(NewPile, "n"),
        };

        // HTML: sl. O F11 é a tela cheia do jogo.
        private static readonly HashSet<string> Reserved = new HashSet<string>
        {
            "backquote", "f9", "f11", "tab", "enter", "leftMeta", "rightMeta", "leftAlt", "rightAlt", "leftShift", "rightShift",
            "leftCtrl", "rightCtrl", "contextMenu",
        };

        public static bool IsReserved(string key) => Reserved.Contains(key);

        /// <summary>As teclas de agora de uma ação.</summary>
        public static IReadOnlyList<string> Keys(GameState s, string id) =>
            s.Shortcuts.TryGetValue(id, out var keys) && keys.Count > 0 ? keys : All.First(a => a.Id == id).DefaultKeys;

        /// <summary>A ação que usa a tecla, ou null (HTML: acaoDaTecla).</summary>
        public static string ActionOf(GameState s, string key) => All.FirstOrDefault(a => Keys(s, a.Id).Contains(key))?.Id;

        /// <summary>
        /// Põe a tecla na ação. A ação que já usava a tecla fica com a antiga desta e é devolvida; sem nenhuma, null.
        /// </summary>
        public static string Set(GameState s, string id, string key)
        {
            var before = All.ToDictionary(a => a.Id, a => Keys(s, a.Id).ToList());
            var old = before[id][0];
            string swapped = null;
            foreach (var a in All)
            {
                if (a.Id == id || !before[a.Id].Contains(key)) continue;
                before[a.Id] = before[a.Id].Select(k => k == key ? old : k).ToList();
                swapped = a.Id;
            }
            before[id] = new[] { key }.Concat(before[id].Skip(1).Where(k => k != key)).ToList();
            foreach (var a in All) s.Shortcuts[a.Id] = before[a.Id];
            return swapped;
        }

        /// <summary>Volta às teclas de fábrica.</summary>
        public static void Restore(GameState s) => s.Shortcuts.Clear();
    }
}
