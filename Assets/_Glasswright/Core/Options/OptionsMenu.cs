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

        /// <summary>Alguma opção mudou desde que a tela abriu.</summary>
        public bool Changed { get; private set; }

        public void Open(OptionTab tab)
        {
            Tab = tab;
            Rows = OptionsCatalog.Of(tab);
            Index = 0;
        }

        /// <summary>A aba seguinte ou anterior, em roda (HTML: as setas nas abas).</summary>
        public void MoveTab(int direction) => Open((OptionTab)(((int)Tab + direction + TabCount) % TabCount));

        /// <summary>A linha seguinte ou anterior, sem dar a volta.</summary>
        public void Move(int direction) => Focus(Math.Clamp(Index + direction, 0, Rows.Count - 1));

        public void Focus(int row)
        {
            if (row >= 0 && row < Rows.Count) Index = row;
        }

        /// <summary>O valor de uma linha: o do save, o do jeito e da mesa, ou o padrão.</summary>
        public string ValueOf(OptionEntry o) => OptionsFlow.Value(_state, _content, o.Id) ?? o.Default;

        /// <summary>O valor seguinte ou anterior da linha em foco, em roda (HTML: H1, as setas).</summary>
        public bool Step(int direction)
        {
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
            var chosen = Selected.Values[value];
            if (ValueOf(Selected) == chosen) return false;
            OptionsFlow.SetOption(_state, _content, Selected.Id, chosen);
            Changed = true;
            return true;
        }
    }
}
