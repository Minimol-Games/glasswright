using System.IO;
using Glasswright.Editor.UI;
using NUnit.Framework;

namespace Glasswright.Editor.Tests
{
    /// <summary>H · as folhas do tamanho do texto acompanham as folhas das telas.</summary>
    public sealed class TextSizeSheetsTests
    {
        [TestCase(125)]
        [TestCase(150)]
        [TestCase(175)]
        [TestCase(200)]
        public void Sheet_OnDisk_MatchesTheScreens(int percent) => Assert.AreEqual(
            TextSizeSheets.Build(percent), File.ReadAllText(TextSizeSheets.PathOf(percent)).Replace("\r\n", "\n"),
            "rode Glasswright/UI/Generate Text Size Sheets");

        [Test]
        public void Build_HouseCaption_GrowsLetterAndBox()
        {
            var sheet = TextSizeSheets.Build(150);
            StringAssert.Contains(".gw-texto .gw-caption__text {\n    font-size: 30px;", sheet);
            StringAssert.Contains(".gw-texto .gw-caption {\n    max-width: 1080px;", sheet);
        }

        [Test]
        public void Build_Bench_GrowsOnlyTheLetter()
        {
            var sheet = TextSizeSheets.Build(200);
            StringAssert.Contains(".gw-texto .gw-op__", sheet);
            StringAssert.DoesNotContain("gw-figure", sheet);
        }

        [Test]
        public void Build_SolderClasses_StayInsideTheSolderScreen()
        {
            var sheet = TextSizeSheets.Build(125);
            StringAssert.Contains(".gw-texto .gw-solda .gw-dicas Label", sheet);
            StringAssert.DoesNotContain(".gw-texto .gw-dicas Label", sheet);
        }

        [Test]
        public void Build_NotebookPage_GrowsLessThanTheText()
        {
            StringAssert.Contains(".gw-texto .gw-cad__folha .gw-cad__h2 {", TextSizeSheets.Build(200));
            StringAssert.Contains("font-size: 59.5px;", TextSizeSheets.Build(200), "34 px × 1,75 (HTML: zL8)");
            StringAssert.DoesNotContain(".gw-texto .gw-cad__titulo", TextSizeSheets.Build(200), "a barra do alto fica");
        }

        [Test]
        public void Build_PrintLettering_KeepsItsOwnSizeInsideThePapers() =>
            StringAssert.Contains(".gw-texto.gw-forma .gw-cad__folha .gw-cad__lapis {\n    font-size: 29.6px;", TextSizeSheets.Build(200), "16,9 px × 1,75");

        [Test]
        public void Build_WhatDoesNotFit_StopsAtItsCap()
        {
            StringAssert.Contains(".gw-texto .gw-balloon__text {\n    font-size: 42px;", TextSizeSheets.Build(200), "28 px × 1,5");
            StringAssert.Contains(".gw-texto .gw-balloon__text {\n    font-size: 35px;", TextSizeSheets.Build(125));
        }
    }
}
