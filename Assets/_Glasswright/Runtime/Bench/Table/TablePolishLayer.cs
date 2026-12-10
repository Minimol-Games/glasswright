using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Geometry;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D07 · desenha o pó de giz do polimento por cima da mesa e da solda (HTML: o canvas .ftq-giz do ftq_polir). As três
    /// camadas do <see cref="PolishDust"/> vão para uma textura do tamanho do vitral no tabuleiro (r, g, b = o alfa de
    /// cada camada, esticadas do raster a ,4 com bilinear, como o drawImage "high" do comp), e cada passada do pano apaga
    /// as estampas nela com o gradiente radial do HTML (shader PolishErase, o destination-out da estampa). A malha é a
    /// silhueta do vitral no tabuleiro (o clip do canvas), com o shader PolishDust, que compõe as camadas com a cor do
    /// pó; no fim, o pó esmaece pela curva do Inspector durante o <see cref="TablePolish.FadeTime"/>. A malha, os
    /// materiais e o renderer ficam no prefab; as texturas e a malha nascem com o polimento.
    /// </summary>
    [DefaultExecutionOrder(120)]
    public sealed class TablePolishLayer : MonoBehaviour, IPolishOverlay
    {
        [SerializeField] private MeshFilter _filter;

        [Tooltip("O renderer da silhueta, com o material do pó (shader PolishDust).")]
        [SerializeField] private MeshRenderer _renderer;

        [Tooltip("A câmera da mesa, para a interface saber onde está o pó na janela.")]
        [SerializeField] private TableCameraRig _rig;

        [Tooltip("O material que apaga as estampas do pano nas camadas (shader PolishErase).")]
        [SerializeField] private Material _eraseMaterial;

        [Tooltip("A opacidade do pó pelo tempo do esmaecer, de 0 a 1 (HTML: transition opacity .35s ease).")]
        [SerializeField] private AnimationCurve _fade = new AnimationCurve(
            new Keyframe(0, 1, 0, -1.6f), new Keyframe(.5f, .2f, -.9f, -.9f), new Keyframe(1, 0, -.1f, 0));

        private readonly List<Vector3> _stampPositions = new List<Vector3>();
        private readonly List<Vector2> _stampBoard = new List<Vector2>();
        private readonly List<Vector3> _stampCenters = new List<Vector3>();
        private readonly List<int> _stampIndices = new List<int>();
        private TablePolish _polish;
        private double2 _origin;
        private PolishDust _dust;
        private Mesh _silhouette;
        private Mesh _stamps;
        private Texture2D _color;
        private Texture2D _layersSource;
        private RenderTexture _layers;
        private CommandBuffer _commands;
        private MaterialPropertyBlock _props;
        private int _stampCount;

        private static readonly int ColorTexId = Shader.PropertyToID("_ColorTex");
        private static readonly int LayersTexId = Shader.PropertyToID("_LayersTex");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        private static readonly int LayerEraseId = Shader.PropertyToID("_LayerErase");

        /// <summary>O polimento desenhado, ou null.</summary>
        public TablePolish Polish => _polish;

        /// <inheritdoc />
        public TablePolish LastPolish { get; private set; }

        /// <inheritdoc />
        public bool IsOverDust(Vector2 screenPixel)
        {
            if (_polish == null || _rig == null) return false;
            var p = new double2(screenPixel.x, screenPixel.y);
            if (!_rig.Viewport.Contains(p)) return false;
            var local = _rig.Model.ScreenToWorld(_rig.ToLogical(screenPixel)) - _origin;
            return local.x >= 0 && local.y >= 0 && local.x <= _dust.Width && local.y <= _dust.Height;
        }

        /// <inheritdoc />
        public Vector2 LogicalToScreenPixel(double2 logical)
        {
            if (_rig == null) return Vector2.zero;
            var p = _rig.Viewport.ToPixel(logical);
            return new Vector2((float)p.x, (float)p.y);
        }

        /// <summary>As estampas do pano já apagadas nas camadas desde que o polimento começou.</summary>
        public int StampsErased => _stampCount;

        /// <summary>A textura das camadas, com as estampas apagadas; null sem polimento.</summary>
        public RenderTexture Layers => _layers;

        /// <summary>A opacidade do pó no último quadro.</summary>
        public float Opacity { get; private set; }

        /// <summary>
        /// Começa a desenhar o pó do polimento do <paramref name="glass"/>, com o tabuleiro em
        /// <paramref name="boardOrigin"/> (px da mesa).
        /// </summary>
        public void Show(TablePolish polish, StainedGlass glass, double2 boardOrigin)
        {
            Hide();
            if (polish == null || _filter == null) return;
            _polish = polish;
            LastPolish = polish;
            _origin = boardOrigin;
            _dust = polish.Dust;
            _polish.Brushed += OnBrushed;
            BuildSilhouette(glass, boardOrigin);
            BuildTextures();
            Opacity = 1;
            Apply();
            if (_renderer != null) _renderer.enabled = true;
        }

        /// <summary>Tira o pó da mesa e solta as texturas.</summary>
        public void Hide()
        {
            if (_polish != null) _polish.Brushed -= OnBrushed;
            _polish = null;
            _dust = null;
            _stampCount = 0;
            ClearStamps();
            if (_filter != null) _filter.sharedMesh = null;
            if (_renderer != null) _renderer.enabled = false;
            DestroyTextures();
        }

        private void OnDestroy()
        {
            Hide();
            if (_silhouette != null) Destroy(_silhouette);
            if (_stamps != null) Destroy(_stamps);
            _commands?.Release();
        }

        private void LateUpdate()
        {
            if (_polish == null) return;
            EraseStamps();
            Opacity = _polish.FadeProgress > 0 ? Mathf.Clamp01(_fade.Evaluate((float)_polish.FadeProgress)) : 1;
            Apply();
        }

        private void OnBrushed(PolishStroke stroke)
        {
            // Um quad por estampa, em px do tabuleiro; apagados juntos no LateUpdate.
            var r = (float)PolishDust.BrushRadius;
            foreach (var p in stroke.Stamps)
            {
                var c = new Vector2((float)p.x, (float)p.y);
                var first = _stampPositions.Count;
                for (var k = 0; k < 4; k++)
                {
                    var corner = c + new Vector2(k == 1 || k == 2 ? r : -r, k >= 2 ? r : -r);
                    _stampPositions.Add(corner);
                    _stampBoard.Add(corner);
                    _stampCenters.Add(new Vector3(c.x, c.y, r));
                }
                _stampIndices.Add(first);
                _stampIndices.Add(first + 1);
                _stampIndices.Add(first + 2);
                _stampIndices.Add(first);
                _stampIndices.Add(first + 2);
                _stampIndices.Add(first + 3);
            }
        }

        private void EraseStamps()
        {
            if (_stampIndices.Count == 0 || _layers == null || _eraseMaterial == null)
            {
                ClearStamps();
                return;
            }
            if (_stamps == null)
            {
                _stamps = new Mesh { name = "PolishStamps" };
                _stamps.MarkDynamic();
            }
            _stamps.Clear();
            _stamps.SetVertices(_stampPositions);
            _stamps.SetUVs(0, _stampBoard);
            _stamps.SetUVs(1, _stampCenters);
            _stamps.SetIndices(_stampIndices, MeshTopology.Triangles, 0, false);
            _eraseMaterial.SetVector(LayerEraseId, new Vector4((float)PolishDust.LayerErase[0],
                (float)PolishDust.LayerErase[1], (float)PolishDust.LayerErase[2], 0));

            _commands ??= new CommandBuffer { name = "PolishErase" };
            _commands.Clear();
            _commands.SetRenderTarget(_layers);
            // y para baixo, como o tabuleiro: o y = 0 fica na linha de cima da textura. A matriz vai sem o
            // GL.GetGPUProjectionMatrix: o SetViewProjectionMatrices já faz a conversão da plataforma, e convertê-la duas
            // vezes espelhava o pano no y.
            var projection = Matrix4x4.Ortho(0, (float)_dust.Width, (float)_dust.Height, 0, -1, 1);
            _commands.SetViewProjectionMatrices(Matrix4x4.identity, projection);
            _commands.DrawMesh(_stamps, Matrix4x4.identity, _eraseMaterial, 0, 0);
            Graphics.ExecuteCommandBuffer(_commands);
            _stampCount += _stampIndices.Count / 6;
            ClearStamps();
        }

        private void ClearStamps()
        {
            _stampPositions.Clear();
            _stampBoard.Clear();
            _stampCenters.Clear();
            _stampIndices.Clear();
        }

        private void Apply()
        {
            if (_renderer == null) return;
            _props ??= new MaterialPropertyBlock();
            _props.SetTexture(ColorTexId, _color != null ? _color : Texture2D.blackTexture);
            _props.SetTexture(LayersTexId, _layers != null ? (Texture)_layers : Texture2D.blackTexture);
            _props.SetFloat(OpacityId, Opacity);
            _renderer.SetPropertyBlock(_props);
        }

        // HTML: g.clip pela silhueta; a malha é a silhueta no mundo da mesa (y para cima), com o uv no tabuleiro.
        private void BuildSilhouette(StainedGlass glass, double2 origin)
        {
            var s = TableBoardFit.For(glass).Scale;
            var local = new double2[glass.Silhouette.Length];
            for (var i = 0; i < local.Length; i++) local[i] = glass.Silhouette[i] * s;
            var mesh = Triangulator.Triangulate(new List<double2[]> { local });
            if (_silhouette == null) _silhouette = new Mesh { name = "PolishSilhouette" };
            _silhouette.Clear();
            var positions = new Vector3[mesh.Vertices.Length];
            var uv = new Vector2[mesh.Vertices.Length];
            for (var i = 0; i < positions.Length; i++)
            {
                var v = mesh.Vertices[i];
                positions[i] = new Vector3((float)(origin.x + v.x), (float)-(origin.y + v.y), 0);
                uv[i] = new Vector2((float)(v.x / _dust.Width), (float)(v.y / _dust.Height));
            }
            _silhouette.vertices = positions;
            _silhouette.uv = uv;
            _silhouette.SetIndices(mesh.Triangles, MeshTopology.Triangles, 0);
            _silhouette.bounds = new Bounds(Vector3.zero, new Vector3(1e5f, 1e5f, 10));
            _filter.sharedMesh = _silhouette;
        }

        // A cor e as camadas do raster, com a linha 0 da textura embaixo; as camadas esticadas para o tamanho do vitral
        // no tabuleiro (HTML: layers, drawImage com imageSmoothingQuality "high").
        private void BuildTextures()
        {
            int gw = _dust.RasterWidth, gh = _dust.RasterHeight;
            var color = new Color32[gw * gh];
            var layers = new Color32[gw * gh];
            var cbytes = _dust.Color;
            IReadOnlyList<byte> a = _dust.LayerAlpha(0), b = _dust.LayerAlpha(1), c = _dust.LayerAlpha(2);
            for (var y = 0; y < gh; y++)
                for (var x = 0; x < gw; x++)
                {
                    int i = y * gw + x, t = (gh - 1 - y) * gw + x;
                    var inside = a[i] > 0 || b[i] > 0 || c[i] > 0 || cbytes[i * 3] > 0;
                    color[t] = inside ? new Color32(cbytes[i * 3], cbytes[i * 3 + 1], cbytes[i * 3 + 2], 255) : default;
                    layers[t] = new Color32(a[i], b[i], c[i], 255);
                }
            _color = new Texture2D(gw, gh, TextureFormat.RGBA32, false, true)
                { name = "PolishColor", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            _color.SetPixels32(color);
            _color.Apply(false, true);
            _layersSource = new Texture2D(gw, gh, TextureFormat.RGBA32, false, true)
                { name = "PolishLayersRaster", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            _layersSource.SetPixels32(layers);
            _layersSource.Apply(false, true);
            _layers = new RenderTexture((int)math.ceil(_dust.Width), (int)math.ceil(_dust.Height), 0,
                RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
                { name = "PolishLayers", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            _layers.Create();
            Graphics.Blit(_layersSource, _layers);
        }

        private void DestroyTextures()
        {
            if (_color != null) Destroy(_color);
            if (_layersSource != null) Destroy(_layersSource);
            if (_layers != null)
            {
                _layers.Release();
                Destroy(_layers);
            }
            _color = null;
            _layersSource = null;
            _layers = null;
        }
    }
}
