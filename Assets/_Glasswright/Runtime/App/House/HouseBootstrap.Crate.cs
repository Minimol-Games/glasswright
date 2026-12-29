using System;
using Glasswright.Core.Calendar;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Windows;
using Glasswright.Framework.Input;
using Glasswright.Framework.Picking;
using Glasswright.House;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Glasswright.App.House
{
    /// <summary>
    /// C15 · o caixote do pátio. Por ora sem a tela 3D da expedição: o clique no caixote com os painéis no cavalete faz a
    /// casa embalar tudo de uma vez (v10 C2) e mostra a linha da etapa com a fala do Sr. Tobin; o clique seguinte carrega
    /// o caixote na carroça. HTML: ln("expedicao") "Embalar tudo de uma vez", NV.etapaDiz("cx"), NV.tobinLine e hLoad.
    /// </summary>
    public sealed partial class HouseBootstrap
    {
        [Header("Caixote (C15)")]
        [Tooltip("A linha da etapa feita pela casa (GWt 97669716, NV.ETAPA.cx).")]
        [SerializeField] private LocalizedString _cratePacked;

        [Tooltip("A fala do Sr. Tobin na encomenda presencial: {0} painéis, {1} lugar, {2} frase (GWt e7f17744).")]
        [SerializeField] private LocalizedString _crateTobinCity;

        [Tooltip("\"Eles vão em pé…\" e \"Ele vai em pé…\" (GWt 686a9821 e 7a26aa47).")]
        [SerializeField] private LocalizedString[] _crateTobinUpright = new LocalizedString[2];

        [Tooltip("\"um painel\", \"dois painéis\", \"três painéis\" (HTML: NV.painelExt).")]
        [SerializeField] private LocalizedString[] _panelWords = new LocalizedString[3];

        [Tooltip("As falas do Sr. Tobin, uma por dia (HTML: NV.FALAS.cam).")]
        [SerializeField] private LocalizedString[] _tobinRemarks = new LocalizedString[0];

        [Tooltip("O caixote na carroça da encomenda presencial: {0} lugar (GWt e59be300).")]
        [SerializeField] private LocalizedString _crateLoadedCity;

        [Tooltip("A fala do Sr. Tobin na encomenda por carta: {0} cidade, {1} envio (GWt 825d7a52).")]
        [SerializeField] private LocalizedString _crateTobinLetter;

        [Tooltip("O caixote na carroça da encomenda por carta: {0} envio (GWt abf1d06e).")]
        [SerializeField] private LocalizedString _crateLoadedLetter;

        [Tooltip("Como vai o caixote de cada encomenda por carta (HTML: NV.tx(\"envio\", eid)).")]
        [SerializeField] private OrderShipText[] _orderShips = new OrderShipText[0];

        [Tooltip("O banner do despacho: título, corpo com {0}, linha do pagamento ({0} nome, {1} amanhã) e o botão (GWt 9196fcb5, 5b2bb656, 440b0c1f, d1eb05ab).")]
        [SerializeField] private LocalizedString _dispatchedTitle;

        [SerializeField] private LocalizedString _dispatchedBody;

        [SerializeField] private LocalizedString _dispatchedPayment;

        [SerializeField] private LocalizedString _dispatchedHome;

        [Tooltip("A linha da promoção no cartão da entrega: \"Amanhã a cidade inteira vai saber…\" (GW94GZ.cartao, GWt bc955fc0).")]
        [SerializeField] private LocalizedString _promotionLine;

        [Tooltip("\"amanhã\", que vira \"na segunda\" na sexta (HTML: NV.fds).")]
        [SerializeField] private LocalizedString _tomorrowWord;

        private const string CrateYardStation = "caixote";

        // HTML: Pf da estação caixote → Ls("expedicao"); a casa toca "Embalar tudo" e o jogador carrega a carroça.
        private bool TryCrate(Hotspot h)
        {
            if (Navigation.Current != RoomIds.Yard || _house.Current.StationId(h) != CrateYardStation) return false;
            if (State.CurrentOrder == null || (State.Panels != PanelsLocation.Yard && State.Panels != PanelsLocation.Crate))
                return false;
            var crate = new CrateSession(State, _content);
            if (crate.PackAll())
            {
                // HTML: a legenda da etapa (Oe.caption) fica na tela enquanto ele fala.
                _captions.ShowScreenHint(Text(_cratePacked));
                TobinSays(TobinLine(), then: () => _captions.ShowScreenHint(""));
            }
            else if (crate.Load())
            {
                if (!crate.IsLetter) TobinSays(Format(_crateLoadedCity, PlaceName(State.CurrentOrder)));
                else SayThenDispatch(crate);
            }
            else return false;
            RefreshMarker();
            return true;
        }

        // HTML: Oe.say(GWf("abf1d06e", [envio]), …, () => NV.depart(n, t, eid)): a fala fica até o jogador a dispensar.
        private void SayThenDispatch(CrateSession crate) =>
            TobinSays(Format(_crateLoadedLetter, ShipText(State.CurrentOrder)), then: () => Dispatch(crate));

        /// <summary>
        /// O Sr. Tobin sai com o caixote: a encomenda é entregue e o banner "Despachado" diz que o pagamento vem pelo
        /// correio; "Voltar para casa" vira o dia. HTML: NV.depart (a carroça sai em 3,2 s, sem o tween: decisão 6) →
        /// NV.deliver, Oe.banner(9196fcb5, GWentregaCorpo) → NV.goHomeNextDay.
        /// </summary>
        private void Dispatch(CrateSession crate)
        {
            var order = State.CurrentOrder;
            if (crate.Dispatch() == null) return;
            _cartLeftOn = State.Day;
            RefreshMarker();
            if (_banner == null)
            {
                TurnDay();
                return;
            }
            var lines = DeliveryLines(order);
            OpenBanner();
            _captions.ShowScreenHint("");
            _banner.ShowText(Text(_dispatchedTitle), Format(_dispatchedBody, lines), Text(_dispatchedHome), () =>
            {
                _bannerLayer?.Dispose();
                _bannerLayer = null;
                TurnDay();
            }, BannerPlace.YardCard);
        }

        /// <summary>
        /// O pagamento que vem pelo correio e, com título novo, o jornal da manhã seguinte (HTML: GWentregaCorpo).
        /// </summary>
        private string DeliveryLines(string orderId)
        {
            var payment = PaymentLine(orderId);
            if (State.PendingTitleOrder != orderId) return payment;
            var news = WeekendWording.Apply(Text(_promotionLine), LocalizationSettings.SelectedLocale?.Identifier.Code, State.Day);
            return payment.Length == 0 ? news : payment + "\n" + news;
        }

        /// <summary>"Lucy manda os xelins amanhã, pelo correio." (HTML: GWentregaCorpo, 440b0c1f).</summary>
        private string PaymentLine(string orderId) =>
            Text(_dispatchedPayment).Length > 0 && State.EconomyEnabled
                ? WeekendWording.Apply(Format(_dispatchedPayment, ClientNames.First(OrderClient(orderId)), Text(_tomorrowWord)),
                    LocalizationSettings.SelectedLocale?.Identifier.Code, State.Day)
                : "";

        private string ShipText(string orderId)
        {
            var p = Array.Find(_orderShips, x => x.OrderId == orderId);
            return p.Text == null || p.Text.IsEmpty ? "" : p.Text.GetLocalizedString();
        }

        // HTML: NV.tobinLine = NV.tobinBase() + "<br>“" + NV.FALAS.cam[(dia − 1) % n] + "”".
        private string TobinLine()
        {
            if (new CrateSession(State, _content).IsLetter)
                return Format(_crateTobinLetter, PlaceOf(State.CurrentOrder), ShipText(State.CurrentOrder)) + Remark();
            var n = WindowPanels.Count(_content.StainedGlassShape(_content.OrderStainedGlass(State.CurrentOrder)).Height);
            var words = n >= 1 && n <= _panelWords.Length ? Text(_panelWords[n - 1]) : PanelCountText(n);
            if (words.Length > 0) words = char.ToUpper(words[0]) + words.Substring(1);
            var line = Format(_crateTobinCity, words, PlaceName(State.CurrentOrder), Text(_crateTobinUpright[n > 1 ? 0 : 1]));
            return line + Remark();
        }

        // HTML: "<br>“" + NV.FALAS.cam[(NV.dia() - 1) % n] + "”".
        private string Remark() => _tobinRemarks.Length == 0
            ? ""
            : "<br>\u201C" + Text(_tobinRemarks[CrateSession.TobinRemark(State.Day, _tobinRemarks.Length)]) + "\u201D";
    }
}
