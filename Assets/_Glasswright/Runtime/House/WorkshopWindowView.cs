using Glasswright.Core.House;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C02, C05 · a janela da oficina: a rua atrás da vidraça e da porta do pátio, a amostra da Ada, o feixe e o desenho
    /// que o sol projeta no chão, por hora do dia. HTML: me.win, me.paneMat, r.outMat, r.doneMat, me.beam, me.sun e me.apply.
    /// </summary>
    public sealed class WorkshopWindowView : MonoBehaviour
    {
        private const float Hidden = 0.004f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

        [Tooltip("A luz do cômodo, que diz a hora do dia e tem o sol.")]
        [SerializeField] private RoomHourLighting _lighting;

        [Tooltip("O vão, em metros, no espaço do cômodo (HTML: me.win).")]
        [SerializeField] private Rect _opening = new Rect(-2.6f, 0.9f, 3.4f, 3.6f);

        [Tooltip("O z do plano do vão.")]
        [SerializeField] private float _wallZ = 4.5f;

        [Header("Claridade por hora, em cor linear")]
        [Tooltip("A rua atrás da vidraça.")]
        [SerializeField] private Renderer _pane;

        [Tooltip("HTML: pane vezes 0,7.")]
        [SerializeField] private Vector3[] _paneLight =
            { new Vector3(1.015f, 1.05f, 1.12f), new Vector3(1.12f, 1.05f, 0.938f), new Vector3(0.091f, 0.14f, 0.322f) };

        [Tooltip("O céu atrás da porta do pátio.")]
        [SerializeField] private Renderer _outside;

        [Tooltip("HTML: out.")]
        [SerializeField] private Vector3[] _outsideLight =
            { new Vector3(1.3f, 1.32f, 1.36f), new Vector3(1.4f, 1.32f, 1.2f), new Vector3(0.06f, 0.09f, 0.2f) };

        [Tooltip("O vitral de amostra encostado na parede.")]
        [SerializeField] private Renderer _sample;

        [Tooltip("HTML: 0,12 + glass vezes 0,14.")]
        [SerializeField] private float[] _sampleLight = { 0.302f, 0.309f, 0.1788f };

        [Header("Sol")]
        [Tooltip("O desenho da janela que o sol projeta, com a sombra das travessas.")]
        [SerializeField] private Texture2D _sunArt;

        [Tooltip("O material que projeta a arte na direção do sol (Glasswright/House/SunCookie).")]
        [SerializeField] private Material _cookieMaterial;

        [SerializeField] private SunBeam _beam;

        [Tooltip("A opacidade do feixe por hora (HTML: beam; os 0,4 ficam na força do feixe).")]
        [SerializeField] private float[] _beamOpacity = { 0.05f, 0.06f, 0.012f };

        [Tooltip("O comprimento do feixe, em metros (HTML: update(me.sun.dir, 6)).")]
        [SerializeField] private float _beamLength = 6f;

        private SunCookie _cookie;
        private MaterialPropertyBlock _props;
        private Mesh _beamMesh;
        private int _hour = -1;

        public Light Sun => _lighting.Sun;

        private void LateUpdate()
        {
            var hour = _lighting.Hour < 0 ? HouseHour.Morning : _lighting.Hour;
            if (hour != _hour) Apply(hour);
        }

        private void OnDestroy()
        {
            _cookie?.Dispose();
            if (_beamMesh != null) Destroy(_beamMesh);
        }

        private void Apply(int hour)
        {
            _hour = hour;
            SetLight(_pane, _paneLight[hour]);
            SetLight(_outside, _outsideLight[hour]);
            SetLight(_sample, Vector3.one * _sampleLight[hour]);

            var sun = _lighting.Sun;
            sun.transform.localPosition = new Vector3(_opening.center.x, _opening.center.y, _wallZ);
            _cookie ??= new SunCookie(_cookieMaterial);
            _cookie.Project(sun, _sunArt, _opening.width, _opening.height);

            if (_beamMesh == null) _beamMesh = new Mesh { name = "SunBeam" };
            SunBeamMesh.Build(_beamMesh, _beam.Window, _wallZ - 0.05f,
                sun.transform.localRotation * Vector3.forward * _beamLength);
            _beam.Filter.sharedMesh = _beamMesh;
            var target = _beam.Filter.GetComponent<Renderer>();
            target.enabled = _beamOpacity[hour] > Hidden;
            _props.Clear();
            _props.SetColor(BaseColorId, _beam.Color);
            _props.SetFloat(OpacityId, _beamOpacity[hour] * _beam.Strength);
            target.SetPropertyBlock(_props);
        }

        // A claridade passa de 1: vai como vetor, em cor linear.
        private void SetLight(Renderer target, Vector3 light)
        {
            _props ??= new MaterialPropertyBlock();
            _props.Clear();
            _props.SetVector(BaseColorId, new Vector4(light.x, light.y, light.z, 1));
            target.SetPropertyBlock(_props);
        }
    }
}
