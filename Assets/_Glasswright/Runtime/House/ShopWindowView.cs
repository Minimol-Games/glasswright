using System.Collections.Generic;
using Glasswright.Core.House;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C01, C05 · o janelão da loja: a vidraça, os três vitrais pendurados, o miolo da rosácea, as seis miniaturas do
    /// peitoril, os feixes e o desenho que o sol projeta no chão, por hora do dia. HTML: ge.win, ge.paneMat, ge.panelMats,
    /// ge.sillMinis, ge.beams, ge.sun e o apply da loja.
    /// </summary>
    public sealed class ShopWindowView : MonoBehaviour
    {
        private const float Hidden = 0.004f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        private static readonly int ArtId = Shader.PropertyToID("_MainTex");
        private static readonly int FitId = Shader.PropertyToID("_Fit");
        private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");

        [Tooltip("A luz do cômodo, que diz a hora do dia e tem o sol.")]
        [SerializeField] private RoomHourLighting _lighting;

        [Tooltip("O vão, em metros, no espaço do cômodo (HTML: ge.win).")]
        [SerializeField] private Rect _opening = new Rect(-2.05f, 0.85f, 2.6f, 3f);

        [Tooltip("O z do plano do vão.")]
        [SerializeField] private float _wallZ = 4.4f;

        [Header("Vidro")]
        [SerializeField] private Renderer _pane;

        [Tooltip("A claridade da vidraça por hora, em cor linear (HTML: pane).")]
        [SerializeField] private Vector3[] _paneLight =
            { new Vector3(1.5f, 1.52f, 1.6f), new Vector3(1.7f, 1.42f, 1.1f), new Vector3(0.12f, 0.2f, 0.48f) };

        [Tooltip("Os vitrais pendurados e as miniaturas de fábrica.")]
        [SerializeField] private Renderer[] _panels = new Renderer[0];

        [Tooltip("A claridade dos vitrais por hora (HTML: panel).")]
        [SerializeField] private float[] _panelLight = { 1.25f, 1.3f, 0.34f };

        [Tooltip("O disco da rosácea, que não passa da cor dele (HTML: V.mats, jn(panel, 0,12, 1)).")]
        [SerializeField] private Renderer _rosette;

        [Tooltip("O vidro azul da rosácea, que não escurece abaixo de 0,8 (HTML: V.vidro).")]
        [SerializeField] private Renderer _rosetteGlass;

        [Tooltip("As miniaturas do peitoril, da esquerda para a direita (também em Panels).")]
        [SerializeField] private Renderer[] _minis = new Renderer[0];

        [Tooltip("O material da miniatura de um vitral entregue (Glasswright/House/SillMini).")]
        [SerializeField] private Material _deliveredMini;

        [Header("Sol")]
        [Tooltip("O desenho da janela que o sol projeta (HTML: M).")]
        [SerializeField] private Texture2D _sunArt;

        [Tooltip("O material que projeta a arte na direção do sol (Glasswright/House/SunCookie).")]
        [SerializeField] private Material _cookieMaterial;

        [SerializeField] private SunBeam[] _beams = new SunBeam[0];

        [Tooltip("A opacidade dos feixes por hora (HTML: beam).")]
        [SerializeField] private float[] _beamOpacity = { 0.07f, 0.085f, 0.012f };

        [Tooltip("O comprimento dos feixes, em metros (HTML: update(ge.sun.dir, 7.5)).")]
        [SerializeField] private float _beamLength = 7.5f;

        [Header("Azul da rosácea")]
        [Tooltip("O facho que sai do vidro azul da rosácea, igual em todas as horas (HTML: V.beam).")]
        [SerializeField] private SunBeam _blueBeam;

        [Tooltip("A opacidade dele, que respira 10% (HTML: 0,42 e sin(1,3 t)).")]
        [SerializeField] private float _blueBeamOpacity = 0.42f;

        [Tooltip("A poça azul onde ele toca o chão (HTML: V.poca).")]
        [SerializeField] private Transform _bluePool;

        [Tooltip("A luz azul meio metro acima da poça (HTML: V.L).")]
        [SerializeField] private Transform _blueLight;

        private readonly List<Mesh> _beamMeshes = new List<Mesh>();
        private Material[] _factoryMinis;
        private SunCookie _cookie;
        private MaterialPropertyBlock _props;
        private Mesh _blueMesh;
        private int _hour = -1;

        /// <summary>Movimento reduzido (A10): o facho azul não respira.</summary>
        public bool Still { get; set; }

        /// <summary>Onde o facho azul toca o chão, no espaço do cômodo.</summary>
        public Vector3 BluePool => _bluePool.localPosition;

        /// <summary>Quantas miniaturas mostram um vitral entregue.</summary>
        public int DeliveredCount { get; private set; }

        /// <summary>A claridade dos vitrais na hora mostrada.</summary>
        public float PanelLight => _panelLight[_hour < 0 ? 0 : _hour];

        public Light Sun => _lighting.Sun;

        /// <summary>
        /// Troca as primeiras miniaturas pelos vitrais entregues; as outras ficam com o losango de fábrica
        /// (HTML: ge.sillRefresh).
        /// </summary>
        public void ShowDelivered(IReadOnlyList<Texture> pictures)
        {
            _factoryMinis ??= System.Array.ConvertAll(_minis, m => m.sharedMaterial);
            _props ??= new MaterialPropertyBlock();
            DeliveredCount = Mathf.Min(pictures.Count, _minis.Length);
            for (var i = 0; i < _minis.Length; i++)
            {
                var delivered = i < DeliveredCount && pictures[i] != null;
                _minis[i].sharedMaterial = delivered ? _deliveredMini : _factoryMinis[i];
                _props.Clear();
                if (delivered)
                {
                    var fit = SillMini.Fit(pictures[i].width, pictures[i].height);
                    _props.SetTexture(ArtId, pictures[i]);
                    _props.SetVector(FitId, new Vector4((float)fit.x, (float)fit.y, 0, 0));
                }
                _minis[i].SetPropertyBlock(_props);
            }
            _hour = -1;
        }

        private void LateUpdate()
        {
            var hour = _lighting.Hour < 0 ? 0 : _lighting.Hour;
            if (hour != _hour) Apply(hour);
            var breath = Still ? 1 : 0.9f + 0.1f * Mathf.Sin(Time.unscaledTime * 1.3f);
            Light(_blueBeam, _blueBeamOpacity * breath);
        }

        private void OnDestroy()
        {
            _cookie?.Dispose();
            foreach (var mesh in _beamMeshes) Destroy(mesh);
            if (_blueMesh != null) Destroy(_blueMesh);
        }

        private void Apply(int hour)
        {
            _hour = hour;
            SetLight(_pane, _paneLight[hour]);
            var panel = _panelLight[hour];
            foreach (var p in _panels) SetLight(p, Vector3.one * panel);
            var dimmed = Mathf.Clamp(panel, 0.12f, 1);
            SetLight(_rosette, Vector3.one * dimmed);
            SetLight(_rosetteGlass, Vector3.one * Mathf.Max(dimmed, 0.8f));

            var sun = _lighting.Sun;
            sun.transform.localPosition = new Vector3(_opening.center.x, _opening.center.y, _wallZ);
            _cookie ??= new SunCookie(_cookieMaterial);
            _cookie.Project(sun, _sunArt, _opening.width, _opening.height);

            var toward = sun.transform.localRotation * Vector3.forward;
            var along = toward * _beamLength;
            for (var i = 0; i < _beams.Length; i++)
            {
                if (_beamMeshes.Count == i) _beamMeshes.Add(new Mesh { name = "SunBeam" });
                var b = _beams[i];
                SunBeamMesh.Build(_beamMeshes[i], b.Window, _wallZ - 0.05f, along);
                b.Filter.sharedMesh = _beamMeshes[i];
                b.Filter.GetComponent<Renderer>().enabled = _beamOpacity[hour] > Hidden;
                Light(b, _beamOpacity[hour]);
            }

            // HTML: GW94.sync, do vidro azul até o chão, sem passar de 8,5 m nem das paredes.
            var from = _blueBeam.Window.center;
            var length = Mathf.Min(8.5f, (from.y - 0.02f) / -toward.y);
            if (_blueMesh == null) _blueMesh = new Mesh { name = "BlueBeam" };
            SunBeamMesh.Build(_blueMesh, _blueBeam.Window, _wallZ - 0.06f, toward * length);
            _blueBeam.Filter.sharedMesh = _blueMesh;
            var foot = new Vector3(from.x, from.y, _wallZ - 0.06f) + toward * length;
            var x = Mathf.Clamp(foot.x, -3.4f, 3.4f);
            var z = Mathf.Max(foot.z, -5);
            _bluePool.localPosition = new Vector3(x, 0.012f, z);
            _blueLight.localPosition = new Vector3(x, 0.5f, z);
        }

        private void Light(SunBeam beam, float opacity)
        {
            _props.Clear();
            _props.SetColor(BaseColorId, beam.Color);
            _props.SetFloat(OpacityId, opacity * beam.Strength);
            beam.Filter.GetComponent<Renderer>().SetPropertyBlock(_props);
        }

        // A claridade passa de 1: vai como vetor, em cor linear, e a mesma vale para o losango e para o vitral entregue.
        private void SetLight(Renderer target, Vector3 light)
        {
            _props ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(_props);
            _props.SetVector(BaseColorId, new Vector4(light.x, light.y, light.z, 1));
            _props.SetFloat(BrightnessId, light.x);
            target.SetPropertyBlock(_props);
        }
    }
}
