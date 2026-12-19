using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>O nome localizado de um vitral (HTML: Z2[id].nome), ligado no Inspector.</summary>
    [Serializable]
    public struct StainedGlassNameText
    {
        [Tooltip("Id do vitral (V01…, B01, B02).")]
        public string StainedGlass;

        public LocalizedString Name;
    }
}
