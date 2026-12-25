using Glasswright.Core.House;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C17 · o título na capa do disco (HTML: GWenvExtra e GWL8env).</summary>
    public sealed class SleeveTitleTests
    {
        [TestCase("Valsa das Sete", "Valsa\ndas Sete")]
        [TestCase("Os Pássaros da Manhã", "Os Pássaros\nda Manhã")]
        [TestCase("Barcarola", "Barcarola")]
        public void Balanced_SplitsInTheMostEvenPlace(string title, string expected) =>
            Assert.AreEqual(expected, SleeveTitle.Balanced(title));

        [TestCase("Noturno em Ré", "Noturno em\nRé")]
        [TestCase("Barcarola", "Barcarola")]
        public void Halved_GivesTheExtraWordToTheFirstLine(string title, string expected) =>
            Assert.AreEqual(expected, SleeveTitle.Halved(title));
    }
}
