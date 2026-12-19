using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>O título e o cliente localizados de uma encomenda (HTML: M2[eid].titulo e NV.nomeCli), ligados no Inspector.</summary>
    [Serializable]
    public struct OrderTitleText
    {
        [Tooltip("Id da encomenda (E01, E02…).")]
        public string OrderId;

        public LocalizedString Title;

        [Tooltip("O nome do cliente (f2.clientes[].nome).")]
        public LocalizedString Client;
    }
}
