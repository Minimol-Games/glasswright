using System;
using Glasswright.Core.Options;

namespace Glasswright.Framework.Content
{
    /// <summary>O valor de uma opção num jeito de jogar (HTML: presets).</summary>
    [Serializable]
    public struct OptionPresetData
    {
        public PlayStyle Style;
        public string Value;
    }
}
