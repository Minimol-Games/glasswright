using System.Collections.Generic;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D10 · desenha a mão do gesto por cima da mesa (HTML: H?.desenhar, depois da solda): a cada quadro pede a
    /// <see cref="Hand"/> as formas do canvas (o círculo do pano, a faixa do varrer, o pontilhado da solda, o arco e a
    /// seta do girar) e a pose da mão, e monta uma malha no mundo da mesa com dois submeshes: as formas, no material
    /// CanvasShapes, e a mão por cima, no material GuideHand (a textura da mão-guia na escala 1,05, sem sombra). O alvo
    /// do quadro vem de <see cref="Target"/>. A malha, os materiais e o renderer ficam no prefab; sem mão acesa, a malha
    /// fica vazia. Quem mexe na mão (o tempo, os gestos feitos) é o dono da mesa. O rótulo do girar (a pílula com
    /// "R · botão direito") fica para a interface da mesa (<see cref="LabelPose"/>).
    /// </summary>
    [DefaultExecutionOrder(115)]
    public sealed class TableGestureHandLayer : MonoBehaviour
    {
        // O modo da mão no GuideHand.shader.
        private const int ModeHand = 3;

        [SerializeField] private MeshFilter _filter;

        [Tooltip("O renderer da malha, com dois materiais: CanvasShapes (as formas) e GuideHand (a mão).")]
        [SerializeField] private MeshRenderer _renderer;

        [Tooltip("Movimento reduzido: a mão e as formas não passam de ,9 (HTML: R.movReduzido). Provisório até as " +
                 "opções (A10).")]
        [SerializeField] private bool _reducedMotion = true;

        private readonly CanvasShapeMesh _shapeMesh = new CanvasShapeMesh();
        private readonly List<CanvasShape> _shapes = new List<CanvasShape>();
        private readonly List<double2> _points = new List<double2>();
        private readonly List<int> _shapeIndices = new List<int>();
        private readonly List<int> _handIndices = new List<int>();
        private MaterialPropertyBlock _props;
        private Mesh _mesh;

        private static readonly int HandFillId = Shader.PropertyToID("_HandFill");
        private static readonly int HandStrokeId = Shader.PropertyToID("_HandStroke");
        private static readonly int HandShadowId = Shader.PropertyToID("_HandShadow");

        /// <summary>A mão do gesto que a camada desenha; null apaga.</summary>
        public TableGestureHand Hand { get; set; }

        /// <summary>O alvo da mão neste quadro (a peça ou o caminho), lido pela camada a cada quadro.</summary>
        public System.Func<GestureTarget> Target { get; set; }

        public bool ReducedMotion
        {
            get => _reducedMotion;
            set => _reducedMotion = value;
        }

        /// <summary>As formas do último quadro.</summary>
        public IReadOnlyList<CanvasShape> Shapes => _shapes;

        /// <summary>A pose do último quadro (a mão e o rótulo do girar).</summary>
        public GestureHandPose LabelPose { get; private set; }

        /// <summary>Os índices da mão no último quadro (seis com a mão à vista).</summary>
        public int HandIndexCount => _handIndices.Count;

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }

        private void LateUpdate() => Rebuild();

        private void Rebuild()
        {
            if (_filter == null) return;
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "GestureHand" };
                _mesh.MarkDynamic();
                _filter.sharedMesh = _mesh;
            }
            _shapeMesh.Clear();
            _shapeIndices.Clear();
            _handIndices.Clear();
            _shapes.Clear();
            _points.Clear();
            _shapeMesh.Indices = _shapeIndices;
            var pose = Hand != null && Target != null
                ? Hand.Draw(_reducedMotion, Target(), _shapes, _points)
                : default;
            LabelPose = pose;
            foreach (var s in _shapes) _shapeMesh.Add(s, _points);
            if (pose.Hand) AddHand(pose);
            _mesh.Clear();
            _mesh.SetVertices(_shapeMesh.Positions);
            for (var i = 0; i < _shapeMesh.Uv.Length; i++) _mesh.SetUVs(i, _shapeMesh.Uv[i]);
            _mesh.subMeshCount = 2;
            _mesh.SetIndices(_shapeIndices, MeshTopology.Triangles, 0, false);
            _mesh.SetIndices(_handIndices, MeshTopology.Triangles, 1, false);
            // A malha cobre a mesa inteira; sem recorte pela câmera.
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(1e5f, 1e5f, 10));
        }

        // HTML: _mao(…, s = true): translate(x − 18, y − 8), scale(1,05), preenche com rgba(255,248,236,.92) e traça, sem
        // sombra. A textura é a da mão-guia, feita na escala 1,15: o quad encolhe na razão.
        private void AddHand(GestureHandPose pose)
        {
            if (_renderer != null)
            {
                _props ??= new MaterialPropertyBlock();
                _props.SetVector(HandFillId, CanvasShapeMesh.Color(TableGestureHand.HandFill));
                _props.SetVector(HandStrokeId, CanvasShapeMesh.Color(TableGuideHand.HandStroke));
                _props.SetVector(HandShadowId, Vector4.zero);
                _renderer.SetPropertyBlock(_props, 1);
            }
            var k = TableGestureHand.HandScale / TableGuideHand.HandScale;
            var box = TableGuideHand.HandArt;
            var min = pose.Origin + box.xy * k;
            var size = box.zw * k;
            var start = _shapeMesh.Positions.Count;
            var draw = new Vector4(ModeHand, (float)pose.Alpha, 0, 0);
            for (var j = 0; j < 4; j++)
            {
                var f = new double2(j == 1 || j == 2 ? 1 : 0, j >= 2 ? 1 : 0);
                var p = min + f * size;
                _shapeMesh.Positions.Add(new Vector3((float)p.x, (float)-p.y, 0));
                // GuideHand lê a textura em uv0 (de cima para baixo) e o modo e o alfa em uv1.
                _shapeMesh.Uv[0].Add(new Vector4((float)f.x, (float)(1 - f.y), 0, 0));
                _shapeMesh.Uv[1].Add(draw);
                for (var i = 2; i < _shapeMesh.Uv.Length; i++) _shapeMesh.Uv[i].Add(Vector4.zero);
            }
            _handIndices.Add(start);
            _handIndices.Add(start + 2);
            _handIndices.Add(start + 1);
            _handIndices.Add(start);
            _handIndices.Add(start + 3);
            _handIndices.Add(start + 2);
        }
    }
}
