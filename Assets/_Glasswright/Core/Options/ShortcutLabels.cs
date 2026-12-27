using System;
using System.Collections.Generic;
using Glasswright.Core.State;

namespace Glasswright.Core.Options
{
    /// <summary>
    /// H · as teclas nos textos da bancada: troca o nome da tecla de fábrica ("Q") pelo da tecla de agora (HTML: S1).
    /// </summary>
    public sealed class ShortcutLabels
    {
        private const string Separator = " \u00B7 ";

        private readonly Dictionary<string, string> _now = new Dictionary<string, string>();

        /// <param name="s">O jogo com os atalhos.</param>
        /// <param name="label">O nome de uma tecla na língua do jogo.</param>
        public ShortcutLabels(GameState s, Func<string, string> label)
        {
            foreach (var a in Shortcuts.All) _now[label(a.DefaultKeys[0])] = label(Shortcuts.Keys(s, a.Id)[0]);
        }

        /// <summary>O texto com as teclas de agora: "Q", "E · J" ou "Espaço (segurar)". O que não é tecla fica como está.</summary>
        public string Relabel(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var parts = text.Split(new[] { Separator }, StringSplitOptions.None);
            for (var i = 0; i < parts.Length; i++) parts[i] = One(parts[i]);
            return string.Join(Separator, parts);
        }

        private string One(string text)
        {
            if (_now.TryGetValue(text, out var key)) return key;
            var space = text.IndexOf(' ');
            return space > 0 && _now.TryGetValue(text.Substring(0, space), out key) ? key + text.Substring(space) : text;
        }
    }
}
