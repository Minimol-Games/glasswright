using Glasswright.Core.Options;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Glasswright.Editor.Tests
{
    /// <summary>A08 · os símbolos da PlayStation saem de uma fonte nossa em toda tela, sem depender da do sistema.</summary>
    public sealed class PadSymbolsFontTests
    {
        [TestCase("PanelSettings_Confirm")]
        [TestCase("PanelSettings_Hud")]
        [TestCase("PanelSettings_Paper")]
        public void Panels_FallBackToThePadSymbols(string panel)
        {
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Glasswright/UI/" + panel + ".asset");
            Assert.IsNotNull(settings.textSettings, "o painel usa as configura\u00E7\u00F5es de texto do projeto");
            var fallback = settings.textSettings.fallbackFontAssets;
            foreach (var button in new[] { "A", "B", "X", "Y" })
            {
                var symbol = PadButtonNames.Of(PadFamily.PlayStation, button)[0];
                Assert.IsTrue(fallback.Exists(f => Supplies(f, symbol)), "U+" + ((int)symbol).ToString("X4"));
            }
        }

        // A lista de caracteres da fonte dinâmica é só um cache, que a Unity esvazia sozinha: vale o que o arquivo da fonte tem.
        static bool Supplies(FontAsset font, char symbol) =>
            font != null && font.sourceFontFile != null
            && FontEngine.LoadFontFace(font.sourceFontFile) == FontEngineError.Success
            && FontEngine.TryGetGlyphIndex(symbol, out var glyph) && glyph != 0;

        [Test]
        public void Font_KeepsItsSource_SoTheTextGeneratorUsesIt()
        {
            // Estática, sem o arquivo da fonte, o gerador de texto a ignora e desenha com a do sistema.
            var font = AssetDatabase.LoadAssetAtPath<FontAsset>("Assets/_Glasswright/Art/Fonts/PadSymbols.asset");
            Assert.AreEqual(AtlasPopulationMode.Dynamic, font.atlasPopulationMode);
            Assert.IsNotNull(font.sourceFontFile);
        }
    }
}
