using System;
using Glasswright.Core.Characters;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Framework.Picking;
using Glasswright.Framework.Reading;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // F02, C03, C18 · o Sr. Tobin no pátio e as batidas na porta da loja, de manhã (HTML: GWFIG.tobinPresente, NV.vidTobin
    // e GWbatida).
    public sealed partial class HouseBootstrap
    {
        // HTML: a folha da porta tem 2,35 m; uma figura de 1,7 m ficava pequena nela (v9 G-22).
        private const float HeightAtTheDoor = 1.96f;

        [Header("Visitas da casa (C18)")]
        [Tooltip("As três falas do Sr. Tobin quando traz vidro (HTML: tobin.chega1 a 3).")]
        [SerializeField] private LocalizedString[] _tobinArrives = new LocalizedString[VisitorRules.TobinArrivalLines];

        [Tooltip("A batida do Sr. Pell (GWt 7fb9844d).")]
        [SerializeField] private LocalizedString _postmanKnocks;

        [Tooltip("O Sr. Pell se apresenta, depois da carta da Ada (HTML: NV.carteiro).")]
        [SerializeField] private LocalizedString _postmanHello;

        [Tooltip("A legenda da carta que ele trouxe (GWt 1a1bee2c).")]
        [SerializeField] private LocalizedString _newLetter;

        [Tooltip("Segundos das batidas antes de ele se apresentar (HTML: Bt(1.2)).")]
        [SerializeField] private float _helloDelay = 1.2f;

        [Tooltip("Segundos entre a manhã começar e o Sr. Tobin falar (HTML: Bt(0.5)).")]
        [SerializeField] private float _tobinDelay = 0.5f;

        [Tooltip("Segundos das três batidas antes de o Sr. Pell falar (HTML: Bt(0.8)).")]
        [SerializeField] private float _knockDelay = 0.8f;

        [Tooltip("Segundos que o Sr. Tobin ainda fica no pátio depois da descarga (HTML: NV.tobinFica).")]
        [SerializeField] private float _tobinLingers = 4.5f;

        private float _tobinStaysUntil = float.NegativeInfinity;
        private float? _postmanAt;

        private Transform YardSpot => _house.Find(RoomIds.Yard).VisitorSpot;

        // A presença fixa do Sr. Tobin: entra e sai do pátio com a carga (HTML: GWFIG.tick).
        private void SyncTobin()
        {
            if (Navigation == null || Navigation.Current != RoomIds.Yard || Navigation.Screen != null) return;
            var there = !CartLeftToday && (VisitorRules.TobinInTheYard(State) || Time.unscaledTime < _tobinStaysUntil);
            if (there && _characters.Current == null) ShowTobin();
            else if (!there && _characters.Current != null && !(Reading.Active is { InBalloon: true })) _characters.Hide();
        }

        // Lida a carta da Ada, o Sr. Pell bate à porta na volta à loja e traz a da Lucy (HTML: NV.carteiro). Com a loja
        // ocupada, ele espera; até bater, o save ainda deve a visita.
        private void WatchFirstPostman()
        {
            if (State == null || !MailFlow.FirstPostmanDue(State) || !DoorIsFree())
            {
                _postmanAt = null;
                return;
            }
            _postmanAt ??= Time.unscaledTime + _helloDelay;
            if (Time.unscaledTime < _postmanAt.Value) return;
            _postmanAt = null;
            MailFlow.FirstPostman(State, _content);
            RefreshMarker();
            AtTheDoor(CharacterId.Pell, Quoted(_postmanHello), () => ShowPlain(Text(_newLetter)));
        }

        private void AtTheDoor(CharacterId visitor, string line, Action then)
        {
            _characters.SetHour(_house.Hour);
            _characters.Show(visitor, CharacterExpression.Smile, _house.Find(RoomIds.Shop).VisitorSpot, HeightAtTheDoor);
            SayInBalloon(Plain(line), CharacterExpression.Smile, last: true, () =>
            {
                _characters.Hide();
                then();
            });
        }

        private void ShowTobin()
        {
            _characters.SetHour(_house.Hour);
            _characters.Show(CharacterId.Tobin, CharacterExpression.Smile, YardSpot);
        }

        /// <summary>Uma fala do Sr. Tobin no pátio, sorrindo (HTML: Oe.portrait("transportador") e Oe.say).</summary>
        private void TobinSays(string text, bool last = false, Action then = null)
        {
            ShowTobin();
            SayInBalloon(Plain(text), CharacterExpression.Smile, last, then);
        }

        // HTML: a charrete carregada, vista de perto: ele fala, e depois do clique fica a legenda da carga.
        private void TobinAtTheCart(Hotspot cart, Action caption) =>
            TobinSays(Quoted(_tobinArrives[VisitorRules.TobinLineAtTheCart(State)]), last: true, () =>
            {
                if (_house.Zoomed == cart) caption();
            });

        // De manhã, quem bate à porta fala, e o resto da manhã espera o clique. Com a casa ocupada, ninguém bate.
        private async Awaitable AnswerTheDoor()
        {
            if (!DoorIsFree() || VisitorRules.AnswerTheDoor(State) is not { } visitor)
            {
                ShowGazette(ShowMorningCaption);
                return;
            }
            try
            {
                await Awaitable.WaitForSecondsAsync(visitor == CharacterId.Tobin ? _tobinDelay : _knockDelay, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (!DoorIsFree())
            {
                ShowGazette(ShowMorningCaption);
                return;
            }
            var line = visitor == CharacterId.Tobin ? _tobinArrives[VisitorRules.TobinLineAtTheDoor(State)] : _postmanKnocks;
            AtTheDoor(visitor, Quoted(line), () => _ = GoOnWithTheMorning());
        }

        // A camada da fala sai no quadro seguinte; antes disso a casa ainda não está livre para a legenda.
        private async Awaitable GoOnWithTheMorning()
        {
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            ShowGazette(ShowMorningCaption);
        }

        private bool DoorIsFree() => Navigation.Current == RoomIds.Shop && HouseIsFree();

        private string Quoted(LocalizedString line) => "\u201C" + Text(line) + "\u201D";

        private LocalizedString Plain(string text) =>
            new LocalizedString(_plainText.TableReference, _plainText.TableEntryReference) { Arguments = new object[] { text } };
    }
}
