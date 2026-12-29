using System;
using System.Collections.Generic;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Framework.Input;
using Glasswright.Framework.Reading;
using Glasswright.UI.Hud;
using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // B18, E13 · o fim da demo na loja: o último postal da Ada, a faixa "As seis janelas acesas", a cena das seis janelas e o
    // obrigado (HTML: NV.checkEnd, NV.cacoAntesDoFim, NV.cenaFinal e a tela D01).
    public sealed partial class HouseBootstrap
    {
        // O vitral da tela D01 (HTML: Z2.V10).
        private const string RoseWindow = "V10";

        [Header("Fim da demo (B18)")]
        [SerializeField] private EndingView _endingView;

        [Tooltip("Os textos, na ordem do EndingText.")]
        [SerializeField] private LocalizedString[] _endingTexts = new LocalizedString[0];

        [Tooltip("Segundos com a loja livre antes do postal e da faixa (HTML: Bt(1, …)).")]
        [SerializeField] private float _endingWait = 1;

        private float _shopFreeFor;
        private IDisposable _endingLayer;

        /// <summary>As telas do fim da demo (para os testes).</summary>
        internal EndingView EndingScreen => _endingView;

        // HTML: NV.checkEnd, ao entrar na loja; aqui também depois de ler o correio e de guardar o postal.
        private void WatchEnding()
        {
            if (_endingView == null || Navigation.Current != RoomIds.Shop || EndingFlow.Next(State, _content) == EndingStep.None
                || !HouseIsFree())
            {
                _shopFreeFor = 0;
                return;
            }
            _shopFreeFor += Time.unscaledDeltaTime;
            if (_shopFreeFor < _endingWait) return;
            _shopFreeFor = 0;
            Reading.Close(Time.realtimeSinceStartupAsDouble);
            if (EndingFlow.Next(State, _content) == EndingStep.Postcard) ShowFinalPostcard();
            else ShowEndingBanner();
        }

        private bool WithGamepad => Reading.LastVia == InputVia.Gamepad;

        private void ShowFinalPostcard()
        {
            _endingLayer = Owner.Open(InputLayer.Takeover);
            _endingView.ShowPostcard(EndingContent(), WithGamepad, () =>
            {
                EndingFlow.KeepPostcard(State);
                LeaveEnding(null);
            });
        }

        private void ShowEndingBanner()
        {
            EndingFlow.Finish(State);
            RefreshMarker();
            if (_banner == null)
            {
                ShowFinale();
                return;
            }
            OpenBanner();
            _captions.ShowScreenHint("");
            _banner.ShowText(Ending(EndingText.BannerTitle), Ending(EndingText.BannerBody), Ending(EndingText.BannerButton), () =>
            {
                ShowFinale();
                _bannerLayer?.Dispose();
                _bannerLayer = null;
            }, BannerPlace.LowStrip);
        }

        internal void ShowFinale()
        {
            _endingLayer ??= Owner.Open(InputLayer.Takeover);
            var windows = new List<EndingWindow>();
            foreach (var id in _content.OrderSequence)
            {
                var glass = OrderGlass(id);
                windows.Add(new EndingWindow
                {
                    Picture = WindowPicture(id),
                    Size = new Vector2((float)glass.Width, (float)glass.Height),
                    Glow = GlowOf(id),
                    Title = OrderTitle(id),
                    Client = OrderClient(id).Split(',')[0],
                });
            }
            _endingView.ShowFinale(EndingContent(), windows, WithGamepad, ShowThanks);
        }

        private void ShowThanks() => _endingView.ShowThanks(EndingContent(), GlassPicture(RoseWindow), WithGamepad,
            () => LeaveEnding(OpenFolder), () => LeaveEnding(null));

        // A camada sai no quadro seguinte, para a tecla que fechou a tela não chegar à casa.
        private async void LeaveEnding(Action then)
        {
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            _endingLayer?.Dispose();
            _endingLayer = null;
            then?.Invoke();
        }

        // HTML: --c, a cor da primeira família da encomenda na repartição do vidro (NV.VIDSPLIT).
        private Color GlowOf(string orderId)
        {
            foreach (var family in _content.GlassNeed(orderId).Families) return FamilyColor(family);
            return Color.gray;
        }

        private Color FamilyColor(string family)
        {
            var i = Array.IndexOf(GlassFlow.Families, family);
            return i >= 0 && i < _glassFamilyColors.Length ? _glassFamilyColors[i] : Color.gray;
        }

        private EndingTexts EndingContent() => new EndingTexts
        {
            PostcardHeader = Ending(EndingText.PostcardHeader),
            PostcardPlace = Ending(EndingText.PostcardPlace),
            PostcardBody = Ending(EndingText.PostcardBody),
            PostcardSignature = Ending(EndingText.PostcardSignature),
            Postmark = Ending(EndingText.Postmark),
            PostcardAddress = Ending(EndingText.PostcardAddress),
            PostcardButton = Ending(EndingText.PostcardButton),
            FinaleHeading = Ending(EndingText.FinaleHeading),
            FinalePhrase = Ending(EndingText.FinalePhrase),
            // A tecla entra na tela, que a troca com o dispositivo.
            FinaleSkip = Ending(EndingText.FinaleSkip, "{0}"),
            Thanks = Ending(EndingText.Thanks),
            FullGameHeading = Ending(EndingText.FullGameHeading),
            FullGameItems = Ending(EndingText.FullGameItems),
            FreeModeButton = Ending(EndingText.FreeMode),
            WorkshopButton = Ending(EndingText.Workshop),
        };

        private string Ending(EndingText text, params object[] args) => At(_endingTexts, (int)text, args);
    }
}
