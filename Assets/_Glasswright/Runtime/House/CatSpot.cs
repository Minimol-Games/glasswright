using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>Um lugar do gato da loja: posição no cômodo, giro e a legenda daquele canto (HTML: catSync).</summary>
    [Serializable]
    public struct CatSpot
    {
        [Tooltip("Posição da base do gato no cômodo (HTML spots[h], com o z espelhado).")]
        public Vector3 Position;

        [Tooltip("Giro em graus no eixo Y (HTML: −rotation.y em graus).")]
        public float Yaw;

        [Tooltip("Legenda ao olhar o gato nesse canto.")]
        public LocalizedString Caption;
    }
}
