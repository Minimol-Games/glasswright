using System;

namespace Glasswright.Framework.Content
{
    /// <summary>Um disco (HTML: DISCOS): se está à venda na demo e o preço.</summary>
    [Serializable]
    public struct RecordContentData
    {
        public string Id;
        public bool ForSale;
        public int Price;
    }
}
