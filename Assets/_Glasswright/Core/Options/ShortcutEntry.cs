using System.Collections.Generic;

namespace Glasswright.Core.Options
{
    /// <summary>H · uma ação da bancada que tem tecla: o id do HTML e as teclas de fábrica.</summary>
    public sealed class ShortcutEntry
    {
        public ShortcutEntry(string id, params string[] keys)
        {
            Id = id;
            DefaultKeys = keys;
        }

        public string Id { get; }

        /// <summary>A primeira é a que a tela mostra e troca; a segunda é a do teclado numérico.</summary>
        public IReadOnlyList<string> DefaultKeys { get; }
    }
}
