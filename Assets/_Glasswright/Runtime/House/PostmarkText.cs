using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>
    /// O carimbo redondo de uma carta: "LUGAR · HORA · {0}", com {0} a data (HTML: GWcarimbos), ligado no Inspector.
    /// </summary>
    [Serializable]
    public struct PostmarkText
    {
        [Tooltip("A chave do HTML: merrowby, E03, E06, E09, adaCarta.")]
        public string Key;

        [Tooltip("O carimbo, com {0} a data (AP 3 07).")]
        public LocalizedString Text;
    }
}
