using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>Uma grade de cores por vértice, para os degradês que o UI Toolkit não tem (HTML: radial-gradient).</summary>
    internal static class PaperGrid
    {
        // O quanto a ponta entra num canto de raio r para não sair do arredondado: 1 − 1/√2.
        private const float CornerCut = 0.293f;

        /// <summary>Preenche <paramref name="size"/> com a cor de <paramref name="tint"/> em cada ponto da grade.</summary>
        internal static void Fill(MeshGenerationContext ctx, Vector2 size, int columns, int rows, float radius,
            Func<Vector2, Color> tint)
        {
            var mesh = ctx.Allocate((columns + 1) * (rows + 1), columns * rows * 6);
            for (var j = 0; j <= rows; j++)
            {
                for (var i = 0; i <= columns; i++)
                {
                    var p = new Vector2(size.x * i / columns, size.y * j / rows);
                    var color = tint(p);
                    if ((i == 0 || i == columns) && (j == 0 || j == rows))
                        p += new Vector2(i == 0 ? 1 : -1, j == 0 ? 1 : -1) * (radius * CornerCut);
                    mesh.SetNextVertex(new Vertex { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = color });
                }
            }
            for (var j = 0; j < rows; j++)
            {
                for (var i = 0; i < columns; i++)
                {
                    int a = j * (columns + 1) + i, b = a + columns + 1;
                    mesh.SetNextIndex((ushort)a);
                    mesh.SetNextIndex((ushort)(a + 1));
                    mesh.SetNextIndex((ushort)b);
                    mesh.SetNextIndex((ushort)b);
                    mesh.SetNextIndex((ushort)(a + 1));
                    mesh.SetNextIndex((ushort)(b + 1));
                }
            }
        }
    }
}
