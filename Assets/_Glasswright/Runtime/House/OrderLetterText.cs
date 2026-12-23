using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>
    /// A carta de uma encomenda na mesa do correio: o corpo e a assinatura (HTML: M2[eid].carta e .assinatura, no
    /// mailLetter), ligados no Inspector.
    /// </summary>
    [Serializable]
    public struct OrderLetterText
    {
        [Tooltip("Id da encomenda (E01, E02…).")]
        public string OrderId;

        [Tooltip("O texto da carta (M2[eid].carta).")]
        public LocalizedString Body;

        [Tooltip("A assinatura (M2[eid].assinatura; vazia usa o nome do cliente, NV.nomeCli).")]
        public LocalizedString Signature;

        [Tooltip("A forma da janela em minúsculas, para a ficha (Z2.forma_nome.toLowerCase()).")]
        public LocalizedString Shape;
    }
}
