using System.Collections.Generic;
using Glasswright.Bench.Rendering;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Picking;
using Glasswright.House;
using Glasswright.UI.House;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // C12 · o mapa de Merrowby: alfinetes, foco ao abrir e o clique em cada destino (HTML: ln("mapa"), TownMap no Core).
    public sealed partial class HouseBootstrap
    {
        [Header("Mapa de Merrowby (C12)")]
        [Tooltip("Nome de cada destino do mapa, para as legendas (HTML: Sf[].nome).")]
        [SerializeField] private MapPlaceName[] _mapNames = new MapPlaceName[0];

        [Tooltip("c6b38b50: \"{0} · entregue. A lembrança está na parede de memórias.\"")]
        [SerializeField] private LocalizedString _mapDelivered;

        [Tooltip("eea2d9e6: \"{0} · nada para fazer aqui por enquanto.\"")]
        [SerializeField] private LocalizedString _mapNothingHere;

        [Tooltip("aab965b3: \"Janela medida. Agora monte o vitral na mesa e embale no caixote…\"")]
        [SerializeField] private LocalizedString _mapBuildFirst;

        [Tooltip("10526889: \"Merrowby Glass Co. fechada por ora. {0}\" (com o motivo, NV.lojaMotivo).")]
        [SerializeField] private LocalizedString _mapGlassCoClosed;

        [Tooltip("90aae023 como o mapa mostra (HTML: replace(/^A Glass Co. só/, \"Só\")): \"Só abre a conta da oficina…\" em PT; em EN/ES o texto inteiro.")]
        [SerializeField] private LocalizedString _mapClosedFirstDelivery;

        [Tooltip("A linha em itálico da etiqueta, na ordem do MapTagLine: voltar para casa, vidro e ferramentas, fechada por ora, entregue, carta na correspondência, instalação, medida · vitral em produção, visita e medição (HTML: z_, Sf[].sub e k_).")]
        [SerializeField] private LocalizedString[] _mapTagLines = new LocalizedString[0];

        [Tooltip("A linha da etiqueta em foco, na ordem do MapTagAction: voltar para casa, comprar vidro, fechada, ver a lembrança, medir a janela, instalar o vitral, nada por aqui hoje (HTML: GWmv.acao).")]
        [SerializeField] private LocalizedString[] _mapTagActions = new LocalizedString[0];

        [Tooltip("A dica no alto do mapa, uma por MapHint, na ordem do enum (HTML: hint0). {0} e {1} como no enum.")]
        [SerializeField] private LocalizedString[] _mapHints = new LocalizedString[0];

        [Tooltip("Passa a arte do vitral para o selo do cliente atendido (HTML: z_, o filter do NV.selo).")]
        [SerializeField] private Material _sepiaSeal;

        private readonly Dictionary<string, RenderTexture> _sealArt = new Dictionary<string, RenderTexture>();
        private readonly Dictionary<string, Color> _sealColors = new Dictionary<string, Color>();
        private MapTagFocus _mapTagFocus;
        private string _mapTagShown;
        private LivingMapView _livingMap;

        // De onde se voltou ao mapa; null vindo da casa (HTML: NV.mapaPos).
        private string _mapCameFrom;

        /// <summary>A mesa do mapa aberta (null fora da tela).</summary>
        internal TownMapView MapView { get; private set; }

        // HTML: enter → refreshPins e a lupa no destino em foco.
        private void EnterMap(TownMapView view)
        {
            MapView = view;
            var hotspots = new List<Hotspot>();
            var shownPins = new List<string>();
            foreach (var pin in view.Pins)
            {
                if (pin == null) continue;
                var client = pin.Id != TownMap.Home && pin.Id != TownMap.GlassCo;
                var shown = !client || TownMap.ClientPinShown(State, pin.Id);
                pin.Show(shown);
                if (shown) shownPins.Add(pin.Id);
                pin.Light(client ? TownMap.ClientPinLit(State, pin.Id)
                    : pin.Id == TownMap.GlassCo && TownMap.GlassCoFirst(State, _content));
                if (shown && pin.Hotspot != null) hotspots.Add(pin.Hotspot);
                // HTML: refreshPins → z_(…, l, t(l)), com t só para o cliente pendente.
                var tag = pin.GetComponentInChildren<MapTagView>(true);
                if (tag != null)
                {
                    tag.Show(MapName(pin.Id), "", client && TownMap.ClientPinLit(State, pin.Id));
                    ShowTagLine(pin, false);
                }
                if (client) ShowSeal(pin, tag);
                else if (pin.Id == TownMap.GlassCo)
                    pin.Tint(view.GlassCoHead(TownMap.GlassCoFirst(State, _content), GlassCoFlow.IsOpen(State, _content)));
            }
            _input.SetHotspots(hotspots);
            var focus = view.Pin(TownMap.FocusOnOpen(State, _content));
            if (focus != null && focus.Hotspot != null) _input.Focus(focus.Hotspot);
            _mapTagShown = null;
            _mapTagFocus = new MapTagFocus(FocusedPin()?.Id);
            _livingMap = view.GetComponentInChildren<LivingMapView>();
            if (_livingMap != null) _livingMap.Enter(_house.Hour, State.Day, shownPins);
            var overlay = view.GetComponentInChildren<MapOverlayView>();
            if (overlay != null)
                overlay.Show(_mapCameFrom ?? TownMap.Home, TownMap.Postcards(State, _content), card => PlaceOf(card.OrderId));
            _mapCameFrom = null;
            ShowMapHint();
            _input.ScenePressed -= TouchLivingMap;
            _input.ScenePressed += TouchLivingMap;
        }

        private void ShowMapHint()
        {
            var hint = TownMap.Hint(State, _content);
            var i = (int)hint;
            if (i >= _mapHints.Length) return;
            var order = State.CurrentOrder;
            _captions.ShowScreenHint(hint switch
            {
                MapHint.BuyGlass => Format(_mapHints[i], GlassList(GlassFlow.Shortfall(State, _content, GuidanceRules.GlassTarget(State)))),
                MapHint.NextStop => Format(_mapHints[i], MapName(order), TagLineText(TownMap.TagLine(State, _content, order))),
                MapHint.ByLetter => Format(_mapHints[i], PlaceOf(order)),
                MapHint.StillInWorkshop => Format(_mapHints[i], ClientNames.First(OrderClient(order))),
                _ => Text(_mapHints[i]),
            });
        }

        // HTML: GWmv.brincar, o sino e as gaivotas, só com o ponteiro.
        private void TouchLivingMap(Ray ray)
        {
            if (Navigation.Screen == ScreenIds.Map && _livingMap != null) _livingMap.Touch(ray);
        }

        // HTML: GWmv.tick, a tinta que se mexe e a etiqueta em foco.
        private void UpdateMap()
        {
            if (Navigation.Screen != ScreenIds.Map || MapView == null || _mapTagFocus == null) return;
            var id = _mapTagFocus.Tick(FocusedPin()?.Id, _input.PointerOver, Time.realtimeSinceStartupAsDouble);
            if (_livingMap != null)
                _livingMap.Tick(Time.unscaledDeltaTime, _house.Hour, LivingMapTown.Of(State), id != null, ReducedMotion);
            if (id == _mapTagShown) return;
            if (_mapTagShown != null) ShowTagLine(MapView.Pin(_mapTagShown), false);
            if (id != null) ShowTagLine(MapView.Pin(id), true);
            _mapTagShown = id;
            ShowMapHint(); // HTML: a dica é refeita a cada troca de foco; o vidro pode ter sido pago no balcão.
        }

        private MapPin FocusedPin()
        {
            foreach (var p in MapView.Pins)
                if (p != null && p.Hotspot == _input.Focused && _input.Focused != null) return p;
            return null;
        }

        private void ShowTagLine(MapPin pin, bool action)
        {
            var tag = pin.GetComponentInChildren<MapTagView>(true);
            if (tag == null) return;
            if (!action)
            {
                tag.ShowLine(TagLineText(TownMap.TagLine(State, _content, pin.Id)), false);
                return;
            }
            var i = (int)TownMap.TagAction(State, _content, pin.Id);
            tag.ShowLine(i < _mapTagActions.Length ? Text(_mapTagActions[i]) : "", true);
        }

        // HTML: NV.selo na etiqueta e na cabeça do alfinete do cliente atendido.
        private void ShowSeal(MapPin pin, MapTagView tag)
        {
            var picture = State.Orders[pin.Id] == OrderStage.Delivered ? WindowPicture(pin.Id) : null;
            if (picture == null)
            {
                pin.Tint(null);
                if (tag != null) tag.ShowSeal(null, default);
                return;
            }
            if (!_sealColors.TryGetValue(pin.Id, out var color)) _sealColors[pin.Id] = color = WindowArtSampler.SealOf(picture);
            pin.Tint(color);
            if (tag != null && _sepiaSeal != null)
                tag.ShowSeal(ArtOf(_content.OrderStainedGlass(pin.Id), _sealArt, _sepiaSeal), color);
        }

        // HTML: o tap de cada rt do mapa.
        private void ActOnMap(Hotspot h)
        {
            var view = MapView;
            if (view == null) return;
            MapPin pin = null;
            foreach (var p in view.Pins)
                if (p != null && p.Hotspot == h) pin = p;
            if (pin == null) return;
            if (pin.Id == TownMap.Home)
            {
                GoBack();
                return;
            }
            if (pin.Id == TownMap.GlassCo)
            {
                if (!GlassCoFlow.IsOpen(State, _content))
                {
                    ShowPlain(Format(_mapGlassCoClosed, ShortClosedReason()));
                    return;
                }
                // HTML: NV.mapaRota → St.go("loja"), sem mudar a hora.
                TownMap.Remember(State, TownMap.GlassCo);
                OpenGlassCo();
                return;
            }
            switch (TownMap.TapClient(State, pin.Id))
            {
                case MapTap.Memories:
                    TownMap.Remember(State, pin.Id);
                    ShowPlain(Format(_mapDelivered, MapName(pin.Id)));
                    _ = OpenWallLater(pin.Id);
                    break;
                case MapTap.NothingHere:
                    ShowPlain(Format(_mapNothingHere, MapName(pin.Id)));
                    break;
                case MapTap.BuildFirst:
                    ShowPlain(Text(_mapBuildFirst));
                    break;
                case MapTap.Visit:
                    // HTML: rt do cliente → St.go("visita").
                    if (_house.FindScreen(ScreenIds.Visit) != null) TravelTo(ScreenIds.Visit);
                    break;
                case MapTap.Install:
                    // HTML: St.go("instal"), com o caixote na carroça.
                    if (_house.FindScreen(ScreenIds.Visit)?.GetComponent<InstallView>() != null) TravelTo(ScreenIds.Install);
                    break;
            }
        }

        // HTML: St.hour() === 0 && ((de.hour = 1), St.setHour(1, !0)): quem sai de manhã chega à tarde.
        private void TravelTo(string screen)
        {
            State.Hour = HouseHour.AfterTrip(State.Hour);
            _house.SetHour(State.Hour);
            Navigation.OpenScreen(screen);
        }

        private string ShortClosedReason() =>
            GlassCoFlow.ClosedReason(State, _content) == GlassCoClosedReason.AfterTheFirstDelivery
                ? Text(_mapClosedFirstDelivery)
                : GlassCoClosedText();

        private string TagLineText(MapTagLine line)
        {
            var i = (int)line;
            return i < _mapTagLines.Length ? Text(_mapTagLines[i]) : "";
        }

        private string MapName(string id)
        {
            foreach (var n in _mapNames)
                if (n.Id == id) return Text(n.Name);
            return "";
        }

        /// <summary>Clica no alfinete do destino (testes).</summary>
        internal void TapMapPin(string id)
        {
            var pin = MapView != null ? MapView.Pin(id) : null;
            if (pin != null && pin.Hotspot != null) ActOnMap(pin.Hotspot);
        }
    }
}
