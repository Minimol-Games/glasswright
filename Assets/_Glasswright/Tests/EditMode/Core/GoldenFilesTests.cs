using System.IO;
using NUnit.Framework;

namespace Glasswright.Core.Tests
{
    /// <summary>
    /// Os valores dourados (gerados por Tools/extract/extract-golden.mjs) existem e têm casos.
    /// Os testes de cada regra do Core (Fase 1) leem estes arquivos.
    /// </summary>
    public sealed class GoldenFilesTests
    {
        private const string GoldenDir = "Assets/_Glasswright/Tests/Golden";

        [TestCase("house-geometry")]
        [TestCase("calendar")]
        [TestCase("glass")]
        [TestCase("gallery")]
        [TestCase("payment")]
        [TestCase("titles")]
        [TestCase("pieces")]
        public void GoldenFile_Exists_HasCases(string name)
        {
            var path = Path.Combine(GoldenDir, name + ".json");
            Assert.IsTrue(File.Exists(path), $"Dourado ausente: {path}. Rode Tools/extract/extract-golden.mjs.");

            var text = File.ReadAllText(path);
            StringAssert.Contains("\"source\"", text);
            StringAssert.Contains("\"cases\"", text);
            StringAssert.DoesNotContain("\"error\"", text, "O HTML lançou erro ao gerar este dourado.");
        }
    }
}
