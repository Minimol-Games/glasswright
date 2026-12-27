using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>A mesa do mapa de Merrowby com os alfinetes (C12; HTML: ln("mapa") build, Sf e n.pins).</summary>
    public sealed class TownMapView : MonoBehaviour
    {
        [Tooltip("Os alfinetes, na ordem do HTML (Sf): casa, E01, E02, forn, E05.")]
        [SerializeField] private MapPin[] _pins = new MapPin[0];

        [Tooltip("A cabeça do alfinete da Glass Co. quando ela é a prioridade, aberta e fechada (HTML: refreshPins).")]
        [SerializeField] private Color _glassCoFirst = new Color32(0xd9, 0xa9, 0x3a, 255);
        [SerializeField] private Color _glassCoOpen = new Color32(0xc9, 0xa1, 0x4a, 255);
        [SerializeField] private Color _glassCoClosed = new Color32(0x4a, 0x46, 0x40, 255);

        public IReadOnlyList<MapPin> Pins => _pins;

        /// <summary>A cor da cabeça do alfinete da Glass Co.</summary>
        public Color GlassCoHead(bool first, bool open) => first ? _glassCoFirst : open ? _glassCoOpen : _glassCoClosed;

        /// <summary>O alfinete do destino <paramref name="id"/>, ou null.</summary>
        public MapPin Pin(string id)
        {
            foreach (var p in _pins)
                if (p != null && p.Id == id) return p;
            return null;
        }
    }
}
