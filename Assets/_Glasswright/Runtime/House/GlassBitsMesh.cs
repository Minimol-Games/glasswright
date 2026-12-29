using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C13 · os cacos de vidro da bandeja de peças: seis divisões com seis cacos de 3 a 5 lados, em duas cores cada. Os
    /// materiais seguem a ordem da paleta: vermelho, âmbar, amarelo, azul, petróleo, verde, violeta, rosa e branco.
    /// HTML: r.tray, C.Shape com Ne = 3 + (Re % 3).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    public sealed class GlassBitsMesh : MonoBehaviour
    {
        private const int Colors = 9;
        private const int BitsPerCell = 6;

        [Tooltip("A largura e o fundo da bandeja, em metros.")]
        [SerializeField] private Vector2 _tray = new Vector2(0.78f, 0.94f);

        // HTML: [blue, teal], [rose, violet], [amber, yellow], [green, teal], [red, amber], [yellow, white].
        private static readonly int[,] Pairs = { { 3, 4 }, { 7, 6 }, { 1, 2 }, { 5, 4 }, { 0, 1 }, { 2, 8 } };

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
            if (_mesh == null) _mesh = new Mesh { name = "GlassBits", hideFlags = HideFlags.DontSave };
            _mesh.Clear();
            var vertices = new List<Vector3>();
            var triangles = new List<int>[Colors];
            for (var i = 0; i < Colors; i++) triangles[i] = new List<int>();
            for (var cell = 0; cell < Pairs.GetLength(0); cell++)
            {
                var x = (cell % 2 == 1 ? 1 : -1) * _tray.x / 4;
                var z = (cell / 2 - 1) * (_tray.y / 3);
                for (var bit = 0; bit < BitsPerCell; bit++)
                {
                    var centre = new Vector3(x - 0.095f + bit % 3 * 0.095f, 0.018f + bit * 0.0035f, -(z - 0.06f + bit / 3 * 0.12f));
                    Bit(cell, bit, centre, vertices, triangles[Pairs[cell, bit % 2]]);
                }
            }
            _mesh.SetVertices(vertices);
            _mesh.subMeshCount = Colors;
            for (var i = 0; i < Colors; i++) _mesh.SetTriangles(triangles[i], i);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private static void Bit(int cell, int bit, Vector3 centre, List<Vector3> vertices, List<int> triangles)
        {
            var sides = 3 + bit % 3;
            var radius = 0.068f + (bit * 5 + cell) % 3 * 0.016f;
            var turn = Quaternion.Euler(0, -bit * 1.3f * Mathf.Rad2Deg, 0);
            var first = vertices.Count;
            for (var k = 0; k < sides; k++)
            {
                var angle = (float)k / sides * 2 * Mathf.PI + bit + cell;
                vertices.Add(centre + turn * new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius * 0.8f));
            }
            for (var k = 2; k < sides; k++)
            {
                triangles.Add(first);
                triangles.Add(first + k);
                triangles.Add(first + k - 1);
            }
        }
    }
}
