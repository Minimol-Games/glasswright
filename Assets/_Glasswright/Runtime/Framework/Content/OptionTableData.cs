using System;
using Glasswright.Core.Options;

namespace Glasswright.Framework.Content
{
    /// <summary>O valor de uma opção num nível de mesa (HTML: mesas).</summary>
    [Serializable]
    public struct OptionTableData
    {
        public TableLevel Level;
        public string Value;
    }
}
