using System;
using System.Collections.Generic;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.Windows;
using Glasswright.House;
using Glasswright.UI.House;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // C03 · os painéis no cavalete, o caixote e a carga da charrete seguem a encomenda (HTML: We.sync, Mf, hLoad,
    // NV.galCaixoteVis).
    public sealed partial class HouseBootstrap
    {
        [Header("Etiqueta do caixote (C03, C15)")]
        [Tooltip("\"Para: {0}\" (GWt 365d5ea2).")]
        [SerializeField] private LocalizedString _crateLabelTo;

        [Tooltip("\"De: Oficina de vitrais · Merrowby\" (GWt ea4602bd).")]
        [SerializeField] private LocalizedString _crateLabelFrom;

        [Tooltip("O que vai na encomenda por carta: {0} painéis (GWf 979eec29).")]
        [SerializeField] private LocalizedString _crateLabelLetter;

        [Tooltip("O que vai na encomenda da cidade: {0} painéis (GWf 77476311).")]
        [SerializeField] private LocalizedString _crateLabelCity;

        [Tooltip("Para quem vai cada encomenda por carta (HTML: NV.tx(\"para\", eid)).")]
        [SerializeField] private OrderPlaceText[] _crateRecipients = new OrderPlaceText[0];

        private YardOrderView _yardOrder;
        private CrateLabelPaperView _crateLabel;
        private (YardScene scene, string order, int hour, string language)? _yardShown;
        private readonly Dictionary<string, RenderTexture> _panelArt = new Dictionary<string, RenderTexture>();
        private bool _bathCrateLoaded;
        private int _cartLeftOn = -1;

        /// <summary>As peças do pátio que mudam com a encomenda (para os testes).</summary>
        internal YardOrderView YardOrder => _yardOrder;

        /// <summary>A etiqueta do caixote (para os testes).</summary>
        internal CrateLabelPaperView CrateLabel => _crateLabel;

        // A charrete saiu com um caixote; ela volta na manhã seguinte (HTML: NV.resetCart em NV.newDay).
        private bool CartLeftToday => _cartLeftOn == State.Day;

        private void SyncYardOrder()
        {
            if (State == null || Navigation.Current != RoomIds.Yard || Navigation.Screen != null) return;
            var scene = YardScene.Of(State, _bathCrateLoaded, CartLeftToday);
            var now = (scene, State.CurrentOrder, _house.Hour, Language);
            if (_yardShown.HasValue && _yardShown.Value.Equals(now)) return;
            _yardShown = now;
            if (_yardOrder == null)
            {
                var yard = _house.Find(RoomIds.Yard);
                _yardOrder = yard.GetComponent<YardOrderView>();
                _crateLabel = yard.GetComponentInChildren<CrateLabelPaperView>(true);
            }
            if (_yardOrder == null) return;
            _yardOrder.Show(scene, scene.CargoFamily != null ? FamilyColor(scene.CargoFamily) : Color.clear);
            ShowPanelsOnEasel(scene);
            if (_crateLabel != null) _crateLabel.Show(scene.CrateMarked ? CrateLabelLines(State.CurrentOrder) : null);
        }

        private void ShowPanelsOnEasel(YardScene scene)
        {
            if (!scene.PanelsOnEasel || string.IsNullOrEmpty(State.CurrentOrder))
            {
                _yardOrder.ShowPanels(null, 0, 0, 0, _house.Hour);
                return;
            }
            var glass = _content.OrderStainedGlass(State.CurrentOrder);
            var shape = _content.StainedGlassShape(glass);
            var count = WindowPanels.Count(shape.Height);
            _yardOrder.ShowPanels(ArtOf(glass, _panelArt, null, forPanels: true), count,
                (float)(shape.Width * GlassRules.MetersPerPixel), (float)(shape.Height * GlassRules.MetersPerPixel / count), _house.Hour);
        }

        private string[] CrateLabelLines(string orderId)
        {
            if (string.IsNullOrEmpty(orderId)) return Array.Empty<string>();
            var panels = PanelCountText(WindowPanels.Count(_content.StainedGlassShape(_content.OrderStainedGlass(orderId)).Height));
            if (_content.IsCityOrder(orderId))
                return new[] { PlaceName(orderId), OrderClient(orderId), Format(_crateLabelCity, panels) };
            var to = Array.Find(_crateRecipients, x => x.OrderId == orderId);
            return new[]
            {
                Format(_crateLabelTo, to.Place == null || to.Place.IsEmpty ? "" : Text(to.Place)),
                Text(_crateLabelFrom),
                Format(_crateLabelLetter, panels),
            };
        }
    }
}
