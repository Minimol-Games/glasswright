using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// Um tubo em arco deitado no plano XZ, com as pontas fechadas: a cauda do gato. HTML: TorusGeometry com arc.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    public sealed class ArcTubeMesh : MonoBehaviour
    {
        [Tooltip("Raio do arco, em metros.")]
        [SerializeField] private float _radius = 0.16f;

        [Tooltip("Raio do tubo, em metros.")]
        [SerializeField] private float _tube = 0.028f;

        [Tooltip("Onde o arco começa, em graus, de +X para +Z.")]
        [SerializeField] private float _start;

        [Tooltip("Quanto ele anda, em graus; negativo anda para −Z.")]
        [SerializeField] private float _sweep = 126f;

        [SerializeField, Range(2, 64)] private int _segments = 20;
        [SerializeField, Range(3, 24)] private int _sides = 8;

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<int> _triangles = new List<int>();
        private Mesh _mesh;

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
            if (_mesh == null) _mesh = new Mesh { name = "ArcTube", hideFlags = HideFlags.DontSave };
            _mesh.Clear();
            _vertices.Clear();
            _triangles.Clear();
            for (var i = 0; i <= _segments; i++)
            {
                var outward = Outward(i);
                for (var j = 0; j < _sides; j++)
                {
                    var a = j * Mathf.PI * 2 / _sides;
                    _vertices.Add(outward * (_radius + Mathf.Cos(a) * _tube) + Vector3.up * (Mathf.Sin(a) * _tube));
                }
            }
            var flip = _sweep < 0;
            for (var i = 0; i < _segments; i++)
                for (var j = 0; j < _sides; j++)
                {
                    var a = i * _sides + j;
                    var b = i * _sides + (j + 1) % _sides;
                    Triangle(a, b, a + _sides, flip);
                    Triangle(b, b + _sides, a + _sides, flip);
                }
            Cap(0, flip);
            Cap(_segments, !flip);
            _mesh.SetVertices(_vertices);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private Vector3 Outward(int segment)
        {
            var angle = (_start + _sweep * segment / _segments) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        }

        private void Cap(int segment, bool flip)
        {
            var centre = _vertices.Count;
            _vertices.Add(Outward(segment) * _radius);
            var ring = segment * _sides;
            for (var j = 0; j < _sides; j++) Triangle(centre, ring + j, ring + (j + 1) % _sides, !flip);
        }

        private void Triangle(int a, int b, int c, bool flip)
        {
            _triangles.Add(a);
            _triangles.Add(flip ? c : b);
            _triangles.Add(flip ? b : c);
        }
    }
}
