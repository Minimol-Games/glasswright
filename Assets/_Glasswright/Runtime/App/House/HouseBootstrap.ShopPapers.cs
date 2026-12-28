using System;
using Glasswright.Core.Calendar;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.UI.House;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Glasswright.App.House
{
    // C01 · a folha do calendário e o quadro de encomendas da loja (HTML: ge.calT e r.quadroT).
    public sealed partial class HouseBootstrap
    {
        private CalendarPaperView _calendarPaper;
        private OrderBoardPaperView _orderBoardPaper;
        private (int Day, bool NothingPending, Locale Locale) _calendarPaperKey;
        private (string Order, int Progress, string Guarded, string WaitingFor, int Delivered, Locale Locale) _orderBoardKey;

        /// <summary>A folha do calendário (para os testes).</summary>
        internal CalendarPaperView CalendarPaper => _calendarPaper;

        /// <summary>O quadro de encomendas (para os testes).</summary>
        internal OrderBoardPaperView OrderBoardPaper => _orderBoardPaper;

        // Redesenha só quando algo muda (HTML: Ci no refreshCanvases, no virar do dia e no nada pendente).
        private void SyncShopPapers()
        {
            if (Navigation.Current != RoomIds.Shop || State == null) return;
            var shop = _house.Find(RoomIds.Shop);
            if (_calendarPaper == null) _calendarPaper = shop?.Station(CalendarStation)?.GetComponentInChildren<CalendarPaperView>(true);
            if (_orderBoardPaper == null) _orderBoardPaper = shop?.Station(BoardStation)?.GetComponentInChildren<OrderBoardPaperView>(true);
            var locale = LocalizationSettings.SelectedLocale;
            if (_calendarPaper != null) SyncCalendarPaper(locale);
            if (_orderBoardPaper != null) SyncOrderBoard(locale);
        }

        private void SyncCalendarPaper(Locale locale)
        {
            var key = (State.Day, IdleWatch.NothingPending(State, _content), locale);
            if (key == _calendarPaperKey) return;
            _calendarPaperKey = key;
            var date = CalendarRules.DateOfDay(Math.Max(1, State.Day));
            var month = Text(_months[date.Month - 1]);
            var culture = locale != null ? locale.Identifier.CultureInfo : null;
            _calendarPaper.Show((culture != null ? month.ToUpper(culture) : month.ToUpperInvariant()) + " \u00B7 " + date.Year,
                date.Day.ToString(), Text(_weekdays[(int)date.DayOfWeek]), key.Item2);
        }

        private void SyncOrderBoard(Locale locale)
        {
            var guarded = State.CurrentOrder == null && State.Glass != null && State.Glass.Guarded.Count > 0
                ? State.Glass.Guarded[0] : null;
            string waitingFor = null;
            if (guarded != null)
                foreach (var family in GlassFlow.Shortfall(State, _content, guarded).Families)
                {
                    waitingFor = family;
                    break;
                }
            var progress = (int)State.Panels * 16 + (State.Measured ? 1 : 0) + (State.Built ? 2 : 0) + (State.Shipped ? 4 : 0)
                + (State.Installed ? 8 : 0);
            // Quais já saíram, um bit por encomenda da história.
            var delivered = 0;
            for (var i = 0; i < _content.OrderSequence.Count; i++)
                if (State.Orders[_content.OrderSequence[i]] == OrderStage.Delivered) delivered |= 1 << i;
            var key = (State.CurrentOrder, progress, guarded, waitingFor, delivered, locale);
            if (key == _orderBoardKey) return;
            _orderBoardKey = key;
            _orderBoardPaper.Show(OrderBoard());
        }

        private OrderBoardPage OrderBoard()
        {
            var sheet = OrderBoardSheet.Of(State, _content);
            var page = new OrderBoardPage(sheet);
            if (sheet.Order != null)
            {
                page.Client = ClientOnTheCard(sheet.Order);
                page.Place = sheet.ByLetter ? "" : PlaceOf(sheet.Order);
                if (_stainedGlassCatalog != null)
                {
                    var glass = OrderGlass(sheet.Order);
                    var outline = new Vector2[glass.Silhouette.Length];
                    for (var i = 0; i < outline.Length; i++)
                        outline[i] = new Vector2((float)glass.Silhouette[i].x, (float)glass.Silhouette[i].y);
                    page.Silhouette = outline;
                    page.WindowSize = new Vector2((float)glass.Width, (float)glass.Height);
                }
            }
            foreach (var id in sheet.Past) page.Past.Add((ClientOnTheCard(id), OrderTitle(id)));
            return page;
        }

        // HTML: NV.nomeCli(eid).split(",")[0].
        private string ClientOnTheCard(string orderId) => OrderClient(orderId).Split(',')[0];
    }
}
