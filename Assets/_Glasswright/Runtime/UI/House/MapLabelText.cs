using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.UI.House
{
    /// <summary>Um texto da planta de Merrowby: o nome do rótulo no UXML e o texto localizado (HTML: fillText do cw).</summary>
    [Serializable]
    public struct MapLabelText
    {
        [Tooltip("Nome do Label no MapPaper.uxml (mapa-titulo, mapa-rua-cais…).")]
        public string Label;

        public LocalizedString Text;
    }
}
