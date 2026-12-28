using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// Um cilindro com raios diferentes em cima e embaixo, centrado na origem; aberto, vira um copo sem fundo visto dos
    /// dois lados. HTML: pe(cima, baixo, altura, …) e CylinderGeometry com openEnded.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    public sealed class TaperedTubeMesh : MonoBehaviour
    {
        [SerializeField] private float _top = 0.1f;
        [SerializeField] private float _bottom = 0.045f;
        [SerializeField] private float _height = 0.13f;

        [Tooltip("Lados do cilindro (HTML: 16).")]
        [SerializeField, Range(3, 64)] private int _sides = 16;

        [Tooltip("Sem tampas e com a face de dentro.")]
        [SerializeField] private bool _open;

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
            if (_mesh == null) _mesh = new Mesh { name = "TaperedTube", hideFlags = HideFlags.DontSave };
            _mesh.Clear();
            _vertices.Clear();
            _triangles.Clear();
            Wall(false);
            if (_open)
            {
                Wall(true);
            }
            else
            {
                Cap(_top, _height / 2, true);
                Cap(_bottom, -_height / 2, false);
            }
            _mesh.SetVertices(_vertices);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void Wall(bool inside)
        {
            var first = _vertices.Count;
            for (var i = 0; i < _sides; i++)
            {
                _vertices.Add(Ring(i, _bottom, -_height / 2));
                _vertices.Add(Ring(i, _top, _height / 2));
            }
            for (var i = 0; i < _sides; i++)
            {
                var a = first + i * 2;
                var b = first + (i + 1) % _sides * 2;
                Triangle(a, a + 1, b, inside);
                Triangle(b, a + 1, b + 1, inside);
            }
        }

        private void Cap(float radius, float y, bool up)
        {
            var centre = _vertices.Count;
            _vertices.Add(Vector3.up * y);
            for (var i = 0; i < _sides; i++) _vertices.Add(Ring(i, radius, y));
            for (var i = 0; i < _sides; i++) Triangle(centre, centre + 1 + (i + 1) % _sides, centre + 1 + i, !up);
        }

        private Vector3 Ring(int side, float radius, float y)
        {
            var angle = side * Mathf.PI * 2 / _sides;
            return new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
        }

        private void Triangle(int a, int b, int c, bool flip)
        {
            _triangles.Add(a);
            _triangles.Add(flip ? c : b);
            _triangles.Add(flip ? b : c);
        }
    }
}
