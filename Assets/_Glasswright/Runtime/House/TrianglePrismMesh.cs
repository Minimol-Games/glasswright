using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// Um triângulo deitado no plano XZ, com espessura para baixo: as cantoneiras de couro da mesa do correio e a aba do
    /// envelope. HTML: ExtrudeGeometry de um Shape de três pontos, girado 90° em x.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    public sealed class TrianglePrismMesh : MonoBehaviour
    {
        [Tooltip("Os três cantos, em metros (x, z).")]
        [SerializeField] private Vector2 _a = Vector2.zero;
        [SerializeField] private Vector2 _b = new Vector2(0.13f, 0f);
        [SerializeField] private Vector2 _c = new Vector2(0f, 0.13f);

        [Tooltip("Espessura, em metros, da face de cima (y = 0) para baixo.")]
        [SerializeField] private float _depth = 0.006f;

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
            if (_mesh == null) _mesh = new Mesh { name = "TrianglePrism", hideFlags = HideFlags.DontSave };
            _mesh.Clear();
            // Horário visto de cima, para a face de cima olhar para cima em qualquer canto da mesa.
            var clockwise = (_b.x - _a.x) * (_c.y - _a.y) - (_b.y - _a.y) * (_c.x - _a.x) < 0;
            var corners = clockwise ? new[] { _a, _b, _c } : new[] { _a, _c, _b };
            var vertices = new Vector3[18];
            var triangles = new int[24];
            for (var i = 0; i < 3; i++)
            {
                vertices[i] = At(corners[i], 0f);
                vertices[3 + i] = At(corners[2 - i], -_depth);
                triangles[i] = i;
                triangles[3 + i] = 3 + i;
                // O lado, com vértices próprios para a quina ficar viva.
                var v = 6 + i * 4;
                var next = corners[(i + 1) % 3];
                vertices[v] = At(corners[i], 0f);
                vertices[v + 1] = At(corners[i], -_depth);
                vertices[v + 2] = At(next, -_depth);
                vertices[v + 3] = At(next, 0f);
                var t = 6 + i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
            _mesh.vertices = vertices;
            _mesh.triangles = triangles;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private static Vector3 At(Vector2 corner, float y) => new Vector3(corner.x, y, corner.y);
    }
}
