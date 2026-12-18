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

        [Tooltip("A luz do cômodo por hora do dia (C04).")]
        [SerializeField] private RoomHourLighting _lighting;

        public string Id => _id;

        public RoomHourLighting Lighting => _lighting;

        public Transform CameraAnchor => _cameraAnchor;

        public float FieldOfView => _fieldOfView;

        public IReadOnlyList<Hotspot> Hotspots => _hotspots;
    }
}
