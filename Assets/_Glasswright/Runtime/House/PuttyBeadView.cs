using Glasswright.Core.House;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C10 · a massa em volta do vidro: o cordão, um tubo de 384 anéis que engrossa onde a faca passou, e a fresta de luz
    /// que ele fecha. Os números são do <see cref="PuttyBead"/>; aqui só a malha (HTML: H.putty, H.fresta, H.puttySync).
    /// </summary>
    public sealed class PuttyBeadView : MonoBehaviour
    {
        // HTML: PS, os lados do tubo.
        private const int Sides = 8;

        [Tooltip("A malha do cordão de massa.")]
        [SerializeField] private MeshFilter _bead;

        [Tooltip("A malha da fresta de luz, 12 mm atrás do cordão (HTML: H.fresta).")]
        [SerializeField] private MeshFilter _gap;

        private readonly Vector3[] _beadVertices = new Vector3[PuttyBead.Rings * Sides];
        private readonly Vector3[] _gapVertices = new Vector3[PuttyBead.Rings * Sides];
        private Mesh _beadMesh;
        private Mesh _gapMesh;
        private PuttyOutline _outline;

        /// <summary>Prepara o cordão no contorno da janela.</summary>
        public void Show(PuttyOutline outline, PuttyBead bead)
        {
            _outline = outline;
            var normals = new Vector3[PuttyBead.Rings * Sides];
            for (var q = 0; q < PuttyBead.Rings; q++)
                for (var s = 0; s < Sides; s++)
                {
                    var (side, up) = Circle(s);
                    var n = outline.Normal(q) * side;
                    normals[q * Sides + s] = new Vector3((float)n.x, (float)n.y, -(float)up);
                }
            _beadMesh = Prepare(_bead, _beadMesh, normals, "PuttyBead");
            _gapMesh = Prepare(_gap, _gapMesh, normals, "PuttyGap");
            Refresh(bead);
        }

        /// <summary>Redesenha o cordão e a fresta depois de uma passada (HTML: H.puttySync).</summary>
        public void Refresh(PuttyBead bead)
        {
            for (var q = 0; q < PuttyBead.Rings; q++)
            {
                var center = _outline.Point(q);
                var normal = _outline.Normal(q);
                var radius = bead.Radius(q);
                var gap = bead.Gap(q);
                for (var s = 0; s < Sides; s++)
                {
                    var (side, up) = Circle(s);
                    // HTML: o cordão é 1,3 vez mais largo no plano da janela e baixa com H.pFlat.
                    _beadVertices[q * Sides + s] = Vertex(center + normal * (side * radius * 1.3), up * radius * bead.Height);
                    _gapVertices[q * Sides + s] = Vertex(center + normal * (side * gap), up * gap);
                }
            }
            _beadMesh.SetVertices(_beadVertices);
            _beadMesh.RecalculateBounds();
            _gapMesh.SetVertices(_gapVertices);
            _gapMesh.RecalculateBounds();
        }

        /// <summary>Liga a fresta de luz, só enquanto a massa está sendo passada (HTML: H.fresta.visible).</summary>
        public void SetGapVisible(bool visible) => _gap.gameObject.SetActive(visible);

        private void OnDestroy()
        {
            if (_beadMesh != null) Destroy(_beadMesh);
            if (_gapMesh != null) Destroy(_gapMesh);
        }

        private Mesh Prepare(MeshFilter filter, Mesh mesh, Vector3[] normals, string name)
        {
            if (mesh != null) return Fill(mesh, normals);
            mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mesh.SetVertices(_beadVertices);
            var triangles = new int[PuttyBead.Rings * Sides * 6];
            var t = 0;
            for (var q = 0; q < PuttyBead.Rings; q++)
                for (var s = 0; s < Sides; s++)
                {
                    var next = (q + 1) % PuttyBead.Rings;
                    int a = q * Sides + s, b = q * Sides + (s + 1) % Sides, c = next * Sides + s, d = next * Sides + (s + 1) % Sides;
                    triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                    triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
                }
            mesh.SetTriangles(triangles, 0);
            filter.sharedMesh = mesh;
            return Fill(mesh, normals);
        }

        private static Mesh Fill(Mesh mesh, Vector3[] normals)
        {
            mesh.SetNormals(normals);
            return mesh;
        }

        private static (double Side, double Up) Circle(int s)
        {
            var angle = s * math.PI_DBL * 2 / Sides;
            return (math.cos(angle), math.sin(angle));
        }

        // A distância à frente do contorno vai para −z.
        private static Vector3 Vertex(double2 p, double front) => new Vector3((float)p.x, (float)p.y, -(float)front);
    }
}
