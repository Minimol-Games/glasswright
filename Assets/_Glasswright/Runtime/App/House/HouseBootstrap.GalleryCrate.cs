using System;
using Glasswright.Core.Calendar;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using Glasswright.Framework.Picking;
using Glasswright.Framework.Reading;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // B09/C15 · o caixote da galeria no pátio e o despacho para Bath, que encerra o dia (HTML: NV.galCaixote, NV.galCarroca,
    // NV.galDespachar).
    public sealed partial class HouseBootstrap
    {
        private const int TobinBathLines = 3;

        [Header("Caixote da galeria e despacho para Bath (B09, C15)")]
        [Tooltip("Os textos, na ordem do GalleryCrateText.")]
        [SerializeField] private LocalizedString[] _galleryCrateTexts = new LocalizedString[0];

        // HTML: NV.galStation, o caixote e a charrete.
        private bool TryGalleryYard(Hotspot h)
        {
            var board = State.ActiveBoard;
            if (board == null || board.Stage == BoardStage.Card || Navigation.Current != RoomIds.Yard) return false;
            var station = _house.Current.StationId(h);
            if (station == CrateYardStation)
            {
                if (GalleryFlow.OrderWaitsForTheCrate(State))
                {
                    ShowPlain(GalleryCrate(GalleryCrateText.OrderWaits, ClientNames.First(OrderClient(State.CurrentOrder))));
                    return true;
                }
                GalleryFlow.Pack(State);
                ShowPlain(GalleryCrate(GalleryCrateText.Packed));
                RefreshMarker();
                return true;
            }
            if (station != CartStation || !GalleryFlow.CanShip(State)) return false;
            if (State.Panels == PanelsLocation.Cart)
                ShowPlain(GalleryCrate(GalleryCrateText.CartHasOrder, ClientNames.First(OrderClient(State.CurrentOrder))));
            else AskToSendToBath();
            return true;
        }

        private void AskToSendToBath()
        {
            if (_confirm == null || _confirm.Shown) return;
            _confirmLayer ??= Owner.Open(InputLayer.Confirm);
            _confirm.Closed -= OnConfirmClosed;
            _confirm.Closed += OnConfirmClosed;
            _confirm.Show(GalleryCrate(GalleryCrateText.AskToSend), GalleryCrate(GalleryCrateText.Send), SendToBath,
                GalleryCrate(GalleryCrateText.NotYet), null);
        }

        // HTML: a fala do Sr. Tobin, o vale no correio de amanhã, a legenda e NV.virarDia("galeria"), cada um depois do clique.
        private void SendToBath()
        {
            var line = GalleryCrateText.TobinFirst + State.GalleryShipments % TobinBathLines;
            _bathCrateLoaded = true;
            TobinSays("\u201C" + BathText(line) + "\u201D", last: true, () =>
            {
                _bathCrateLoaded = false;
                if (GalleryFlow.Ship(State) != ShipResult.Shipped) return;
                _cartLeftOn = State.Day;
                RefreshMarker();
                SayModal(BathText(GalleryCrateText.Sent), TurnDay);
            });
        }

        private void SayModal(string text, Action then)
        {
            var body = new LocalizedString(_plainText.TableReference, _plainText.TableEntryReference) { Arguments = new object[] { text } };
            Reading.Open(new ReadingText { Kind = ReadingKind.Caption, Modal = true, Body = body, OnAdvance = then },
                Time.realtimeSinceStartupAsDouble);
        }

        // Na sexta, "amanhã" é a segunda (HTML: GWv8 → NV.fds).
        private string BathText(GalleryCrateText text) => WeekendWording.Apply(GalleryCrate(text), Language, State.Day);

        private string GalleryCrate(GalleryCrateText text, params object[] args) => At(_galleryCrateTexts, (int)text, args);
    }
}
