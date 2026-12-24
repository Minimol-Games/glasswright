using System;
using Glasswright.Core.House;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>
    /// O agradecimento de uma encomenda na mesa do correio (HTML: NV.tx("agradece", eid) e GWagr[eid]): corpo,
    /// assinatura e o tempo explicado no pé, ligados no Inspector.
    /// </summary>
    [Serializable]
    public struct ThanksLetterText
    {
        [Tooltip("Id da encomenda (E01, E02…).")]
        public string OrderId;

        public LocalizedString Body;

        public LocalizedString Signature;

        [Tooltip("O tempo explicado (\"Escrito de manhã cedo, entregue em mãos.\").")]
        public LocalizedString Time;

        [Tooltip("O papel da carta na parede de memórias (HTML: agradece[eid].papel).")]
        public ThanksPaper Paper;
    }
}
