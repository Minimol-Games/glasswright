using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C17 · a corneta do gramofone: o perfil torneado, com a face de fora e a de dentro em materiais separados, a borda
    /// em rolo e os frisos. Submalhas: 0 fora e borda, 1 dentro, 2 frisos. HTML: _f, LatheGeometry, TorusGeometry e os
    /// oito TubeGeometry.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    public sealed class GramophoneHornMesh : MonoBehaviour
    {
        [Tooltip("Raio e altura de cada anel, do pescoço à boca (HTML: o de _f).")]
        [SerializeField] private Vector2[] _profile =
        {
            new Vector2(0.016f, 0), new Vector2(0.02f, 0.1f), new Vector2(0.03f, 0.22f), new Vector2(0.05f, 0.33f),
            new Vector2(0.085f, 0.42f), new Vector2(0.14f, 0.49f), new Vector2(0.21f, 0.535f), new Vector2(0.275f, 0.555f),
            new Vector2(0.3f, 0.558f),
        };

        [Tooltip("Lados do torno (HTML: 40).")]
        [SerializeField, Range(8, 96)] private int _segments = 40;

        [Tooltip("Raio do rolo da borda (HTML: 0,008).")]
        [SerializeField] private float _rim = 0.008f;

        [Tooltip("Frisos em volta da boca (HTML: 8).")]
        [SerializeField, Range(0, 24)] private int _ribs = 8;

        [Tooltip("Raio de cada friso (HTML: 0,004).")]
        [SerializeField] private float _ribRadius = 0.004f;

        [Tooltip("O anel do perfil em que os frisos começam (HTML: o.slice(3)).")]
        [SerializeField] private int _ribStart = 3;

        private const int RimSides = 8;
        private const int RibSides = 5;

        // HTML: os frisos ficam 0,4% para fora do perfil.
        private const float RibOffset = 1.004f;

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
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
            if (_profile.Length < 2) return;
            if (_mesh == null) _mesh = new Mesh { name = "GramophoneHorn", hideFlags = HideFlags.DontSave };
            _mesh.Clear();
            _vertices.Clear();
            _normals.Clear();
            var outside = new List<int>();
            var inside = new List<int>();
            var ribs = new List<int>();
            Lathe(outside, 1);
            Rim(outside);
            Lathe(inside, -1);
            for (var i = 0; i < _ribs; i++) Rib(ribs, i * Mathf.PI * 2 / _ribs);
            _mesh.SetVertices(_vertices);
            _mesh.SetNormals(_normals);
            _mesh.subMeshCount = 3;
            _mesh.SetTriangles(outside, 0);
            _mesh.SetTriangles(inside, 1);
            _mesh.SetTriangles(ribs, 2);
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void Lathe(List<int> triangles, int side)
        {
            var first = _vertices.Count;
            var rows = _profile.Length;
            for (var j = 0; j < rows; j++)
            {
                var along = _profile[Mathf.Min(j + 1, rows - 1)] - _profile[Mathf.Max(j - 1, 0)];
                var n = new Vector2(along.y, -along.x).normalized * side;
                for (var i = 0; i <= _segments; i++)
                {
                    var around = Around(i * Mathf.PI * 2 / _segments);
                    _vertices.Add(around * _profile[j].x + Vector3.up * _profile[j].y);
                    _normals.Add(around * n.x + Vector3.up * n.y);
                }
            }
            Grid(triangles, first, rows, _segments + 1);
        }

        private void Rim(List<int> triangles)
        {
            var first = _vertices.Count;
            var mouth = _profile[_profile.Length - 1];
            for (var j = 0; j <= RimSides; j++)
            {
                var a = j * Mathf.PI * 2 / RimSides;
                for (var i = 0; i <= _segments; i++)
                {
                    var around = Around(i * Mathf.PI * 2 / _segments);
                    var n = around * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
                    _vertices.Add(around * mouth.x + Vector3.up * mouth.y + n * _rim);
                    _normals.Add(n);
                }
            }
            Grid(triangles, first, RimSides + 1, _segments + 1);
        }

        private void Rib(List<int> triangles, float angle)
        {
            var first = _vertices.Count;
            var around = Around(angle);
            var across = Vector3.Cross(Vector3.up, around);
            var rows = 0;
            for (var j = _ribStart; j < _profile.Length; j++, rows++)
            {
                var along = _profile[Mathf.Min(j + 1, _profile.Length - 1)] - _profile[Mathf.Max(j - 1, _ribStart)];
                var up = around * along.y - Vector3.up * along.x;
                up.Normalize();
                var centre = around * (_profile[j].x * RibOffset) + Vector3.up * _profile[j].y;
                for (var i = 0; i <= RibSides; i++)
                {
                    var a = i * Mathf.PI * 2 / RibSides;
                    var n = up * Mathf.Cos(a) + across * Mathf.Sin(a);
                    _vertices.Add(centre + n * _ribRadius);
                    _normals.Add(n);
                }
            }
            Grid(triangles, first, rows, RibSides + 1);
        }

        private static Vector3 Around(float angle) => new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));

        // Cada triângulo vira para o lado da normal dos seus vértices.
        private void Grid(List<int> triangles, int first, int rows, int columns)
        {
            for (var j = 0; j < rows - 1; j++)
                for (var i = 0; i < columns - 1; i++)
                {
                    var a = first + j * columns + i;
                    Triangle(triangles, a, a + columns, a + 1);
                    Triangle(triangles, a + 1, a + columns, a + columns + 1);
                }
        }

        private void Triangle(List<int> triangles, int a, int b, int c)
        {
            var face = Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]);
            if (Vector3.Dot(face, _normals[a] + _normals[b] + _normals[c]) < 0) (b, c) = (c, b);
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }
    }
}
