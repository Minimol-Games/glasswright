using System.Collections.Generic;
using Glasswright.Bench.Rendering;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D06 · desenha a solda por cima da mesa: a cada quadro pega as formas do <see cref="SolderArt"/> (o pó, as marcas,
    /// as gotas, a base, o ferro e o vapor, o medidor e o brilho do ferro) e monta uma malha com um quad por forma, no
    /// mundo da mesa (px, y para cima). O shader CanvasShapes desenha cada quad como o canvas: arco, elipse, segmento,
    /// retângulo de cantos redondos ou triângulo, preenchido ou traçado, com a cor ou o gradiente radial, o globalAlpha
    /// e a mistura (lighter soma). A rede acesa do fim (<see cref="CanvasShapeKind.NetworkLight"/>) é um quad à parte, no
    /// submesh do meio, com o material da rede (screen, a textura de <see cref="SetNetwork"/>); as formas antes dela vão
    /// no primeiro submesh e as depois, no último. A malha, os materiais e o renderer ficam no prefab; sem solda, a malha
    /// fica vazia. Depois da superfície (<see cref="TableSurface"/>) em cada quadro. Os rótulos de texto do mesmo
    /// quadro ficam para a interface (<see cref="ISolderOverlay"/>), que os põe na tela pela câmera da mesa.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public sealed class TableSolderLayer : MonoBehaviour, ISolderOverlay
    {
        [SerializeField] private MeshFilter _filter;

        [Tooltip("O renderer da malha, com três materiais: as formas, a rede acesa (screen) e as formas de novo.")]
        [SerializeField] private MeshRenderer _renderer;

        [Tooltip("A câmera da mesa, para levar os rótulos da mesa à janela.")]
        [SerializeField] private TableCameraRig _rig;

        [Tooltip("Movimento reduzido: sem o pulso da junta mais perto e sem o estalo da gota (HTML: R.movReduzido). " +
                 "Provisório até as opções (A10).")]
        [SerializeField] private bool _reducedMotion = true;

        private readonly List<CanvasShape> _shapes = new List<CanvasShape>();
        private readonly List<double2> _points = new List<double2>();
        private readonly List<SolderLabel> _labels = new List<SolderLabel>();
        private readonly CanvasShapeMesh _shapeMesh = new CanvasShapeMesh();
        private readonly List<int> _before = new List<int>();
        private readonly List<int> _network = new List<int>();
        private readonly List<int> _after = new List<int>();
        private MaterialPropertyBlock _props;
        private Texture _networkTexture;
        private double _networkQuality = 1;
        private Mesh _mesh;
        private TableSolder _solder;

        private static readonly int NetworkTexId = Shader.PropertyToID("_NetworkTex");
        private static readonly int NetworkRectId = Shader.PropertyToID("_NetworkRect");

        /// <summary>A solda que a camada desenha; null apaga.</summary>
        public TableSolder Solder
        {
            get => _solder;
            set
            {
                _solder = value;
                Rebuild();
            }
        }

        public bool ReducedMotion
        {
            get => _reducedMotion;
            set => _reducedMotion = value;
        }

        /// <summary>H · sem vapor nem brilhos (HTML: R.baixoConsumo).</summary>
        public bool LowPower { get; set; }

        /// <summary>
        /// O canvas da rede (<see cref="WindowArtRenderer.RenderSolderNetwork"/>) feito na qualidade
        /// <paramref name="quality"/>; null enquanto não há rede. Quem passa continua dono da textura.
        /// </summary>
        public void SetNetwork(Texture texture, double quality)
        {
            _networkTexture = texture;
            _networkQuality = quality;
        }

        /// <summary>A textura da rede em uso; null sem rede.</summary>
        public Texture NetworkTexture => _networkTexture;

        /// <summary>Os índices da rede acesa no último quadro (seis por quadro, ou nenhum).</summary>
        public int NetworkIndexCount => _network.Count;

        /// <inheritdoc />
        public IReadOnlyList<SolderLabel> Labels => _labels;

        /// <inheritdoc />
        public Vector2 TableToScreenPixel(double2 table) =>
            _rig != null ? LogicalToScreenPixel(_rig.Model.WorldToScreen(table)) : Vector2.zero;

        /// <inheritdoc />
        public Vector2 LogicalToScreenPixel(double2 logical)
        {
            if (_rig == null) return Vector2.zero;
            var p = _rig.Viewport.ToPixel(logical);
            return new Vector2((float)p.x, (float)p.y);
        }

        /// <summary>As formas do último quadro desenhado.</summary>
        public IReadOnlyList<CanvasShape> Shapes => _shapes;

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
                _mesh = new Mesh { name = "SolderShapes" };
                _mesh.MarkDynamic();
                _filter.sharedMesh = _mesh;
            }
            _shapeMesh.Clear();
            _before.Clear();
            _network.Clear();
            _after.Clear();
            _shapeMesh.Indices = _before;
            if (_solder != null) SolderArt.Draw(_solder, _reducedMotion, _shapes, _points, _labels, LowPower);
            else
            {
                _shapes.Clear();
                _labels.Clear();
            }
            foreach (var s in _shapes) Add(s);
            _mesh.Clear();
            _mesh.SetVertices(_shapeMesh.Positions);
            for (var i = 0; i < _shapeMesh.Uv.Length; i++) _mesh.SetUVs(i, _shapeMesh.Uv[i]);
            _mesh.subMeshCount = 3;
            _mesh.SetIndices(_before, MeshTopology.Triangles, 0, false);
            _mesh.SetIndices(_network, MeshTopology.Triangles, 1, false);
            _mesh.SetIndices(_after, MeshTopology.Triangles, 2, false);
            if (_renderer != null && _networkTexture != null)
            {
                _props ??= new MaterialPropertyBlock();
                var rect = SolderNetwork.Rect(_networkQuality);
                _props.SetTexture(NetworkTexId, _networkTexture);
                _props.SetVector(NetworkRectId, new Vector4((float)rect.x, (float)rect.y, (float)rect.z, (float)rect.w));
                _renderer.SetPropertyBlock(_props, 1);
            }
            // A malha cobre a mesa inteira; sem recorte pela câmera.
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(1e5f, 1e5f, 10));
        }

        // A rede acesa é um quad à parte, no submesh do meio; as formas seguintes vão para o último.
        private void Add(CanvasShape s)
        {
            if (_shapeMesh.Add(s, _points)) return;
            // Sem a textura não há o que pintar; as formas seguintes vão depois da rede mesmo assim.
            if (_networkTexture != null) NetworkQuad(s);
            _shapeMesh.Indices = _after;
        }

        // O retângulo do canvas da rede, com a posição na mesa em uv0 e o círculo da luz e o alfa em uv1.
        private void NetworkQuad(CanvasShape s)
        {
            var rect = SolderNetwork.Rect(_networkQuality);
            var light = new Vector4((float)s.Center.x, (float)s.Center.y, (float)s.Radii.x, (float)s.Alpha);
            var first = _shapeMesh.Positions.Count;
            for (var k = 0; k < 4; k++)
            {
                var corner = new double2(rect.x + (k == 1 || k == 2 ? rect.z : 0), rect.y + (k >= 2 ? rect.w : 0));
                _shapeMesh.Positions.Add(new Vector3((float)corner.x, (float)-corner.y, 0));
                _shapeMesh.Uv[0].Add(new Vector4((float)corner.x, (float)corner.y, 0, 0));
                _shapeMesh.Uv[1].Add(light);
                for (var i = 2; i < _shapeMesh.Uv.Length; i++) _shapeMesh.Uv[i].Add(Vector4.zero);
            }
            _network.Add(first);
            _network.Add(first + 2);
            _network.Add(first + 1);
            _network.Add(first);
            _network.Add(first + 3);
            _network.Add(first + 2);
        }
    }
}
