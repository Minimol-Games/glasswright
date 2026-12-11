using System.Collections.Generic;

namespace Glasswright.Core.Options
{
    /// <summary>
    /// D09 · uma opção de ofício ou de mesa que o jeito de jogar ou o nível da mesa governam (HTML: f2.opcoes[] com
    /// presets ou mesas, e Ftq.ops). Os valores são os ids do HTML ("ligada", "exato"…).
    /// </summary>
    public sealed class GameOptionDefinition
    {
        public GameOptionDefinition(string id, IReadOnlyList<string> values, OptionScope scope,
            IReadOnlyDictionary<PlayStyle, string> presetValues, IReadOnlyDictionary<TableLevel, string> tableValues)
        {
            Id = id;
            Values = values;
            Scope = scope;
            PresetValues = presetValues ?? new Dictionary<PlayStyle, string>();
            TableValues = tableValues ?? new Dictionary<TableLevel, string>();
        }

        /// <summary>O id da opção (HTML: "mesa.encaixe", "oficio.solda"…).</summary>
        public string Id { get; }

        /// <summary>Os valores possíveis, na ordem do HTML (valores).</summary>
        public IReadOnlyList<string> Values { get; }

        public OptionScope Scope { get; }

        /// <summary>O valor em cada jeito de jogar (HTML: presets).</summary>
        public IReadOnlyDictionary<PlayStyle, string> PresetValues { get; }

        /// <summary>O valor em cada nível da mesa (HTML: mesas); vence o do jeito.</summary>
        public IReadOnlyDictionary<TableLevel, string> TableValues { get; }

        /// <summary>
        /// O valor do jeito e da mesa (HTML: l8 e ftq_padroesOpcoes, mesas[mesa] ?? presets[jeito] ?? valores[0]).
        /// </summary>
        public string ValueFor(PlayStyle style, TableLevel level)
        {
            if (TableValues.TryGetValue(level, out var byTable)) return byTable;
            if (PresetValues.TryGetValue(style, out var byStyle)) return byStyle;
            return Values.Count > 0 ? Values[0] : null;
        }
    }
}
