using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    /// <summary>C17 · o que o cavalete conta de um disco (HTML: NV.DISCOS[].formacao e .selo).</summary>
    [Serializable]
    internal struct RecordInfoText
    {
        [Tooltip("Id do disco (oficina, padaria…).")]
        public string Id;

        [Tooltip("Quem toca: \"piano e violino\".")]
        public LocalizedString Players;

        [Tooltip("A gravadora, o número e o rótulo.")]
        public LocalizedString Label;
    }
}
