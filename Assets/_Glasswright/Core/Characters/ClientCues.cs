using static Glasswright.Core.Characters.CharacterExpression;

namespace Glasswright.Core.Characters
{
    /// <summary>
    /// F01, F03 · quem recebe a visita em cada encomenda da cidade, a expressão de cada fala e a velocidade da
    /// digitação. HTML: VIS[eid].pt, VIS[eid].ex e Oe.say (GWcps).
    /// </summary>
    public static class ClientCues
    {
        /// <summary>Letras por segundo da digitação (HTML: GWJUICE.digita, 45 cps).</summary>
        public const double CharactersPerSecond = 45;

        /// <summary>A Irene fala mais devagar (HTML: GWid === "irene" ? 34 : 45).</summary>
        public const double IreneCharactersPerSecond = 34;

        private static readonly CharacterExpression[] LucyTalk = { Worried, Worried, Smile };
        private static readonly CharacterExpression[] ElleryTalk = { Smile, Worried, Smile };
        private static readonly CharacterExpression[] IreneTalk = { Worried, Neutral, Smile };

        /// <summary>O cliente da encomenda (HTML: visOf().pt; sem visita própria, a Lucy).</summary>
        public static CharacterId Client(string orderId) => orderId switch
        {
            "E02" => CharacterId.Ellery,
            "E05" => CharacterId.Irene,
            _ => CharacterId.Lucy,
        };

        /// <summary>A expressão de uma fala da conversa (HTML: v.ex.ante[i]).</summary>
        public static CharacterExpression Talk(string orderId, int line) => (Client(orderId) switch
        {
            CharacterId.Ellery => ElleryTalk,
            CharacterId.Irene => IreneTalk,
            _ => LucyTalk,
        })[line];

        /// <summary>A expressão ao falar do objeto de história (HTML: v.ex.hist).</summary>
        public static CharacterExpression Story(string orderId) => Client(orderId) == CharacterId.Ellery ? Worried : Smile;

        /// <summary>A velocidade da digitação de quem fala.</summary>
        public static double TypingSpeed(CharacterId id) => id == CharacterId.Irene ? IreneCharactersPerSecond : CharactersPerSecond;
    }
}
