using Glasswright.Core.House;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C05 · a poeira suspensa na luz da janela. A origem fica no centro do vão, com x e y no plano dele; os grãos seguem o
    /// sol do cômodo ou, sem ele, o +z local. HTML: ge.dust, me.dust, H.dust (bh) e xf.
    /// </summary>
    public sealed class SunDust : MonoBehaviour
    {
        private const float Hidden = 0.004f;

        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        private static readonly int SizeId = Shader.PropertyToID("_Size");

        [SerializeField] private MeshFilter _filter;
        [SerializeField] private Renderer _renderer;

        [Tooltip("A luz do lugar, que diz a hora do dia.")]
        [SerializeField] private RoomHourLighting _lighting;

        [Tooltip("Os grãos seguem a direção do sol do lugar; desligado, seguem o +z local.")]
        [SerializeField] private bool _followsTheSun = true;

        [Tooltip("Quantos grãos.")]
        [SerializeField] private int _count = 300;

        [Tooltip("De onde eles saem, em metros (HTML: 0,9 da largura e 0,92 da altura do vão).")]
        [SerializeField] private Vector2 _area = new Vector2(2.34f, 2.76f);

        [Tooltip("O caminho até recomeçar, em metros.")]
        [SerializeField] private float _length = 8;

        [Tooltip("O avanço, em metros por segundo.")]
        [SerializeField] private float _speed = 0.05f;

        [Tooltip("O balanço em x e em y, em metros.")]
        [SerializeField] private Vector2 _sway = new Vector2(0.06f, 0.05f);

        [Tooltip("O y local do chão; nenhum grão desce dali (HTML: 0,03).")]
        [SerializeField] private float _floor = -100;

        [Tooltip("O tamanho do grão (HTML: size do PointsMaterial, que não muda com a lente).")]
        [SerializeField] private float _size = 0.035f;

        [Tooltip("A opacidade de manhã, à tarde e à noite.")]
        [SerializeField] private float[] _opacity = { 0.42f, 0.51f, 0.07f };

        private DustMotes _motes;
        private Mesh _mesh;
        private Vector3[] _vertices;
        private MaterialPropertyBlock _props;
        private double _seconds;

        /// <summary>Movimento reduzido (A10): os grãos ficam parados no ar.</summary>
        public bool Still { get; set; }

        /// <summary>A opacidade na hora mostrada.</summary>
        public float Opacity => _opacity[_lighting.Hour < 0 ? 0 : _lighting.Hour];

        /// <summary>A malha com os grãos, quatro vértices em cada um.</summary>
        public Mesh Mesh => _mesh;

        /// <summary>Ajusta a poeira a outro vão: o centro no espaço do pai, o tamanho e a altura do centro ao chão.</summary>
        public void Fit(Vector3 center, float width, float height, float floor)
        {
            transform.localPosition = center;
            _area = new Vector2(width * 0.9f, height * 0.92f);
            _floor = floor;
            Build();
        }

        private void OnEnable()
        {
            if (_mesh == null) Build();
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }

        private void LateUpdate()
        {
            var opacity = Opacity;
            _renderer.enabled = opacity > Hidden;
            if (!_renderer.enabled) return;
            _props ??= new MaterialPropertyBlock();
            _props.SetFloat(OpacityId, opacity);
            _props.SetFloat(SizeId, _size);
            _renderer.SetPropertyBlock(_props);
            if (!Still) _seconds += Time.unscaledDeltaTime;
            Place();
        }

        private void Build()
        {
            _motes = new DustMotes(_count, new double2(_area.x, _area.y), _length, _speed, new double2(_sway.x, _sway.y), _floor,
                (uint)_count);
            if (_mesh == null) _mesh = new Mesh { name = "SunDust" };
            _mesh.Clear();
            _mesh.MarkDynamic();
            _vertices = new Vector3[_count * 4];
            var corners = new Vector2[_count * 4];
            var triangles = new int[_count * 6];
            for (var i = 0; i < _count; i++)
            {
                var v = i * 4;
                corners[v] = new Vector2(-1, -1);
                corners[v + 1] = new Vector2(1, -1);
                corners[v + 2] = new Vector2(1, 1);
                corners[v + 3] = new Vector2(-1, 1);
                var t = i * 6;
                triangles[t] = triangles[t + 3] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
            _mesh.vertices = _vertices;
            _mesh.uv = corners;
            _mesh.triangles = triangles;
            // HTML: frustumCulled = false.
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (_length + _area.x + _area.y) * 2);
            _filter.sharedMesh = _mesh;
            Place();
        }

        private void Place()
        {
            var light = _followsTheSun && _lighting.Sun != null
                ? transform.InverseTransformDirection(_lighting.Sun.transform.forward)
                : Vector3.forward;
            var direction = new double3(light.x, light.y, light.z);
            for (var i = 0; i < _motes.Count; i++)
            {
                var p = _motes.At(i, direction, _seconds);
                var at = new Vector3((float)p.x, (float)p.y, (float)p.z);
                for (var k = 0; k < 4; k++) _vertices[i * 4 + k] = at;
            }
            _mesh.SetVertices(_vertices, 0, _vertices.Length,
                UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices);
        }
    }
}
