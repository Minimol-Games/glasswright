using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>A mesa do mapa de Merrowby com os alfinetes (C12; HTML: ln("mapa") build, Sf e n.pins).</summary>
    public sealed class TownMapView : MonoBehaviour
    {
        [Tooltip("Os alfinetes, na ordem do HTML (Sf): casa, E01, E02, forn, E05.")]
        [SerializeField] private MapPin[] _pins = new MapPin[0];

        public IReadOnlyList<MapPin> Pins => _pins;

        /// <summary>O alfinete do destino <paramref name="id"/>, ou null.</summary>
        public MapPin Pin(string id)
        {
            foreach (var p in _pins)
                if (p != null && p.Id == id) return p;
            return null;
        }
    }
}
