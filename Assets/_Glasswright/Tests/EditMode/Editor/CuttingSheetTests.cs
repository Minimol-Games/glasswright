using System.Globalization;
using System.IO;
using Glasswright.Bench.Rendering;
using Glasswright.Core.Bench.Cuts;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Glasswright.Editor.Tests
{
    /// <summary>
    /// D02 · as folhas de vidro da mesa de corte contra as do HTML (textura), em Tests/Golden/cutting-sheets, tiradas por
    /// Tools/extract/extract-cutting-sheets.mjs. A comparação é a da arte do vitral (WindowArtRendererTests).
    /// </summary>
    public sealed class CuttingSheetTests
    {
        private const string GoldenDir = "Assets/_Glasswright/Tests/Golden/cutting-sheets";
        private const string StylePath = "Assets/_Glasswright/Art/Materials/Bench/WindowArtStyle.asset";
        private const double MaxMeanDifference = 3.0;
        private const double MinCloseFraction = 0.9;

        private WindowArtRenderer _renderer;

        [OneTimeSetUp]
        public void SetUp() =>
            _renderer = new WindowArtRenderer(AssetDatabase.LoadAssetAtPath<WindowArtStyle>(StylePath));

        [OneTimeTearDown]
        public void TearDown() => _renderer.Dispose();

        [TestCase("vermelhos-0-B8322E-300x200")]
        [TestCase("azuis-1-2F5FA8-300x200")]
        [TestCase("amarelos-0-E0A63A-108x300")]
        [TestCase("verdes-1-3F7A4A-108x300")]
        [TestCase("azuis-2-2F5FA8-108x300")]
        [TestCase("roxos-2-6B4A8C-54x54")]
        [TestCase("neutros-0-F0E6D2-40x24")]
        public void RenderCuttingSheet_GoldenSheet_MatchesTheHtml(string name)
        {
            var parts = name.Split('-');
            var size = parts[3].Split('x');
            int w = int.Parse(size[0], CultureInfo.InvariantCulture), h = int.Parse(size[1], CultureInfo.InvariantCulture);
            var expected = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            expected.LoadImage(File.ReadAllBytes($"{GoldenDir}/{name}.png"));

            var sheet = _renderer.RenderCuttingSheet(ColorFamilies.FromHtmlId(parts[0]), "#" + parts[2],
                int.Parse(parts[1], CultureInfo.InvariantCulture), w, h);
            ArtComparison.AssertClose(expected, Read(sheet), name, MaxMeanDifference, MinCloseFraction);
        }

        // Os bytes sRGB da folha, sem conversão, para a mesma textura linear do golden.
        private static Texture2D Read(RenderTexture sheet)
        {
            var before = RenderTexture.active;
            var copy = new Texture2D(sheet.width, sheet.height, TextureFormat.RGBA32, false, false);
            try
            {
                RenderTexture.active = sheet;
                copy.ReadPixels(new Rect(0, 0, sheet.width, sheet.height), 0, 0);
                copy.Apply();
                return copy;
            }
            finally
            {
                RenderTexture.active = before;
                sheet.Release();
                Object.DestroyImmediate(sheet);
            }
        }
    }
}
