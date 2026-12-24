using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>O nome de um destino do mapa de Merrowby (HTML: Sf[].nome), ligado no Inspector.</summary>
    [Serializable]
    public struct MapPlaceName
    {
        [Tooltip("Destino: casa, forn, E01, E02 ou E05.")]
        public string Id;

        public LocalizedString Name;
    }
}
