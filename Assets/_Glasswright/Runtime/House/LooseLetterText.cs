using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>
    /// Uma carta avulsa da mesa do correio (HTML: NV.carta(id)): local, saudação, corpo, assinatura e a legenda ao
    /// guardá-la (NV.cartaLida), ligados no Inspector.
    /// </summary>
    [Serializable]
    public struct LooseLetterText
    {
        [Tooltip("Id da carta (hale, pembroke, lucy, ada2, bath, adaPostal2…).")]
        public string LetterId;

        [Tooltip("Local e data: {0} o dia e {1} o mês de ontem (HTML: dt e o GWf do cabeçalho).")]
        public LocalizedString Place;

        public LocalizedString Greeting;

        public LocalizedString Body;

        public LocalizedString Signature;

        [Tooltip("Legenda ao guardar (NV.cartaLida); vazia usa \"A carta foi para o caderno.\".")]
        public LocalizedString ReadCaption;
    }
}
