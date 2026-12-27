using System.Collections.Generic;

namespace Glasswright.Core.Options
{
    /// <summary>E11 · uma linha das Opções: o id, onde ela fica, os valores na ordem da tela e o padrão.</summary>
    public sealed class OptionEntry
    {
        public OptionEntry(OptionTab tab, OptionGroup group, string id, string defaultValue, params string[] values)
        {
            Tab = tab;
            Group = group;
            Id = id;
            Default = defaultValue;
            Values = values;
        }

        public OptionTab Tab { get; }

        public OptionGroup Group { get; }

        public string Id { get; }

        /// <summary>O valor sem nada no save, quando nenhum jeito de jogar nem mesa a governa (HTML: padrao).</summary>
        public string Default { get; }

        public IReadOnlyList<string> Values { get; }
    }
}
