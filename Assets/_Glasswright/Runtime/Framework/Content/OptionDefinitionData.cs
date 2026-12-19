using System;
using Glasswright.Core.Options;

namespace Glasswright.Framework.Content
{
    /// <summary>Uma opção do jogo (HTML: opções da bancada, Data/Html/common/options.json).</summary>
    [Serializable]
    public sealed class OptionDefinitionData
    {
        public string Id;
        public string[] Values = new string[0];
        public OptionScope Scope;
        public OptionPresetData[] Presets = new OptionPresetData[0];
        public OptionTableData[] Tables = new OptionTableData[0];
    }
}
