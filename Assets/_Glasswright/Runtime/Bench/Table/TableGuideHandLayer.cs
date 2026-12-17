using System.Collections.Generic;
using Glasswright.Bench.Rendering;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D10 · desenha a mão-guia do montar por cima da mesa (HTML: M7.desenhar, depois do v.desenhar e antes da solda):
    /// a cada quadro lê o <see cref="GuideHandFrame"/> de <see cref="Hand"/> e monta uma malha no mundo da mesa (px, y
    /// para cima) com o anel 1 aceso do radial, o fantasma da peça indo ao lugar e a mão. O shader GuideHand desenha
    /// cada parte pelo modo do vértice; a malha, o material (com a textura da mão) e o renderer ficam no prefab. Sem mão,
    /// ou com ela parada, a malha fica vazia. Quem mexe na mão (o tempo, o ponteiro, pegar a peça) é o dono da mesa.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public sealed class TableGuideHandLayer : MonoBehaviour
    {
        // Modos do vértice (ver GuideHand.shader).
        private const int ModeRing = 0, ModeGlass = 1, ModeLead = 2, ModeHand = 3;

        [SerializeField] private MeshFilter _filter;

        [Tooltip("O renderer da malha, com o material GuideHand.")]
        [SerializeField] private MeshRenderer _renderer;

        [Tooltip("A superfície da mesa: dela saem a arte acesa das peças, a folha das tiras e a máscara do anel 1.")]
        [SerializeField] private TableSurface _surface;

        [Tooltip("Movimento reduzido: a mão e o fantasma não passam de ,9 (HTML: R.movReduzido). Provisório até as " +
                 "opções (A10).")]
        [SerializeField] private bool _reducedMotion = true;

        private readonly List<Vector3> _positions = new List<Vector3>();
        private readonly List<Vector4> _uv = new List<Vector4>();
        private readonly List<Vector4> _draw = new List<Vector4>();
        private readonly List<int> _indices = new List<int>();
        private MaterialPropertyBlock _props;
        private Mesh _mesh;

        private static readonly int FrontId = Shader.PropertyToID("_Front");
        private static readonly int FrontSizeId = Shader.PropertyToID("_FrontSize");
        private static readonly int LeadId = Shader.PropertyToID("_Lead");
        private static readonly int LeadSizeId = Shader.PropertyToID("_LeadSize");
        private static readonly int RingMaskId = Shader.PropertyToID("_RingMask");
        private static readonly int HandFillId = Shader.PropertyToID("_HandFill");
        private static readonly int HandStrokeId = Shader.PropertyToID("_HandStroke");
        private static readonly int HandShadowId = Shader.PropertyToID("_HandShadow");
        private static readonly int RingColorId = Shader.PropertyToID("_RingColor");

        /// <summary>A mão-guia que a camada desenha; null apaga.</summary>
        public TableGuideHand Hand { get; set; }

        public bool ReducedMotion
        {
            get => _reducedMotion;
            set => _reducedMotion = value;
        }

        /// <summary>Os índices do último quadro (zero sem mão à vista).</summary>
        public int IndexCount => _indices.Count;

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
                _mesh = new Mesh { name = "GuideHand" };
                _mesh.MarkDynamic();
                _filter.sharedMesh = _mesh;
            }
            _positions.Clear();
            _uv.Clear();
            _draw.Clear();
            _indices.Clear();
            var frame = Hand != null ? Hand.Frame(_reducedMotion) : default;
            if (frame.Visible && _surface != null && _surface.Glass != null) Build(frame);
            _mesh.Clear();
            _mesh.SetVertices(_positions);
            _mesh.SetUVs(0, _uv);
            _mesh.SetUVs(1, _draw);
            _mesh.SetIndices(_indices, MeshTopology.Triangles, 0, false);
            // A malha cobre a mesa inteira; sem recorte pela câmera.
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(1e5f, 1e5f, 10));
        }

        private void Build(GuideHandFrame frame)
        {
            _props ??= new MaterialPropertyBlock();
            if (_renderer != null) _renderer.GetPropertyBlock(_props);
            _props.SetVector(HandFillId, Color(TableGuideHand.HandFill));
            _props.SetVector(HandStrokeId, Color(TableGuideHand.HandStroke));
            _props.SetVector(HandShadowId, Color(TableGuideHand.HandShadow));
            _props.SetVector(RingColorId, Color(TableGuideHand.RingColor));

            // HTML: o anel 1 (fill(pathAneis[1])) antes do fantasma, na área das camadas.
            var ring = frame.RingAlpha > 0 ? _surface.GuideRingMask() : null;
            if (ring != null)
            {
                _props.SetTexture(RingMaskId, ring);
                var board = TableLayout.Board;
                var min = board.xy - WindowArtRenderer.LayerPad;
                var size = board.z + 2 * WindowArtRenderer.LayerPad;
                Quad(min, new double2(size, size), new double4(0, 1, 1, -1), ModeRing, frame.RingAlpha);
            }

            var piece = Hand.Piece;
            var art = _surface.GuideGhost(piece);
            if (art.IsValid)
            {
                var s = PieceSpriteLayout.BoardScale(_surface.Glass);
                if (art.Lead)
                {
                    _props.SetTexture(LeadId, art.Texture);
                    _props.SetVector(LeadSizeId, new Vector4(art.Texture.width, art.Texture.height));
                    var d = TableGuideHand.Ghost(frame, piece, art.Layout, art.Center, s);
                    Quad(d.Position + d.Rect.xy, d.Rect.zw, art.Slot, ModeLead, d.Alpha);
                }
                else
                {
                    _props.SetTexture(FrontId, art.Texture);
                    _props.SetVector(FrontSizeId, new Vector4(art.Texture.width, art.Texture.height));
                    var start = _positions.Count;
                    var draw = new Vector4(ModeGlass, (float)frame.GhostAlpha, 0, 0);
                    foreach (var p in art.Mesh.Vertices)
                    {
                        Vertex(frame.GhostCenter + (p - art.Center) * s);
                        var src = p * art.K;
                        _uv.Add(new Vector4((float)src.x, (float)src.y, 0, 0));
                        _draw.Add(draw);
                    }
                    foreach (var t in art.Mesh.Triangles) _indices.Add(start + t);
                }
            }

            // A mão, por cima (HTML: translate(i − 18, n − 8), scale 1,15).
            var box = TableGuideHand.HandArt;
            Quad(frame.HandOrigin + box.xy, box.zw, new double4(0, 1, 1, -1), ModeHand, frame.HandAlpha);
            if (_renderer != null) _renderer.SetPropertyBlock(_props);
        }

        // O quad de min com o tamanho size (px da mesa); o canto de cima à esquerda lê source.xy e o de baixo à direita,
        // source.xy + source.zw.
        private void Quad(double2 min, double2 size, double4 source, int mode, double alpha)
        {
            var start = _positions.Count;
            var draw = new Vector4(mode, (float)alpha, 0, 0);
            for (var j = 0; j < 4; j++)
            {
                var f = new double2(j == 1 || j == 2 ? 1 : 0, j >= 2 ? 1 : 0);
                Vertex(min + f * size);
                var src = source.xy + f * source.zw;
                _uv.Add(new Vector4((float)src.x, (float)src.y, 0, 0));
                _draw.Add(draw);
            }
            _indices.Add(start);
            _indices.Add(start + 2);
            _indices.Add(start + 1);
            _indices.Add(start);
            _indices.Add(start + 3);
            _indices.Add(start + 2);
        }

        // O mundo da Unity tem y para cima; a mesa, para baixo.
        private void Vertex(double2 table) => _positions.Add(new Vector3((float)table.x, (float)-table.y, 0));

        // Bytes sRGB em 0–1 e o alfa; o shader faz a conta como o canvas e converte no fim.
        private static Vector4 Color(ArtColor c) =>
            new Vector4((float)(c.R / 255), (float)(c.G / 255), (float)(c.B / 255), (float)c.A);
    }
}
