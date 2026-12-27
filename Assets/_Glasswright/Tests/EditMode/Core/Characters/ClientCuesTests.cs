using Glasswright.Core.Characters;
using Glasswright.Core.House;
using NUnit.Framework;
using static Glasswright.Core.Characters.CharacterExpression;

namespace Glasswright.Core.Tests.Characters
{
    /// <summary>F01, F03 · quem recebe a visita, com que rosto e em que velocidade fala (HTML: VIS[eid].ex, GWcps).</summary>
    public sealed class ClientCuesTests
    {
        [TestCase("E01", CharacterId.Lucy, new[] { Worried, Worried, Smile }, Smile)]
        [TestCase("E02", CharacterId.Ellery, new[] { Smile, Worried, Smile }, Worried)]
        [TestCase("E05", CharacterId.Irene, new[] { Worried, Neutral, Smile }, Smile)]
        public void Visit_EachClient_HasTheFacesOfTheHtml(string order, CharacterId client, CharacterExpression[] talk, CharacterExpression story)
        {
            Assert.AreEqual(client, ClientCues.Client(order));
            for (var i = 0; i < VisitSession.ConversationLines; i++) Assert.AreEqual(talk[i], ClientCues.Talk(order, i), "fala " + i);
            Assert.AreEqual(story, ClientCues.Story(order));
        }

        [Test]
        public void TypingSpeed_Irene_IsSlower()
        {
            Assert.AreEqual(34, ClientCues.TypingSpeed(CharacterId.Irene));
            Assert.AreEqual(45, ClientCues.TypingSpeed(CharacterId.Lucy));
        }
    }
}
