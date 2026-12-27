using System;
using Glasswright.Characters;
using Glasswright.Core.Characters;
using Glasswright.Framework.Reading;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // F01–F03 · os personagens no cenário: quem está em cena e as falas no balão (HTML: Oe.portrait e Oe.say).
    public sealed partial class HouseBootstrap
    {
        [Header("Personagens (F01–F03)")]
        [SerializeField] private CharacterStageView _characters;

        internal CharacterStageView Characters => _characters;

        private void InitCharacters() => _characters.Init(Reading, () => _captions.HintText);

        // HTML: Oe.portrait(visOf().pt, ex), a figura no lugar da que havia no cômodo (H.fig).
        private void ShowClient(string orderId, CharacterExpression expression)
        {
            _characters.SetHour(_house.Hour);
            _characters.Show(ClientCues.Client(orderId), expression, VisitRoom.ClientSpot);
        }

        // HTML: Oe.say(texto, …, ex, fim, { ultima }).
        private void SayInBalloon(LocalizedString body, CharacterExpression expression, bool last, Action then = null)
        {
            _characters.SetExpression(expression);
            Reading.Open(new ReadingText
            {
                Kind = ReadingKind.Dialogue,
                Body = body,
                InBalloon = true,
                Typewriter = _characters.Speak(body),
                Last = last,
                OnAdvance = then,
            }, Time.realtimeSinceStartupAsDouble);
        }
    }
}
