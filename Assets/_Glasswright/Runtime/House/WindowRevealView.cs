using Glasswright.Core.House;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C05, C10 · a janela acesa: o sol que projeta o desenho do vitral no chão, o halo em volta do vão, o feixe, o fundo
    /// claro atrás do vidro e o rebote no cômodo, por hora do dia. HTML: Wo() com H.reveal = 1, H.sun (na), H.haloMat,
    /// H.beam (Fo), H.backdrop e H.bounce.
    /// </summary>
    public sealed class WindowRevealView : MonoBehaviour
    {
        // HTML: H.beam.userData.update(H.sun.dir, 5.5).
        private const float BeamLength = 5.5f;

        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Ligado só com a janela descoberta.")]
        [SerializeField] private GameObject _root;

        [Tooltip("O sol, o rebote e o ambiente do cômodo nas três horas (HTML: O_).")]
        [SerializeField] private RoomHourLighting _lighting;

        [Tooltip("O material que projeta a arte na direção do sol (Glasswright/House/SunCookie).")]
        [SerializeField] private Material _cookieMaterial;

        [Tooltip("O halo, um quad de 1 × 1 m (HTML: H.haloMat).")]
        [SerializeField] private Renderer _halo;

        [Tooltip("O feixe; a malha é feita da janela até 5,5 m na direção do sol (HTML: H.beam).")]
        [SerializeField] private MeshFilter _beam;

        [Tooltip("A poeira na luz, do tamanho do vão (HTML: H.dust).")]
        [SerializeField] private SunDust _dust;

        [Tooltip("O fundo claro atrás do vidro, um quad de 1 × 1 m (HTML: H.backdrop).")]
        [SerializeField] private Renderer _backdrop;

        [Tooltip("A claridade que passa pelo vidro, por hora (HTML: pane).")]
        [SerializeField] private float[] _pane = { 1.3f, 1.3f, 0.22f };

        [Tooltip("A opacidade do halo, por hora (HTML: 0,7 e 0,25 à noite).")]
        [SerializeField] private float[] _haloOpacity = { 0.7f, 0.7f, 0.25f };

        [Tooltip("A opacidade do feixe, por hora (HTML: 0,04 e 0 à noite; metade aqui, onde a soma aparece mais).")]
        [SerializeField] private float[] _beamOpacity = { 0.02f, 0.02f, 0f };

        [Tooltip("O fogo do cômodo por hora, em relação ao da visita (HTML: oven 0,5, 0,6 e 5, sobre 0,6).")]
        [SerializeField] private float[] _fire = { 0.83f, 1f, 4f };

        [Tooltip("O z local da face da parede.")]
        [SerializeField] private float _wallZ = 3;

        private SunCookie _cookie;
        private Mesh _beamMesh;
        private MaterialPropertyBlock _props;

        public bool Shown => _root.activeSelf;

        public Light Sun => _lighting.Sun;

        /// <summary>Quanto o vidro brilha na hora mostrada.</summary>
        public float PaneBrightness => _pane[_lighting.Hour < 0 ? 0 : _lighting.Hour];

        /// <summary>Quanto o fogo do cômodo brilha na hora mostrada, em relação ao da visita.</summary>
        public float FireBrightness => _fire[_lighting.Hour < 0 ? 0 : _lighting.Hour];

        /// <summary>Acende a janela na hora do dia, com a arte projetada pelo sol.</summary>
        public void Show(InstallLayout layout, Texture art, int hour)
        {
            _root.SetActive(true);
            _lighting.Apply(hour);
            _lighting.ApplyAmbient();
            hour = _lighting.Hour;
            var center = Local(new double3(layout.Center, 0));
            var width = (float)layout.Width;
            var height = (float)layout.Height;

            var sun = _lighting.Sun.transform;
            sun.localPosition = center;
            _cookie ??= new SunCookie(_cookieMaterial);
            _cookie.Project(_lighting.Sun, art, width, height);

            var pane = _pane[hour];
            _backdrop.transform.localPosition = Local(new double3(layout.Center, -0.32));
            _backdrop.transform.localScale = new Vector3(width + 0.4f, height + 0.4f, 1);
            SetProperty(_backdrop, p => p.SetVector(BaseColorId, new Vector4(pane * 1.2f, pane * 1.2f, pane * 1.25f, 1)));

            var size = Mathf.Max(width, height) * 2.1f;
            _halo.transform.localPosition = Local(new double3(layout.Center.x, layout.Center.y + layout.Height * 0.02, 0.1));
            _halo.transform.localScale = new Vector3(size, size, 1);
            SetProperty(_halo, p => p.SetFloat(OpacityId, _haloOpacity[hour]));

            var beam = _beam.GetComponent<Renderer>();
            beam.enabled = _beamOpacity[hour] > 0.003f;
            SetProperty(beam, p => p.SetFloat(OpacityId, _beamOpacity[hour]));
            BuildBeam(layout, sun.localRotation * Vector3.forward * BeamLength);

            // HTML: bh(220, r, 6), que sai de 0 a 0,92 da altura do vão e não passa de 0,03 do chão.
            var middle = layout.Center.y - layout.Height * 0.04;
            _dust.Fit(Local(new double3(layout.Center.x, middle, 0)), width, height, (float)(0.03 - middle));
        }

        public void Hide()
        {
            _root.SetActive(false);
            _cookie?.Release();
        }

        private void OnDestroy()
        {
            _cookie?.Dispose();
            if (_beamMesh != null) Destroy(_beamMesh);
        }

        // HTML: Fo, a caixa sem tampas da janela (até 0,8 da altura) ao longo do sol.
        private void BuildBeam(InstallLayout layout, Vector3 along)
        {
            if (_beamMesh == null) _beamMesh = new Mesh { name = "SunBeam" };
            var corner = Local(new double3(layout.Center.x - layout.Width / 2, layout.Center.y - layout.Height / 2, 0.05));
            SunBeamMesh.Build(_beamMesh, new Rect(corner.x, corner.y, (float)layout.Width, (float)(layout.Height * 0.8)),
                corner.z, along);
            _beam.sharedMesh = _beamMesh;
        }

        private void SetProperty(Renderer target, System.Action<MaterialPropertyBlock> set)
        {
            _props ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(_props);
            set(_props);
            target.SetPropertyBlock(_props);
        }

        private Vector3 Local(double3 p) => new Vector3((float)p.x, (float)p.y, _wallZ - (float)p.z);
    }
}
