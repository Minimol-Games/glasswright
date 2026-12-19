using System;

namespace Glasswright.Framework.Content
{
    /// <summary>A repartição de vidro de um vitral na galeria (HTML: NV.galSplit).</summary>
    [Serializable]
    public sealed class StainedGlassSplitData
    {
        public string StainedGlass;
        public FamilyAmountData[] Split = new FamilyAmountData[0];
    }
}
