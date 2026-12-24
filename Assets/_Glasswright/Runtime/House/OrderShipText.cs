using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>
    /// Como vai o caixote de uma encomenda por carta (trem ou barco), na fala do Sr. Tobin (HTML: NV.tx("envio", eid)),
    /// ligado no Inspector.
    /// </summary>
    [Serializable]
    public struct OrderShipText
    {
        [Tooltip("Id da encomenda (E03, E06, E09).")]
        public string OrderId;

        [Tooltip("A frase do envio.")]
        public LocalizedString Text;
    }
}
