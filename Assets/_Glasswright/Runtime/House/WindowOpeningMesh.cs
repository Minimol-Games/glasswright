using System.Collections.Generic;
using Glasswright.Core.House;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C07 · a malha da parede com o vão da janela, ou da moldura em volta dele, com a silhueta real do vitral
    /// (HTML: ff(…, winPath(…)) e winFrame, extrudados com <c>depth</c>). A face da frente fica em z = 0 (para a
    /// câmera, em −z) e a de trás em z = profundidade.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    public sealed class WindowOpeningMesh : MonoBehaviour
    {
        private enum Shape
        {
            Wall,
            Frame,
        }

        [Tooltip("Parede: o retângulo com o furo. Moldura: o anel de largura fixa em volta do furo.")]
        [SerializeField] private Shape _shape;

        [Tooltip("A silhueta do vitral no quadrado unitário, y para cima, anti-horário (HTML: GWSIL).")]
        [SerializeField] private Vector2[] _silhouette = new Vector2[0];

        [Tooltip("Centro do vão em x e altura do peitoril, em metros (HTML: H.win.cx, sill).")]
        [SerializeField] private Vector2 _origin;

        [Tooltip("Largura e altura do vão, em metros (HTML: Ze.w, Ze.h: o vitral × 1,5 mm).")]
        [SerializeField] private Vector2 _size = Vector2.one;

        [Tooltip("Espessura da extrusão (HTML: 0,3 na parede, 0,08 na moldura).")]
        [SerializeField] private float _depth = 0.3f;

        [Tooltip("Parede: cantos do retângulo, em metros.")]
        [SerializeField] private Vector2 _wallMin = new Vector2(-3.5f, 0);
        [SerializeField] private Vector2 _wallMax = new Vector2(3.5f, 3.3f);

        [Tooltip("Moldura: largura do anel (HTML: winFrame s = 0,09).")]
        [SerializeField] private float _frameWidth = 0.09f;

        private Mesh _mesh;
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<int> _triangles = new List<int>();

        private void OnEnable() => Build();

        private void OnDisable()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Destroy(_mesh);
            else DestroyImmediate(_mesh);
            _mesh = null;
        }

        private void Build()
        {
            if (_silhouette == null || _silhouette.Length < 3) return;
            var unit = new List<double2>(_silhouette.Length);
            foreach (var v in _silhouette) unit.Add(new double2(v.x, v.y));
            var origin = new double2(_origin.x, _origin.y);
            var hole = WindowOpening.Place(unit, origin, _size.x, _size.y);
            _vertices.Clear();
            _triangles.Clear();
            if (_shape == Shape.Wall) BuildWall(hole);
            else BuildFrame(hole, WindowOpening.Place(unit, origin - new double2(0, _frameWidth),
                _size.x + 2 * _frameWidth, _size.y + 2 * _frameWidth));
            if (_mesh == null) _mesh = new Mesh { name = "WindowOpening", hideFlags = HideFlags.DontSave };
            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void BuildWall(List<double2> hole)
        {
            var ring = WindowOpening.WallRing(hole, new double2(_wallMin.x, _wallMin.y), new double2(_wallMax.x, _wallMax.y));
            for (var t = 0; t < ring.Triangles.Count; t += 3)
            {
                var a = ring.Points[ring.Triangles[t]];
                var b = ring.Points[ring.Triangles[t + 1]];
                var c = ring.Points[ring.Triangles[t + 2]];
                Tri(V(a, 0), V(b, 0), V(c, 0), Vector3.back);
                Tri(V(a, _depth), V(b, _depth), V(c, _depth), Vector3.forward);
            }
            Sides(hole, inward: true);
        }

        private void BuildFrame(List<double2> inner, List<double2> outer)
        {
            for (var i = 0; i < inner.Count; i++)
            {
                var j = (i + 1) % inner.Count;
                foreach (var z in new[] { 0f, _depth })
                {
                    var n = z == 0 ? Vector3.back : Vector3.forward;
                    Tri(V(inner[i], z), V(outer[i], z), V(outer[j], z), n);
                    Tri(V(inner[i], z), V(outer[j], z), V(inner[j], z), n);
                }
            }
            Sides(inner, inward: true);
            Sides(outer, inward: false);
        }

        // As laterais da extrusão ao longo do contorno: viradas para o centro do furo ou para fora.
        private void Sides(List<double2> loop, bool inward)
        {
            var c = double2.zero;
            foreach (var p in loop) c += p;
            c /= loop.Count;
            for (var i = 0; i < loop.Count; i++)
            {
                var a = loop[i];
                var b = loop[(i + 1) % loop.Count];
                var mid = (a + b) / 2;
                var toward = (Vector3)V(inward ? c - mid : mid - c, 0);
                Tri(V(a, 0), V(b, 0), V(b, _depth), toward);
                Tri(V(a, 0), V(b, _depth), V(a, _depth), toward);
            }
        }

        private static Vector3 V(double2 p, float z) => new Vector3((float)p.x, (float)p.y, z);

        // Um triângulo com a face visível do lado de <paramref name="facing"/> (a Unity mostra o lado de Cross(b−a, c−a)).
        private void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 facing)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-14f) return;
            var start = _vertices.Count;
            _vertices.Add(a);
            if (Vector3.Dot(n, facing) >= 0)
            {
                _vertices.Add(b);
                _vertices.Add(c);
            }
            else
            {
                _vertices.Add(c);
                _vertices.Add(b);
            }
            _triangles.Add(start);
            _triangles.Add(start + 1);
            _triangles.Add(start + 2);
        }
    }
}
