using System;
using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Options
{
    /// <summary>E11 · a tela de Opções aberta: a aba, a linha em foco e a troca dos valores. HTML: T10 (nl).</summary>
    public sealed class OptionsMenu
    {
        private static readonly int TabCount = Enum.GetValues(typeof(OptionTab)).Length;

        private readonly GameState _state;
        private readonly IGameContent _content;

        public OptionsMenu(GameState state, IGameContent content, OptionTab tab = OptionTab.Craft)
        {
            _state = state;
            _content = content;
            Open(tab);
        }

        public OptionTab Tab { get; private set; }

        public IReadOnlyList<OptionEntry> Rows { get; private set; }

        /// <summary>A linha em foco, que manda na ajuda.</summary>
        public int Index { get; private set; }

        public OptionEntry Selected => Rows[Index];

        /// <summary>O lugar do botão "Restaurar teclas" depois da última tecla da lista.</summary>
        public static int RestoreShortcuts => Shortcuts.All.Count;

        /// <summary>
        /// Dentro da linha dos atalhos, a tecla em foco (a ordem é a do <see cref="Shortcuts.All"/>, em duas colunas) ou o
        /// <see cref="RestoreShortcuts"/>; -1 fora dela.
        /// </summary>
        public int Shortcut { get; private set; } = -1;

        private bool OnShortcuts => Selected.Id == OptionsCatalog.KeyboardShortcuts;

        /// <summary>Alguma opção mudou desde que a tela abriu.</summary>
        public bool Changed { get; private set; }

        public void Open(OptionTab tab)
        {
            Tab = tab;
            Rows = OptionsCatalog.Of(tab);
            Index = 0;
            Shortcut = -1;
        }

        /// <summary>A aba seguinte ou anterior, em roda (HTML: as setas nas abas).</summary>
        public void MoveTab(int direction) => Open((OptionTab)(((int)Tab + direction + TabCount) % TabCount));

        /// <summary>A linha seguinte ou anterior, sem dar a volta.</summary>
        public void Move(int direction)
        {
            if (OnShortcuts && MoveInShortcuts(direction)) return;
            Focus(Math.Clamp(Index + direction, 0, Rows.Count - 1));
            if (OnShortcuts) Shortcut = direction > 0 ? 0 : RestoreShortcuts;
        }

        // A lista tem duas colunas; o "Restaurar teclas" vem depois da última linha. Devolve se ficou nela.
        private bool MoveInShortcuts(int direction)
        {
            var last = Shortcuts.All.Count - 1;
            if (direction > 0)
            {
                if (Shortcut == RestoreShortcuts) return Index == Rows.Count - 1;
                Shortcut = Shortcut < 0 ? 0 : Shortcut + 2 <= last ? Shortcut + 2
                    : Shortcut / 2 < last / 2 ? last : RestoreShortcuts;
                return true;
            }
            if (Shortcut == RestoreShortcuts) Shortcut = last;
            else if (Shortcut >= 2) Shortcut -= 2;
            else return Index == 0;
            return true;
        }

        /// <summary>O foco numa tecla da lista, ou no botão de restaurar.</summary>
        public void FocusShortcut(int shortcut)
        {
            for (var i = 0; i < Rows.Count; i++)
                if (Rows[i].Id == OptionsCatalog.KeyboardShortcuts)
                {
                    Index = i;
                    Shortcut = Math.Clamp(shortcut, 0, RestoreShortcuts);
                }
        }

        /// <summary>Troca a tecla em foco; devolve a ação que ficou com a antiga, ou null (HTML: B, setAtalho).</summary>
        public string SetShortcut(string key)
        {
            Changed = true;
            return Shortcuts.Set(_state, Shortcuts.All[Shortcut].Id, key);
        }

        /// <summary>Todas as teclas de volta (HTML: restaurarAtalhos).</summary>
        public void ResetShortcuts()
        {
            Changed = true;
            Shortcuts.Restore(_state);
        }

        public void Focus(int row)
        {
            if (row < 0 || row >= Rows.Count) return;
            Index = row;
            Shortcut = -1;
        }

        /// <summary>O valor de uma linha: o do save, o do jeito e da mesa, ou o padrão.</summary>
        public string ValueOf(OptionEntry o) => OptionsFlow.Value(_state, _content, o.Id) ?? o.Default;

        /// <summary>O valor seguinte ou anterior da linha em foco, em roda (HTML: H1, as setas).</summary>
        public bool Step(int direction)
        {
            if (OnShortcuts)
            {
                if (Shortcut != RestoreShortcuts) Shortcut = Math.Clamp(Shortcut + direction, 0, Shortcuts.All.Count - 1);
                return false;
            }
            var values = Selected.Values;
            var at = 0;
            for (var i = 0; i < values.Count; i++)
                if (values[i] == ValueOf(Selected)) at = i;
            return Choose(Index, (at + direction + values.Count) % values.Count);
        }

        /// <summary>Escolhe um valor e leva o foco à linha dele. Devolve se mudou (HTML: f.setOpcao).</summary>
        public bool Choose(int row, int value)
        {
            Focus(row);
            if (OnShortcuts) return false;
            var chosen = Selected.Values[value];
            if (ValueOf(Selected) == chosen) return false;
            OptionsFlow.SetOption(_state, _content, Selected.Id, chosen);
            Changed = true;
            return true;
        }
    }
}
