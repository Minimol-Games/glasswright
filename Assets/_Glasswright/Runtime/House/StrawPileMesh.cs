using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C03 · o monte de palha do pátio: talos finos em espiral, mais altos no meio, em dois tons (dois materiais).
    /// HTML: t.straw, 70 caixas.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    public sealed class StrawPileMesh : MonoBehaviour
    {
        [SerializeField, Range(1, 300)] private int _count = 70;

        [Tooltip("Raio do monte, em metros.")]
        [SerializeField] private float _radius = 0.5f;

        [Tooltip("Altura no meio do monte, em metros.")]
        [SerializeField] private float _height = 0.3f;

        [Tooltip("Comprimento do talo mais curto, a altura e a largura, em metros.")]
        [SerializeField] private Vector3 _stalk = new Vector3(0.3f, 0.012f, 0.016f);

        private static readonly int[] Box =
        {
            0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5,
        };

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<int> _light = new List<int>();
        private readonly List<int> _dark = new List<int>();
        private Mesh _mesh;

        private void OnEnable() => Build();

        private void OnDisable()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Destroy(_mesh);
            else DestroyImmediate(_mesh);
            _mesh = null;
        }

        // HTML: for (S < 70) L(0.3 + (S % 3) * 0.08, …); as contas em S são as de lá, com z espelhado.
        private void Build()
        {
            if (_mesh == null) _mesh = new Mesh { name = "StrawPile", hideFlags = HideFlags.DontSave };
            _mesh.Clear();
            _vertices.Clear();
            _light.Clear();
            _dark.Clear();
            for (var i = 0; i < _count; i++)
            {
                var angle = i * 2.4f;
                var t = Mathf.Sqrt(i / (float)_count);
                var lift = Mathf.Max(0, 1 - t * 0.9f) * _height * (i % 5 / 5f + 0.3f);
                var centre = new Vector3(Mathf.Cos(angle) * t * _radius, 0.02f + lift, -Mathf.Sin(angle) * t * _radius);
                var turn = Quaternion.AngleAxis((0.3f - i % 7 * 0.1f) * Mathf.Rad2Deg, Vector3.right)
                    * Quaternion.AngleAxis(-i * 1.7f * Mathf.Rad2Deg, Vector3.up);
                Stalk(centre, turn, new Vector3(_stalk.x + i % 3 * 0.08f, _stalk.y, _stalk.z) / 2, i % 2 == 1 ? _light : _dark);
            }
            _mesh.SetVertices(_vertices);
            _mesh.subMeshCount = 2;
            _mesh.SetTriangles(_light, 0);
            _mesh.SetTriangles(_dark, 1);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void Stalk(Vector3 centre, Quaternion turn, Vector3 half, List<int> triangles)
        {
            var first = _vertices.Count;
            for (var k = 0; k < 8; k++)
            {
                var corner = new Vector3((k & 1) == 0 ? -half.x : half.x, (k & 2) == 0 ? -half.y : half.y, (k & 4) == 0 ? -half.z : half.z);
                _vertices.Add(centre + turn * corner);
            }
            foreach (var index in Box) triangles.Add(first + index);
        }
    }
}
