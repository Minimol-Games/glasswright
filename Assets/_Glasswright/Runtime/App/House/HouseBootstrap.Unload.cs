using Glasswright.Core.Calendar;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // C14 · a descarga do vidro: a ação da charrete vista de perto põe tudo na estante e pergunta para onde ir (HTML:
    // NV.vidUnload, GWdescStart(rápida), NV.descEscolha). Sem os maços correndo até o cavalete (decisão 6).
    public sealed partial class HouseBootstrap
    {
        [Header("Descarga do vidro (C14)")]
        [Tooltip("Os textos, na ordem do UnloadText.")]
        [SerializeField] private LocalizedString[] _unloadTexts = new LocalizedString[0];

        internal void UnloadTheCart()
        {
            if (_confirm == null || _confirm.Shown || !DayCard.CartInTheYard(State)) return;
            var list = GlassList(GlassFlow.Unload(State));
            _tobinStaysUntil = Time.unscaledTime + _tobinLingers;
            CraftFlow.Repeat(State, CraftStage.Unload);
            GlassFlow.SettleAcceptedWithoutGlass(State, _content);
            RefreshMarker();
            ShowPlain(Unloading(UnloadText.OnTheRack, list));

            _confirmLayer ??= Owner.Open(InputLayer.Confirm);
            _confirm.Closed -= OnConfirmClosed;
            _confirm.Closed += OnConfirmClosed;
            var table = GlassFlow.CanStartTheOrder(State, _content);
            _confirm.Show(Unloading(UnloadText.Unloaded), Unloading(UnloadText.SeeTheRack), () => GoAndUse(RackStation),
                Unloading(table ? UnloadText.GoToTheTable : UnloadText.Close), table ? () => GoAndUse(TableStation) : null, true);
        }

        // HTML: Ls("oficina"), ua(estação) e Pf(estação).
        private void GoAndUse(string station)
        {
            GoToTheStation(RoomIds.Workshop, station);
            _house.Current.Station(station).Activate();
        }

        // HTML: NV.vidMesaMsg com o NV.vidEstado.
        private string GlassMissingText(LocalizedString format)
        {
            var g = State.Glass;
            var where = DayCard.CartInTheYard(State) ? UnloadText.CartInTheYard
                : g.Ordered?.Count > 0 ? UnloadText.CartTomorrow
                : GlassCoFlow.IsOpen(State, _content) ? UnloadText.ForSale : UnloadText.ShopClosed;
            return Format(format, GlassList(GlassFlow.Shortfall(State, _content, State.CurrentOrder)),
                WeekendWording.Apply(Unloading(where), Language, State.Day));
        }

        private string Unloading(UnloadText text, params object[] args) => At(_unloadTexts, (int)text, args);
    }
}
