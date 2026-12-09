using System.Collections.Generic;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D06 · desenha a solda por cima da mesa: a cada quadro pega as formas do <see cref="SolderArt"/> (o pó, as marcas,
    /// as gotas, a base, o ferro e o vapor, o medidor e o brilho do ferro) e monta uma malha com um quad por forma, no
    /// mundo da mesa (px, y para cima). O shader CanvasShapes desenha cada quad como o canvas: arco, elipse, segmento,
    /// retângulo de cantos redondos ou triângulo, preenchido ou traçado, com a cor ou o gradiente radial, o globalAlpha
    /// e a mistura (lighter soma). A malha, o material e o renderer ficam no prefab; sem solda, a malha fica vazia.
    /// Depois da superfície (<see cref="TableSurface"/>) em cada quadro.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public sealed class TableSolderLayer : MonoBehaviour
    {
        // A borda em volta da forma, em px da mesa, para o antisserrilhado.
        private const float Pad = 3;

        [SerializeField] private MeshFilter _filter;

        [Tooltip("Movimento reduzido: sem o pulso da junta mais perto e sem o estalo da gota (HTML: R.movReduzido). " +
                 "Provisório até as opções (A10).")]
        [SerializeField] private bool _reducedMotion = true;

        private readonly List<CanvasShape> _shapes = new List<CanvasShape>();
        private readonly List<double2> _points = new List<double2>();
        private readonly List<Vector3> _positions = new List<Vector3>();
        private readonly List<Vector4>[] _uv = new List<Vector4>[8];
        private readonly List<int> _indices = new List<int>();
        private Mesh _mesh;
        private TableSolder _solder;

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
            _positions.Clear();
            _indices.Clear();
            for (var i = 0; i < _uv.Length; i++)
            {
                _uv[i] ??= new List<Vector4>();
                _uv[i].Clear();
            }
            if (_solder != null) SolderArt.Draw(_solder, _reducedMotion, _shapes, _points);
            else _shapes.Clear();
            foreach (var s in _shapes) Add(s);
            _mesh.Clear();
            _mesh.SetVertices(_positions);
            for (var i = 0; i < _uv.Length; i++) _mesh.SetUVs(i, _uv[i]);
            _mesh.SetIndices(_indices, MeshTopology.Triangles, 0, false);
            // A malha cobre a mesa inteira; sem recorte pela câmera.
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(1e5f, 1e5f, 10));
        }

        // Bits do tipo no shader (ver CanvasShapes.shader): 0–4 o tipo, 8 traço, 16 lighter, 32 ponta redonda.
        private const int KindTriangle = 4, StrokeBit = 8, LighterBit = 16, RoundBit = 32;

        // Um quad por forma; a linha quebrada vira um segmento de pontas redondas por trecho (traço) ou um triângulo
        // por leque (preenchimento).
        private void Add(CanvasShape s)
        {
            var half = s.Stroke ? s.LineWidth / 2 : 0;
            var bits = (s.Stroke ? StrokeBit : 0) + (s.Lighter ? LighterBit : 0);
            var u2 = new Vector4((float)s.Angles.x, (float)s.Angles.y, (float)s.Alpha, 0);
            switch (s.Kind)
            {
                case CanvasShapeKind.Line:
                    Quad(math.min(s.Center, s.End) - half, math.max(s.Center, s.End) + half, s.Center,
                        (int)s.Kind + bits, s.LineWidth, default, 0, u2, s.End - s.Center, s.Paint);
                    break;
                case CanvasShapeKind.RoundRect:
                {
                    var r = math.length(s.Radii) + half;
                    u2.x = (float)s.CornerRadius;
                    Quad(s.Center - r, s.Center + r, s.Center, (int)s.Kind + bits, s.LineWidth, s.Radii, s.Rotation, u2,
                        default, s.Paint);
                    break;
                }
                case CanvasShapeKind.Path when s.Stroke:
                {
                    var segments = s.Closed ? s.PointCount : s.PointCount - 1;
                    for (var k = 0; k < segments; k++)
                    {
                        var a = _points[s.PointStart + k];
                        var b = _points[s.PointStart + (k + 1) % s.PointCount];
                        Quad(math.min(a, b) - half, math.max(a, b) + half, a, (int)CanvasShapeKind.Line + bits + RoundBit,
                            s.LineWidth, default, 0, u2, b - a, s.Paint);
                    }
                    break;
                }
                case CanvasShapeKind.Path:
                {
                    var o = _points[s.PointStart];
                    for (var k = 1; k + 1 < s.PointCount; k++)
                    {
                        var a = _points[s.PointStart + k];
                        var b = _points[s.PointStart + k + 1];
                        // O triângulo leva o segundo e o terceiro vértice em u3 (a partir do primeiro); só cor sólida.
                        var u3 = new Vector4((float)(a.x - o.x), (float)(a.y - o.y), (float)(b.x - o.x), (float)(b.y - o.y));
                        Quad(math.min(o, math.min(a, b)), math.max(o, math.max(a, b)), o, KindTriangle + bits, 0, default,
                            0, u2, default, s.Paint, u3);
                    }
                    break;
                }
                default:
                {
                    var r = math.max(s.Radii.x, s.Radii.y) + half;
                    Quad(s.Center - r, s.Center + r, s.Center, (int)s.Kind + bits, s.LineWidth, s.Radii, s.Rotation, u2,
                        default, s.Paint);
                    break;
                }
            }
        }

        // O quad de min a max (px da mesa), com tudo o que o shader precisa em cada vértice, relativo a origin.
        private void Quad(double2 min, double2 max, double2 origin, int flags, double width, double2 radii,
            double rotation, Vector4 u2, double2 end, CanvasPaint p, Vector4? triangle = null)
        {
            min -= Pad;
            max += Pad;
            var stops = p.IsGradient ? p.StopCount : 0;
            u2.w = stops;
            var mid = stops == 3 ? (float)p.Stop(1).Offset : .5f;
            var c0 = p.IsGradient ? p.Center0 - origin : default;
            var c1 = p.IsGradient ? p.Center1 - origin : default;
            var u1 = new Vector4((float)width, (float)radii.x, (float)radii.y, (float)rotation);
            var u3 = triangle ?? new Vector4((float)end.x, (float)end.y, (float)c0.x, (float)c0.y);
            var u4 = new Vector4((float)c1.x, (float)c1.y, (float)p.Radius0, (float)p.Radius1);
            var u5 = Color(p.IsGradient ? p.Stop(0).Color : p.Color);
            // Com duas paradas a segunda é a última; com três, a do meio (u7 leva a última).
            var u6 = p.IsGradient ? Color(p.Stop(1).Color) : Vector4.zero;
            var u7 = p.IsGradient && stops == 3 ? Color(p.Stop(2).Color) : u6;

            var first = _positions.Count;
            for (var k = 0; k < 4; k++)
            {
                var corner = new double2(k == 1 || k == 2 ? max.x : min.x, k >= 2 ? max.y : min.y);
                // O mundo da Unity tem y para cima; a mesa, para baixo.
                _positions.Add(new Vector3((float)corner.x, (float)-corner.y, 0));
                var local = corner - origin;
                _uv[0].Add(new Vector4((float)local.x, (float)local.y, flags, mid));
                _uv[1].Add(u1);
                _uv[2].Add(u2);
                _uv[3].Add(u3);
                _uv[4].Add(u4);
                _uv[5].Add(u5);
                _uv[6].Add(u6);
                _uv[7].Add(u7);
            }
            _indices.Add(first);
            _indices.Add(first + 2);
            _indices.Add(first + 1);
            _indices.Add(first);
            _indices.Add(first + 3);
            _indices.Add(first + 2);
        }

        // Bytes sRGB em 0–1 e o alfa; o shader faz a conta como o canvas e converte no fim.
        private static Vector4 Color(ArtColor c) =>
            new Vector4((float)(c.R / 255), (float)(c.G / 255), (float)(c.B / 255), (float)c.A);
    }
}
