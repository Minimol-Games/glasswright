using System.Collections.Generic;
using System.IO;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Tests.Bench;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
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
        private const string PieceGoldenDir = "Assets/_Glasswright/Tests/Golden/piece-sprites";
        private const string BackGoldenDir = "Assets/_Glasswright/Tests/Golden/piece-backs";
        private const string StripGoldenDir = "Assets/_Glasswright/Tests/Golden/lead-strips";
        private const string EffectGoldenDir = "Assets/_Glasswright/Tests/Golden/piece-effects";
        private const string CatalogPath = "Assets/_Glasswright/Data/StainedGlassCatalog.asset";
        private const string StylePath = "Assets/_Glasswright/Art/Materials/Bench/WindowArtStyle.asset";
        private const double GoldenSide = 400;

        // Diferença média por canal (0–255) e fração de pixels a até 8 níveis do HTML. A 400 px a borda do
        // antisserrilhado pesa mais: o V04 aceso (joias e pintado em áreas pequenas) fica perto de 89% e o V10 aceso
        // (losangos e pontos de menos de 1 px nos fundos) perto de 86%. A média continua perto de 1 nível.
        private const double MaxMeanDifference = 3.0;
        private const double MinCloseFraction = 0.83;

        // Sprites e versos: diferença média do canal maior e fração a até 8 níveis, depois de borrar 1,5 px. O
        // reamostrado do drawImage no Chrome muda um pouco de uma sessão do navegador para outra; com 1,5 px o V04
        // aceso (o de mais bordas de corte) fica perto de 2–3 e acima de 93% com qualquer das duas versões vistas.
        private const double PieceBlur = 1.5;
        private const double PieceMaxMeanDifference = 4.0;
        private const double PieceMinCloseFraction = 0.9;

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
            ArtComparison.AssertClose(expected, actual, $"{id} {(lit ? "aceso" : "apagado")}", MaxMeanDifference,
                MinCloseFraction);
        }

        [TestCase("V04-classico-108", true), TestCase("V04-classico-108", false)]
        [TestCase("V02-chumbo-0", true), TestCase("V02-chumbo-0", false)]
        [TestCase("V08-estrutura-0", true), TestCase("V08-estrutura-0", false)]
        public void RenderPieces_GoldenCase_MatchesTheHtmlSprites(string name, bool lit)
        {
            // Tests/Golden/piece-sprites: os sprites das peças (a6/gw10_a6) desenhados no lugar. O HTML desenha a arte
            // no sprite e o sprite na mesa em posição fracionária (reamostra, borra ~1 px) e deixa entre as peças uma
            // fresta semitransparente do antisserrilhado de cada recorte; a Unity desenha tudo de uma vez na grade da
            // arte (Docs/desvios.md, D13). Por isso a cor é comparada borrada e só onde as duas imagens são opacas.
            var (glass, kind, pieces, quality) = GoldenCase(name);
            var label = $"{name} {(lit ? "aceso" : "apagado")}";
            var expected = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            expected.LoadImage(File.ReadAllBytes($"{PieceGoldenDir}/{label.Replace(' ', '-')}.png"));
            var actual = Read(_renderer.RenderPieces(glass, kind, pieces, quality, lit));
            ArtComparison.AssertCloseOpaque(expected, actual, label, PieceBlur, PieceMaxMeanDifference,
                PieceMinCloseFraction);
        }

        [Test]
        public void RenderPieces_HighContrast_AddsAWhiteRimToEachPiece()
        {
            // HTML: a6, nt. O branco puro só aparece com a opção.
            var (glass, kind, pieces, quality) = GoldenCase("V04-classico-108");
            int White(bool on) => Read(_renderer.RenderPieces(glass, kind, pieces, quality, false, on)).GetPixels32()
                .Count(c => c.a > 250 && c.r > 245 && c.g > 245 && c.b > 245);
            var off = White(false);
            Assert.Greater(White(true), off + 5000);
        }

        [TestCase("V04-classico-108", true), TestCase("V04-classico-108", false)]
        [TestCase("V02-chumbo-0", true), TestCase("V02-chumbo-0", false)]
        [TestCase("V08-estrutura-0", true), TestCase("V08-estrutura-0", false)]
        public void RenderPieceBacks_GoldenCase_MatchesTheHtmlBacks(string name, bool lit)
        {
            // Tests/Golden/piece-backs: o verso de cada peça (f9) desenhado no lugar, com o grão da mesma semente.
            // Mesma comparação dos sprites: o HTML reamostra o verso (e o grão) em posição fracionária.
            var (glass, kind, pieces, quality) = GoldenCase(name);
            var label = $"{name} {(lit ? "aceso" : "apagado")}";
            var expected = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            expected.LoadImage(File.ReadAllBytes($"{BackGoldenDir}/{label.Replace(' ', '-')}.png"));
            var front = _renderer.RenderPieces(glass, kind, pieces, quality, lit);
            try
            {
                var actual = Read(_renderer.RenderPieceBacks(front, glass, pieces, quality));
                ArtComparison.AssertCloseOpaque(expected, actual, label, PieceBlur, PieceMaxMeanDifference,
                    PieceMinCloseFraction);
            }
            finally
            {
                front.Release();
                Object.DestroyImmediate(front);
            }
        }

        [TestCase("V08-estrutura-0"), TestCase("V04-estrutura-0")]
        public void RenderLeadStrips_GoldenCase_MatchesTheHtmlSheet(string name)
        {
            // Tests/Golden/lead-strips: os sprites das tiras de chumbo (a6) na folha, em px inteiros. Como o sprite
            // fica na mesma fração de pixel do canvas, a comparação é direta, sem borrar.
            var file = Golden.File("lead-strips");
            var c = file["cases"]![name]!;
            var sheet = file["sheet"]!;
            Assert.AreEqual((int)sheet["width"]!, WindowArtRenderer.StripSheetWidth, "largura da folha do golden");
            Assert.AreEqual((int)sheet["gap"]!, WindowArtRenderer.StripSheetGap, "folga da folha do golden");
            var panels = ((JArray)c["strips"]!).Select(LeadStripLayoutTests.PanelFrom).ToList();
            var expected = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            expected.LoadImage(File.ReadAllBytes($"{StripGoldenDir}/{name}.png"));
            var actual = Read(_renderer.RenderLeadStrips(_catalog.Get(name.Split('-')[0]), panels,
                (double)file["quality"]!, out _));
            ArtComparison.AssertClose(expected, actual, name, MaxMeanDifference, MinCloseFraction);
        }

        private static IEnumerable<TestCaseData> EffectCases() =>
            new[] { "V04-classico-108", "V08-estrutura-0" }.SelectMany(c =>
                PieceEffectLayoutTests.Effects.Keys.Select(e => new TestCaseData(c, e)));

        [TestCaseSource(nameof(EffectCases))]
        public void RenderPieceEffects_GoldenCase_MatchesTheHtmlSheet(string name, string effect)
        {
            // Tests/Golden/piece-effects: o canvas de cada peça (ct, gwSombraC, gwSilueta, lt, Hc) no seu slot. A
            // fonte é a arte das peças da Unity (RenderPieces), não o sprite do HTML; o desfoque e a meia resolução
            // apagam quase toda a diferença, o resto é a borda do recorte (Docs/desvios.md, D13).
            var sheet = Golden.File("piece-effects")["sheet"]!;
            Assert.AreEqual((int)sheet["width"]!, WindowArtRenderer.EffectSheetWidth, "largura da folha do golden");
            Assert.AreEqual((int)sheet["gap"]!, WindowArtRenderer.EffectSheetGap, "folga da folha do golden");
            var (glass, kind, pieces, quality) = GoldenCase(name);
            var expected = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            expected.LoadImage(File.ReadAllBytes($"{EffectGoldenDir}/{name}-{effect}.png"));
            var front = _renderer.RenderPieces(glass, kind, pieces, quality, true);
            try
            {
                var actual = Read(_renderer.RenderPieceEffects(front, glass, pieces, quality,
                    PieceEffectLayoutTests.Effects[effect], out _));
                ArtComparison.AssertClose(expected, actual, $"{name} {effect}", MaxMeanDifference, MinCloseFraction);
            }
            finally
            {
                front.Release();
                Object.DestroyImmediate(front);
            }
        }

        [Test]
        public void RenderBloom_GoldenCase_MatchesFtqBloom()
        {
            // Tests/Golden/piece-effects/<caso>-bloom.png: o ftq_bloom sobre os sprites acesos no lugar; aqui sobre a
            // arte acesa das peças, a camada do vidro da Unity.
            var name = (string)Golden.File("piece-effects")["bloom"]!["case"]!;
            var (glass, kind, pieces, quality) = GoldenCase(name);
            var expected = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            expected.LoadImage(File.ReadAllBytes($"{EffectGoldenDir}/{name}-bloom.png"));
            var front = _renderer.RenderPieces(glass, kind, pieces, quality, true);
            try
            {
                var actual = Read(_renderer.RenderBloom(front));
                ArtComparison.AssertClose(expected, actual, $"{name} bloom", MaxMeanDifference, MinCloseFraction);
            }
            finally
            {
                front.Release();
                Object.DestroyImmediate(front);
            }
        }

        private (StainedGlass glass, CutKind kind, List<CutPiece> pieces, double quality) GoldenCase(string name)
        {
            var file = Golden.File("piece-sprites");
            var parts = name.Split('-');
            var kind = parts[1] switch
            {
                "classico" => CutKind.Classic,
                "chumbo" => CutKind.Lead,
                "estrutura" => CutKind.Structure,
                _ => CutKind.Radial,
            };
            var pieces = ((JArray)file["cases"]![name]!["pieces"]!).Select(PieceSpriteLayoutTests.PieceFrom).ToList();
            return (_catalog.Get(parts[0]), kind, pieces, (double)file["quality"]!);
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
