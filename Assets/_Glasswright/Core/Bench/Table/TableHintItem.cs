using System.Collections.Generic;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>D10 · um item da barra de dicas do montar: as teclas (HTML: kbd e G8) e o texto.</summary>
    public readonly struct TableHintItem
    {
        public TableHintItem(TableHint text, params string[] keys)
        {
            Text = text;
            Keys = keys;
        }

        /// <summary>O texto do item.</summary>
        public TableHint Text { get; }

        /// <summary>As teclas ou botões, na ordem; vazio no "Arraste as peças".</summary>
        public IReadOnlyList<string> Keys { get; }
    }
}
