using System.Collections.Generic;
using Glasswright.Core.Bench.Geometry;
using UnityEngine;
using UnityEngine.Rendering;

namespace Glasswright.Bench.Rendering
{
    /// <summary>
    /// Junta malhas do Core (<see cref="TriangleMesh"/>, em px da arte) numa Mesh da Unity, uma submalha por parte,
    /// para o <see cref="WindowArtRenderer"/> desenhar cada parte com o seu passe. Parte vazia vira submalha vazia,
    /// que quem desenha pula (<see cref="IsEmpty"/>).
    /// </summary>
    internal sealed class ArtMeshBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<int> _indices = new List<int>();
        private readonly List<SubMeshDescriptor> _subMeshes = new List<SubMeshDescriptor>();

        /// <summary>Acrescenta uma parte e devolve o índice da submalha.</summary>
        public int Add(TriangleMesh part)
        {
            var baseVertex = _vertices.Count;
            var start = _indices.Count;
            foreach (var v in part.Vertices) _vertices.Add(new Vector3((float)v.x, (float)v.y, 0));
            foreach (var t in part.Triangles) _indices.Add(baseVertex + t);
            _subMeshes.Add(new SubMeshDescriptor(start, part.Triangles.Length));
            return _subMeshes.Count - 1;
        }

        public bool IsEmpty(int subMesh) => _subMeshes[subMesh].indexCount == 0;

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(_vertices);
            mesh.SetIndexBufferParams(_indices.Count, IndexFormat.UInt32);
            mesh.SetIndexBufferData(_indices, 0, 0, _indices.Count, MeshUpdateFlags.DontValidateIndices);
            mesh.subMeshCount = _subMeshes.Count;
            const MeshUpdateFlags flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            for (var i = 0; i < _subMeshes.Count; i++) mesh.SetSubMesh(i, _subMeshes[i], flags);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            return mesh;
        }
    }
}
