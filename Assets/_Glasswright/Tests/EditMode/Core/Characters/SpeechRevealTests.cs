using Glasswright.Core.Characters;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Characters
{
    /// <summary>F03 · a fala com só as primeiras letras à vista (HTML: GWJUICE.digita e F.balao).</summary>
    public sealed class SpeechRevealTests
    {
        [TestCase("“Olá!”", ExpectedResult = 6)]
        [TestCase("Um <b>vidro</b> azul", ExpectedResult = 13)]
        [TestCase("2 < 3", ExpectedResult = 5)]
        [TestCase("", ExpectedResult = 0)]
        public int Length_CountsLettersAndNotTags(string text) => SpeechReveal.Length(text);

        [TestCase(0, ExpectedResult = "<alpha=#00>Um <b>vidro</b> azul")]
        [TestCase(4, ExpectedResult = "Um <b>v<alpha=#00>idro</b> azul")]
        [TestCase(13, ExpectedResult = "Um <b>vidro</b> azul")]
        public string Show_HidesTheRestWithoutCuttingIt(int visible) => SpeechReveal.Show("Um <b>vidro</b> azul", visible);
    }
}
