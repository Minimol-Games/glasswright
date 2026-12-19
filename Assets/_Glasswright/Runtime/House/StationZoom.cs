using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// Estação que se olha de perto (HTML: kind "zoom"): ativá-la leva a câmera ao enquadramento dela e Esc (B) volta ao
    /// do cômodo (Pf / em). O enquadramento é o n.cam do HTML (pos, tgt, fov), espelhado em z como o resto da casa; no
    /// HTML a câmera vai em 0,6 s, aqui por corte (decisão 6).
    /// </summary>
    public sealed class StationZoom : MonoBehaviour
    {
        [Tooltip("Onde a câmera fica e para onde olha ao chegar perto (HTML: cam.pos e cam.tgt).")]
        [SerializeField] private Transform _view;

        [Tooltip("Campo de visão vertical de perto, em graus (HTML: cam.fov).")]
        [SerializeField] private float _fieldOfView = 30f;

        public Transform View => _view;

        public float FieldOfView => _fieldOfView;
    }
}
