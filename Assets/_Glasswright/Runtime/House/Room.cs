using System.Collections.Generic;
using Glasswright.Framework.Picking;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// Um cômodo da casa (loja, oficina, pátio): raiz do prefab <c>Room_*</c>. Guarda o id do HTML, o enquadramento da
    /// câmera (<c>home</c> do HTML: posição, alvo e fov) e as estações clicáveis. Tudo ligado no Inspector.
    /// </summary>
    public sealed class Room : MonoBehaviour
    {
        [Tooltip("Id do cômodo no HTML (frente, oficina, patio); ver RoomIds.")]
        [SerializeField] private string _id;

        [Tooltip("Pose da câmera do cômodo (HTML: home.pos olhando para home.tgt).")]
        [SerializeField] private Transform _cameraAnchor;

        [Tooltip("Campo de visão vertical da câmera, em graus (HTML: home.fov).")]
        [SerializeField, Range(10f, 90f)] private float _fieldOfView = 50f;

        [Tooltip("Estações do cômodo, na ordem do HTML (stations).")]
        [SerializeField] private Hotspot[] _hotspots = new Hotspot[0];

        [Tooltip("Id do HTML de cada estação, na ordem de Hotspots (ex.: cor, porta, mesa).")]
        [SerializeField] private string[] _stationIds = new string[0];

        [Tooltip("Altura fixa do marcador do próximo passo nas estações que a têm no HTML (markY); as outras usam o topo da caixa + 0,32 m.")]
        [SerializeField] private StationMarkHeight[] _markHeights = new StationMarkHeight[0];

        [Tooltip("Onde pisa quem aparece no cômodo: o Sr. Tobin no pátio, quem bate à porta na loja (F02; HTML: GWFIG.onde).")]
        [SerializeField] private Transform _visitorSpot;

        [Tooltip("A luz do cômodo por hora do dia (C04).")]
        [SerializeField] private RoomHourLighting _lighting;

        public string Id => _id;

        public RoomHourLighting Lighting => _lighting;

        public Transform CameraAnchor => _cameraAnchor;

        public Transform VisitorSpot => _visitorSpot;

        public float FieldOfView => _fieldOfView;

        public IReadOnlyList<Hotspot> Hotspots => _hotspots;

        public IReadOnlyList<string> StationIds => _stationIds;

        /// <summary>A estação do cômodo com o id do HTML, ou null.</summary>
        public Hotspot Station(string id)
        {
            for (var i = 0; i < _stationIds.Length && i < _hotspots.Length; i++)
                if (_stationIds[i] == id) return _hotspots[i];
            return null;
        }

        /// <summary>O id do HTML da estação, ou null se ela não for deste cômodo.</summary>
        public string StationId(Hotspot station)
        {
            for (var i = 0; i < _stationIds.Length && i < _hotspots.Length; i++)
                if (_hotspots[i] == station) return _stationIds[i];
            return null;
        }

        /// <summary>A altura fixa do marcador sobre a estação (HTML: markY), se ela tiver uma.</summary>
        public float? MarkHeight(string id)
        {
            foreach (var m in _markHeights)
                if (m.Id == id) return m.Height;
            return null;
        }
    }
}
