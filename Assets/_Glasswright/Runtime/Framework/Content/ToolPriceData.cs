using System;

namespace Glasswright.Framework.Content
{
    /// <summary>O preço de uma ferramenta na Glass Co. (GWL8.FERR); 0 no estojo da Ada.</summary>
    [Serializable]
    public struct ToolPriceData
    {
        public string Id;
        public int Price;
    }
}
