using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// A sombra (ou a luz) borrada de um retângulo (HTML: box-shadow e shadowBlur): a gaussiana de desvio borrão / 2, que o
    /// UI Toolkit não tem, numa malha com a cor por vértice.
    /// </summary>
    internal static class SoftShadow
    {
        private const int EdgeSteps = 7;
        private const float Reach = 2.4f; // em desvios, para cada lado da borda

        /// <summary>
        /// Escurecer com opacidade <paramref name="alpha"/> como o navegador, que mistura os bytes da cor: o painel mistura
        /// em luz linear, onde o mesmo preto escurece menos.
        /// </summary>
        internal static float DarkAlpha(float alpha) => 1 - Mathf.Pow(1 - alpha, 2.2f);

        /// <summary>
        /// A opacidade que, em luz linear, põe o tom <paramref name="over"/> sobre <paramref name="under"/> como o navegador
        /// põe com <paramref name="alpha"/>. Os tons são os bytes da cor, de 0 a 1.
        /// </summary>
        internal static float LinearAlpha(float under, float over, float alpha)
        {
            float from = Mathf.GammaToLinearSpace(under), to = Mathf.GammaToLinearSpace(over);
            return (from - Mathf.GammaToLinearSpace(Mathf.Lerp(under, over, alpha))) / (from - to);
        }

        /// <summary>
        /// A mancha de <paramref name="rect"/> em volta de <paramref name="pivot"/>, girada <paramref name="angle"/> rad.
        /// </summary>
        internal static void Draw(MeshGenerationContext ctx, Rect rect, Color color, float blur, float angle = 0,
            Vector2 pivot = default)
        {
            if (!(rect.width > 0) || !(rect.height > 0)) return;
            var sigma = blur / 2;
            var xs = Stops(rect.xMin, rect.xMax, sigma);
            var ys = Stops(rect.yMin, rect.yMax, sigma);
            int nx = xs.Length, ny = ys.Length;
            var mesh = ctx.Allocate(nx * ny, (nx - 1) * (ny - 1) * 6);
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            for (var j = 0; j < ny; j++)
            {
                var across = Coverage(ys[j], rect.yMin, rect.yMax, sigma);
                for (var i = 0; i < nx; i++)
                {
                    var tint = color;
                    tint.a *= across * Coverage(xs[i], rect.xMin, rect.xMax, sigma);
                    float x = xs[i] - pivot.x, y = ys[j] - pivot.y;
                    mesh.SetNextVertex(new Vertex
                    {
                        position = new Vector3(pivot.x + x * c - y * s, pivot.y + x * s + y * c, Vertex.nearZ),
                        tint = tint,
                    });
                }
            }
            for (var j = 0; j < ny - 1; j++)
            {
                for (var i = 0; i < nx - 1; i++)
                {
                    int a = j * nx + i, b = a + nx;
                    mesh.SetNextIndex((ushort)a);
                    mesh.SetNextIndex((ushort)(a + 1));
                    mesh.SetNextIndex((ushort)b);
                    mesh.SetNextIndex((ushort)b);
                    mesh.SetNextIndex((ushort)(a + 1));
                    mesh.SetNextIndex((ushort)(b + 1));
                }
            }
        }

        // As linhas da malha: juntas nas duas bordas, onde a sombra muda, e nenhuma no miolo.
        private static float[] Stops(float from, float to, float sigma)
        {
            var stops = new float[EdgeSteps * 2];
            var inside = Mathf.Min(Reach * sigma, (to - from) / 2);
            for (var i = 0; i < EdgeSteps; i++)
            {
                var at = Mathf.Lerp(-Reach * sigma, inside, i / (EdgeSteps - 1f));
                stops[i] = from + at;
                stops[EdgeSteps * 2 - 1 - i] = to - at;
            }
            return stops;
        }

        private static float Coverage(float x, float from, float to, float sigma) =>
            Mathf.Clamp01(Normal((x - from) / sigma) - Normal((x - to) / sigma));

        // A normal acumulada, pela aproximação logística (erro < 0,01).
        internal static float Normal(float z) => 1 / (1 + Mathf.Exp(-1.702f * z));
    }
}
