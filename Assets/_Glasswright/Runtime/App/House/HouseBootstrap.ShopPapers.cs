using System;
using System.Collections.Generic;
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
    // C01 · os papéis da loja: a folha do calendário, o quadro de encomendas, o desenho da encomenda e o verso da foto
    // de 1889 (HTML: ge.calT, r.quadroT, ge.vidiT e ge.fotoT).
    public sealed partial class HouseBootstrap
    {
        private CalendarPaperView _calendarPaper;
        private OrderBoardPaperView _orderBoardPaper;
        private (int Day, bool NothingPending, Locale Locale) _calendarPaperKey;
        private (string Order, int Progress, string Guarded, string WaitingFor, int Delivered, Locale Locale) _orderBoardKey;

        private readonly Dictionary<string, RenderTexture> _drawingArt = new Dictionary<string, RenderTexture>();
        private OrderDrawingPaperView _orderDrawing;
        private PhotoBackPaperView _photoBackPaper;
        private (string Order, bool NotMeasured, OrderKind? Kind, int Day, Locale Locale)? _orderDrawingKey;
        private Locale _photoBackLocale;

        /// <summary>O desenho da encomenda (para os testes).</summary>
        internal OrderDrawingPaperView OrderDrawing => _orderDrawing;

        /// <summary>O verso da foto de 1889 (para os testes).</summary>
        internal PhotoBackPaperView PhotoBackPaper => _photoBackPaper;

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
            if (_orderDrawing == null) _orderDrawing = shop?.Station(DrawingStation)?.GetComponentInChildren<OrderDrawingPaperView>(true);
            if (_photoBackPaper == null) _photoBackPaper = shop?.Station(PhotoStation)?.GetComponentInChildren<PhotoBackPaperView>(true);
            var locale = LocalizationSettings.SelectedLocale;
            if (_calendarPaper != null) SyncCalendarPaper(locale);
            if (_orderBoardPaper != null) SyncOrderBoard(locale);
            if (_orderDrawing != null) SyncOrderDrawing(locale);
            if (_photoBackPaper != null && _photoBackLocale != locale)
            {
                _photoBackLocale = locale;
                _photoBackPaper.Write();
            }
        }

        private void SyncOrderDrawing(Locale locale)
        {
            var d = ZoomCaptions.Drawing(State, _content);
            var day = State.MeasuredDay ?? State.Day;
            var key = (d.OrderId, d.NotMeasured, d.OrderId != null ? State.CurrentKind : (OrderKind?)null, day, locale);
            if (_orderDrawingKey == key) return;
            _orderDrawingKey = key;
            if (d.OrderId == null)
            {
                _orderDrawing.Show(null);
                return;
            }
            var glass = _content.OrderStainedGlass(d.OrderId);
            _orderDrawing.Show(new OrderDrawingPage
            {
                Sketch = new OrderDrawingSketch(_content.StainedGlassShape(glass)),
                NotMeasured = d.NotMeasured,
                ByLetter = d.ByLetter,
                Grades = State.MeasureGrades,
                Art = _stainedGlassCatalog != null ? ArtOf(glass, _drawingArt, _orderDrawing.ArtFilter) : null,
                Title = OrderTitle(d.OrderId),
                Size = SizeText(d.Size),
                Client = OrderClient(d.OrderId),
                MeasuredOn = ShortDate(Math.Max(1, day)),
            });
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
