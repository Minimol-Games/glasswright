using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>Os textos da planta de uma encomenda por correio, ligados no Inspector (HTML: gwTx("planta", eid)).</summary>
    [Serializable]
    public struct PlanText
    {
        [Tooltip("A encomenda: E03, E06, E09.")]
        public string OrderId;

        [Tooltip("A obra (P.obra).")]
        public LocalizedString Work;

        [Tooltip("O lugar (P.local).")]
        public LocalizedString Place;

        [Tooltip("Quem desenhou (P.des).")]
        public LocalizedString Drawer;

        [Tooltip("A data (P.data).")]
        public LocalizedString Date;

        [Tooltip("As notas à mão (P.notas).")]
        public LocalizedString[] Notes;
    }
}
