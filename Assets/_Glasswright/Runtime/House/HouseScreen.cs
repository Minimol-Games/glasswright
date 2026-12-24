using System.Collections.Generic;
using Glasswright.Framework.Picking;
using UnityEngine;
using UnityEngine.Rendering;

namespace Glasswright.House
{
    /// <summary>
    /// Uma tela 3D da casa (correspondência, mapa…): um cenário próprio com câmera própria (ortográfica vista de cima,
    /// ou em perspectiva, como a visita) e luz própria, mostrado no lugar do cômodo. HTML: ln(id, { camDef: { ortho, pos, tgt, up }, build }).
    /// </summary>
    public sealed class HouseScreen : MonoBehaviour
    {
        [Tooltip("Id da tela, o mesmo do HTML (correio…).")]
        [SerializeField] private string _id;

        [Tooltip("Pose da câmera (HTML: camDef.pos olhando para camDef.tgt, com camDef.up).")]
        [SerializeField] private Transform _cameraAnchor;

        [Tooltip("Metade da altura vista, em metros (HTML: camDef.ortho / 2).")]
        [SerializeField] private float _orthographicSize = 0.525f;

        [Tooltip("Campo de visão vertical da câmera em perspectiva; 0 é a câmera ortográfica (HTML: camDef.fov, como a visita).")]
        [SerializeField] private float _fieldOfView;

        [Tooltip("Luz hemisférica da tela: cor do céu × intensidade (HTML: HemisphereLight).")]
        [SerializeField] private Color _ambientSky = Color.white;

        [Tooltip("Luz hemisférica da tela: cor do chão × intensidade.")]
        [SerializeField] private Color _ambientGround = Color.gray;

        [Tooltip("O que se clica na tela (a carta no centro, o papel aberto…).")]
        [SerializeField] private Hotspot[] _hotspots = new Hotspot[0];

        [Tooltip("A luz da tela nas três horas do dia, se ela muda com a hora (HTML: n.applyHour); vazia usa o ambiente acima.")]
        [SerializeField] private RoomHourLighting _lighting;

        public string Id => _id;

        public RoomHourLighting Lighting => _lighting;

        public IReadOnlyList<Hotspot> Hotspots => _hotspots;

        public Transform CameraAnchor => _cameraAnchor != null ? _cameraAnchor : transform;

        public float OrthographicSize => _orthographicSize;

        /// <summary>Campo de visão da câmera em perspectiva; 0 quando a tela é vista de cima, ortográfica.</summary>
        public float FieldOfView => _fieldOfView;

        /// <summary>Põe a luz ambiente da tela (trilight, como os cômodos), mais fraca ou mais forte que a dela.</summary>
        public void ApplyAmbient(float strength = 1)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = _ambientSky * strength;
            RenderSettings.ambientGroundColor = _ambientGround * strength;
            RenderSettings.ambientEquatorColor = Color.Lerp(_ambientSky, _ambientGround, 0.5f) * strength;
        }
    }
}
