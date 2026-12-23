using Glasswright.Core.House;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>O primeiro nome do cliente (HTML: NV.primeiro). C01.</summary>
    public sealed class ClientNamesTests
    {
        [TestCase("Lucy Bunting", "Lucy")]
        [TestCase("Irene Pascoe", "Irene")]
        [TestCase("Família Ellery", "Família")]
        [TestCase("The Ellery family", "The Ellery family")]
        [TestCase("La familia Ellery", "La familia Ellery")]
        [TestCase("Los Treloar", "Los Treloar")]
        [TestCase("Helen", "Helen")]
        [TestCase("", "")]
        public void First_IsTheFirstWordUnlessItIsAnArticle(string name, string first) =>
            Assert.AreEqual(first, ClientNames.First(name));
    }
}
