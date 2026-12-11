using System;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>D08 · o preço de uma ferramenta da Glass Co. no Inspector da cena de teste (HTML: FERR).</summary>
    [Serializable]
    public struct ToolPrice
    {
        [SerializeField] private string _id;
        [SerializeField, Min(0)] private int _price;

        public ToolPrice(string id, int price)
        {
            _id = id;
            _price = price;
        }

        public string Id => _id;

        public int Price => _price;
    }
}
