using System;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>A altura do marcador do próximo passo sobre uma estação (HTML: markY da estação).</summary>
    [Serializable]
    public struct StationMarkHeight
    {
        [Tooltip("Id do HTML da estação.")]
        public string Id;

        [Tooltip("Altura do centro do marcador, em metros.")]
        public float Height;
    }
}
