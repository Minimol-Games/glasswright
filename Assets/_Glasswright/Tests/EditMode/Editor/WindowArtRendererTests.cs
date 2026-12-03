using System.IO;
using Glasswright.Bench.Rendering;
using Glasswright.Framework.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Glasswright.Editor.Tests
{
    /// <summary>
    /// D13 · a arte do vitral desenhada pela Unity contra a do HTML (j1), em Tests/Golden/bench-art (400 px no lado
    /// maior, tirada por Tools/extract/extract-bench-art.mjs). A paridade é por média: filtro do padrão, juntas dos
    /// traços e borda do antisserrilhado diferem um pouco do canvas (Docs/desvios.md, D13).
    /// </summary>
    public sealed class WindowArtRendererTests
    {
        private const string GoldenDir = "Assets/_Glasswright/Tests/Golden/bench-art";
        private const string CatalogPath = "Assets/_Glasswright/Data/StainedGlassCatalog.asset";
        private const string StylePath = "Assets/_Glasswright/Art/Materials/Bench/WindowArtStyle.asset";
        private const double GoldenSide = 400;

        // Diferença média por canal (0–255) e fração de pixels a até 8 níveis do HTML. A 400 px a borda do
        // antisserrilhado pesa mais: o V04 aceso (joias e pintado em áreas pequenas) fica perto de 89% e o V10 aceso
        // (losangos e pontos de menos de 1 px nos fundos) perto de 86%. A média continua perto de 1 nível.
        private const double MaxMeanDifference = 3.0;
        private const double MinCloseFraction = 0.83;

        private WindowArtRenderer _renderer;
        private StainedGlassCatalog _catalog;

        [OneTimeSetUp]
        public void SetUp()
        {
            _catalog = AssetDatabase.LoadAssetAtPath<StainedGlassCatalog>(CatalogPath);
            _renderer = new WindowArtRenderer(AssetDatabase.LoadAssetAtPath<WindowArtStyle>(StylePath));
        }

        [OneTimeTearDown]
        public void TearDown() => _renderer.Dispose();

        [TestCase("B01", true), TestCase("B01", false)]
        [TestCase("V01", true), TestCase("V01", false)]
        [TestCase("V04", true), TestCase("V04", false)]
        [TestCase("V08", true), TestCase("V08", false)]
        [TestCase("V10", true), TestCase("V10", false)]
        public void Render_GoldenWindow_MatchesTheHtmlArt(string id, bool lit)
        {
            var expected = LoadGolden(id, lit);
            var glass = _catalog.Get(id);
            var actual = Read(_renderer.Render(glass, GoldenSide / System.Math.Max(glass.Width, glass.Height), lit));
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
                var report = $"{id} {(lit ? "aceso" : "apagado")}: média {mean:F2}, perto {fraction:P1}, vazados {leaks}";
                Assert.LessOrEqual(mean, MaxMeanDifference, "diferença média por canal · " + report);
                Assert.GreaterOrEqual(fraction, MinCloseFraction, "fração de pixels perto do HTML · " + report);
                Assert.LessOrEqual(leaks, e.Length / 500, "pixels pintados fora da silhueta · " + report);
                Assert.Pass(report);
            }
            finally
            {
                Object.DestroyImmediate(expected);
                Object.DestroyImmediate(actual);
            }
        }

        private static Texture2D LoadGolden(string id, bool lit)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            tex.LoadImage(File.ReadAllBytes($"{GoldenDir}/{id}-{(lit ? "aceso" : "apagado")}.png"));
            return tex;
        }

        private static Texture2D Read(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, true);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            rt.Release();
            Object.DestroyImmediate(rt);
            return tex;
        }
    }
}
