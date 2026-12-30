using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>Um traço reto numa malha com muitos: quatro vértices de uma cor.</summary>
    internal static class PaperQuad
    {
        /// <summary>O traço de número <paramref name="index"/>, de <paramref name="a"/> a <paramref name="b"/>.</summary>
        internal static void Add(MeshWriteData mesh, int index, Vector2 a, Vector2 b, Vector2 thickness, Color tint)
        {
            Vertex(mesh, a, tint);
            Vertex(mesh, b, tint);
            Vertex(mesh, b + thickness, tint);
            Vertex(mesh, a + thickness, tint);
            var first = index * 4;
            mesh.SetNextIndex((ushort)first);
            mesh.SetNextIndex((ushort)(first + 1));
            mesh.SetNextIndex((ushort)(first + 2));
            mesh.SetNextIndex((ushort)first);
            mesh.SetNextIndex((ushort)(first + 2));
            mesh.SetNextIndex((ushort)(first + 3));
        }

        private static void Vertex(MeshWriteData mesh, Vector2 p, Color tint) => mesh.SetNextVertex(new Vertex
        {
            position = new Vector3(p.x, p.y, UnityEngine.UIElements.Vertex.nearZ), tint = tint,
        });
    }
}
