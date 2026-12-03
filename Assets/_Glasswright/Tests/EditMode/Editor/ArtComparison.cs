using NUnit.Framework;
using UnityEngine;

namespace Glasswright.Editor.Tests
{
    /// <summary>D13 · compara uma imagem desenhada pela Unity com o PNG do canvas do HTML, por média.</summary>
    internal static class ArtComparison
    {
        /// <summary>
        /// Diferença média por canal (0–255), fração de pixels a até 8 níveis e pixels pintados fora da silhueta.
        /// Destrói as duas texturas e termina com Assert.Pass(relatório).
        /// </summary>
        public static void AssertClose(Texture2D expected, Texture2D actual, string label, double maxMean,
            double minClose)
        {
            try
            {
                Assert.AreEqual(expected.width, actual.width, "largura");
                Assert.AreEqual(expected.height, actual.height, "altura");
                var e = expected.GetPixels32();
                var a = actual.GetPixels32();
                double sum = 0;
                int close = 0, leaks = 0;
                for (var i = 0; i < e.Length; i++)
                {
                    // O PNG do canvas é sem pré-multiplicação, como a RT; a cor de pixel transparente não conta.
                    var w = e[i].a / 255.0;
                    int dr = Mathf.Abs(e[i].r - a[i].r), dg = Mathf.Abs(e[i].g - a[i].g),
                        db = Mathf.Abs(e[i].b - a[i].b), da = Mathf.Abs(e[i].a - a[i].a);
                    sum += (dr + dg + db) * w / 3.0 + da;
                    if (System.Math.Max(System.Math.Max(dr, dg), db) * w <= 8 && da <= 8) close++;
                    if (e[i].a == 0 && a[i].a > 8) leaks++;
                }
                var mean = sum / e.Length / 2.0;
                var fraction = (double)close / e.Length;
                var report = $"{label}: média {mean:F2}, perto {fraction:P1}, vazados {leaks}";
                Assert.LessOrEqual(mean, maxMean, "diferença média por canal · " + report);
                Assert.GreaterOrEqual(fraction, minClose, "fração de pixels perto do HTML · " + report);
                Assert.LessOrEqual(leaks, e.Length / 500, "pixels pintados fora da silhueta · " + report);
                Assert.Pass(report);
            }
            finally
            {
                Object.DestroyImmediate(expected);
                Object.DestroyImmediate(actual);
            }
        }

        /// <summary>
        /// Compara só a cor onde as duas imagens são opacas, depois de borrar ambas com uma gaussiana de
        /// <paramref name="sigma"/> px (tira o reamostrado do canvas); a silhueta vale à parte: nada pintado onde o
        /// HTML é transparente e nenhum furo (menos de meio alfa) onde o HTML é opaco. Destrói as duas texturas.
        /// </summary>
        public static void AssertCloseOpaque(Texture2D expected, Texture2D actual, string label, double sigma,
            double maxMean, double minClose)
        {
            try
            {
                Assert.AreEqual(expected.width, actual.width, "largura");
                Assert.AreEqual(expected.height, actual.height, "altura");
                int width = expected.width, height = expected.height;
                var e = expected.GetPixels32();
                var a = actual.GetPixels32();
                var eb = Blur(e, width, height, sigma);
                var ab = Blur(a, width, height, sigma);
                double sum = 0;
                int count = 0, close = 0, leaks = 0, holes = 0;
                for (var i = 0; i < e.Length; i++)
                {
                    if (e[i].a == 0 && a[i].a > 8) leaks++;
                    if (e[i].a >= 250 && a[i].a < 128) holes++;
                    if (e[i].a < 250 || a[i].a < 250) continue;
                    double d = 0;
                    for (var c = 0; c < 3; c++) d = System.Math.Max(d, System.Math.Abs(eb[i * 3 + c] - ab[i * 3 + c]));
                    sum += d;
                    count++;
                    if (d <= 8) close++;
                }
                var mean = sum / count;
                var fraction = (double)close / count;
                var opaque = (double)count / e.Length;
                var report = $"{label}: média {mean:F2}, perto {fraction:P1}, opacos {opaque:P1}, vazados {leaks}, furos {holes}";
                Assert.LessOrEqual(mean, maxMean, "diferença média (canal maior) · " + report);
                Assert.GreaterOrEqual(fraction, minClose, "fração de pixels perto do HTML · " + report);
                Assert.LessOrEqual(leaks, e.Length / 500, "pixels pintados fora da silhueta · " + report);
                Assert.LessOrEqual(holes, e.Length / 500, "furos onde o HTML é opaco · " + report);
                Assert.Pass(report);
            }
            finally
            {
                Object.DestroyImmediate(expected);
                Object.DestroyImmediate(actual);
            }
        }

        // Gaussiana separável (raio 3σ) sobre o RGB sem pré-multiplicação, com a borda repetida.
        private static double[] Blur(Color32[] px, int width, int height, double sigma)
        {
            var r = (int)System.Math.Ceiling(sigma * 3);
            var k = new double[r * 2 + 1];
            double total = 0;
            for (var i = -r; i <= r; i++) total += k[i + r] = System.Math.Exp(-i * i / (2 * sigma * sigma));
            for (var i = 0; i < k.Length; i++) k[i] /= total;
            var src = new double[px.Length * 3];
            for (var i = 0; i < px.Length; i++)
            {
                src[i * 3] = px[i].r;
                src[i * 3 + 1] = px[i].g;
                src[i * 3 + 2] = px[i].b;
            }
            var tmp = new double[src.Length];
            var dst = new double[src.Length];
            for (var pass = 0; pass < 2; pass++)
            {
                var from = pass == 0 ? src : tmp;
                var to = pass == 0 ? tmp : dst;
                for (var y = 0; y < height; y++)
                    for (var x = 0; x < width; x++)
                        for (var c = 0; c < 3; c++)
                        {
                            double v = 0;
                            for (var j = -r; j <= r; j++)
                            {
                                var sx = pass == 0 ? Mathf.Clamp(x + j, 0, width - 1) : x;
                                var sy = pass == 1 ? Mathf.Clamp(y + j, 0, height - 1) : y;
                                v += from[(sy * width + sx) * 3 + c] * k[j + r];
                            }
                            to[(y * width + x) * 3 + c] = v;
                        }
            }
            return dst;
        }
    }
}
