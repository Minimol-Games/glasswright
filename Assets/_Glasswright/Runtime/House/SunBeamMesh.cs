using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C05 · a malha do feixe de sol: a caixa sem tampas de um retângulo da janela ao longo da luz. O v da textura vai de
    /// 1 na janela a 0 na ponta. HTML: Fo.
    /// </summary>
    public static class SunBeamMesh
    {
        private static readonly int[] Sides =
            { 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7 };

        /// <summary>Refaz a malha; o retângulo está em xy, no z dado, e <paramref name="along"/> é o comprimento na direção do sol.</summary>
        public static void Build(Mesh mesh, Rect window, float z, Vector3 along)
        {
            var v = new Vector3[8];
            v[0] = new Vector3(window.xMin, window.yMin, z);
            v[1] = new Vector3(window.xMax, window.yMin, z);
            v[2] = new Vector3(window.xMax, window.yMax, z);
            v[3] = new Vector3(window.xMin, window.yMax, z);
            var uv = new Vector2[8];
            for (var i = 0; i < 4; i++)
            {
                v[i + 4] = v[i] + along;
                uv[i] = Vector2.up;
            }
            mesh.Clear();
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.triangles = Sides;
            mesh.RecalculateBounds();
        }
    }
}
