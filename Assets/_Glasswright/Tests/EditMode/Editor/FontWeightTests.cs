using System.IO;
using NUnit.Framework;

namespace Glasswright.Editor.Tests
{
    /// <summary>
    /// O peso da letra das telas: o que o navegador calcula no HTML (getComputedStyle). O HTML só traz a DM Sans em 400,
    /// 500 e 700, e o 600 usa a de 700.
    /// </summary>
    public sealed class FontWeightTests
    {
        [TestCase("Hud/HudStatus", ".gw-status__pill", "DMSans-700", TestName = "Font_01_HudStatus", Description = "HTML: b:after \" xelins\", 600")]
        [TestCase("Hud/HudStatus", ".gw-status__date-text", "DMSans-400", TestName = "Font_02_HudStatus", Description = "HTML: #gwDatePill e #gwPauseBtn, 400")]
        [TestCase("Hud/HudControls", ".gw-pill,\n.gw-back", "DMSans-700", TestName = "Font_03_HudControls", Description = "HTML: .pill, 600")]
        [TestCase("Hud/Captions", ".gw-caption__hint", "DMSans-700", TestName = "Font_04_Captions", Description = "HTML: .gwDica, 600")]
        [TestCase("Hud/Pause", ".gw-pausa__botao", "DMSans-700", TestName = "Font_05_Pause", Description = "HTML: #gwPause button, 600")]
        [TestCase("Hud/Pause", ".gw-pausa__ajuda", "DMSans-400", TestName = "Font_06_Pause", Description = "HTML: #gwHelp, 400")]
        [TestCase("Paper/Notebook", ".gw-cad__pilula-texto", "CormorantGaramond-600", TestName = "Font_07_Notebook", Description = "HTML: button.pill, Georgia 500")]
        [TestCase("Paper/Notebook", ".gw-cad__aba-sub", "DMSans-500", TestName = "Font_08_Notebook", Description = "HTML: .tb small, 500")]
        [TestCase("Paper/Notebook", ".gw-cad__caixa--cab > Label", "DMSans-400", TestName = "Font_09_Notebook", Description = "HTML: th, 400")]
        [TestCase("Paper/Notebook", ".gw-cad__na-lata", "CormorantGaramond-600", TestName = "Font_17_Notebook", Description = "HTML: .lata small, Georgia 400")]
        [TestCase("Paper/GalleryFolder", ".gw-pasta__corte-nome", "DMSans-400", TestName = "Font_10_GalleryFolder", Description = "HTML: .gw-corte span, 400")]
        [TestCase("Paper/GalleryFolder", ".gw-pasta__bilhete", "DMSans-700", TestName = "Font_18_GalleryFolder", Description = "HTML: .gw-livre-sub, 600")]
        [TestCase("Paper/GalleryFolder", ".gw-pasta__pecas", "DMSans-500", TestName = "Font_11_GalleryFolder", Description = "HTML: .chip span, 500")]
        [TestCase("Paper/GalleryFolder", ".gw-pasta__tamanho--on .gw-pasta__pecas,\n.gw-pasta__tamanho--on .gw-pasta__preco", "DMSans-700", TestName = "Font_12_GalleryFolder", Description = "HTML: .chip.ativo, 700")]
        [TestCase("Paper/GalleryFolder", ".gw-pasta__vidro", "DMSans-400", TestName = "Font_13_GalleryFolder", Description = "HTML: .gw103v, 400")]
        [TestCase("Paper/Gazette", ".gw-gazeta__dado", "DMSans-700", TestName = "Font_14_Gazette", Description = "HTML: .gw94Gz .dt, 600")]
        [TestCase("Paper/Ending", ".gw-fim__pular-texto", "CormorantGaramond-600", TestName = "Font_15_Ending", Description = "HTML: #gwFim button, Georgia 400")]
        [TestCase("Bench/BenchEnd", ".t06-fim__btn--primario", "DMSans-700", TestName = "Font_16_BenchEnd", Description = "HTML: .btn.primario, 700")]
        public void Font_OfTheClass_IsTheWeightOfTheHtml(string sheet, string selector, string font)
        {
            var text = "\n" + File.ReadAllText($"Assets/_Glasswright/UI/{sheet}.uss").Replace("\r\n", "\n");
            var start = text.IndexOf("\n" + selector + " {\n", System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0, selector);
            StringAssert.Contains($"/{font}-latin.ttf", text.Substring(start, text.IndexOf("\n}", start, System.StringComparison.Ordinal) - start));
        }
    }
}
