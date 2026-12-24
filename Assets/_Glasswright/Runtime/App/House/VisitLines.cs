using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    /// <summary>As três falas da visita de um cliente, na ordem (HTML: VIS[eid].ante).</summary>
    [Serializable]
    public sealed class VisitLines
    {
        [Tooltip("Encomenda: E01, E02 ou E05.")]
        public string OrderId;

        public LocalizedString[] Lines = new LocalizedString[0];
    }
}
