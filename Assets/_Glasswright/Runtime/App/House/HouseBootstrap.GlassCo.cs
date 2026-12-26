using System;
using System.Collections.Generic;
using System.Globalization;
using Glasswright.Core.Calendar;
using Glasswright.Core.Counter;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.Notebook;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using Glasswright.Framework.Reading;
using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Glasswright.App.House
{
    // E02 · o balcão da Merrowby Glass Co.: abre pelo alfinete do mapa e volta a ele. A regra da visita é do GlassCounter;
    // aqui só se montam os textos (HTML: SCR.loja).
    public sealed partial class HouseBootstrap
    {
        [Header("Merrowby Glass Co. (E02)")]
        [SerializeField] private GlassCoView _glassCo;

        [Tooltip("Os textos fixos, na ordem do GlassCoText.")]
        [SerializeField] private LocalizedString[] _glassCoTexts = new LocalizedString[0];

        [Tooltip("As falas do Sr. Hale, na ordem do HaleLine ({0} = a peça, {1} = m²).")]
        [SerializeField] private LocalizedString[] _haleLines = new LocalizedString[0];

        [Tooltip("O nome das 14 folhas, na ordem do GlassSheets.")]
        [SerializeField] private LocalizedString[] _sheetNames = new LocalizedString[0];

        [Tooltip("A frase de cada folha, na mesma ordem.")]
        [SerializeField] private LocalizedString[] _sheetPhrases = new LocalizedString[0];

        [Tooltip("As cinco ferramentas, na ordem das gavetas (GlassCounter.Tools).")]
        [SerializeField] private LocalizedString[] _drawerNames = new LocalizedString[0];

        [SerializeField] private LocalizedString[] _drawerDoes = new LocalizedString[0];

        [SerializeField] private LocalizedString[] _drawerWheres = new LocalizedString[0];

        [Tooltip("O que está escrito na figura de cada uma, separado por \" · \".")]
        [SerializeField] private LocalizedString[] _drawerCaptions = new LocalizedString[0];

        // HTML: drawBook, max.
        private const int BookRows = 4;

        private const string Separator = " \u00B7 ";

        private GlassCounter _counter;
        private IDisposable _glassCoLayer;

        /// <summary>O balcão (para os testes).</summary>
        internal GlassCoView GlassCo => _glassCo;

        /// <summary>A visita aberta, ou null fora da loja (para os testes).</summary>
        internal GlassCounter Counter => _counter;

        /// <summary>Entra na loja, com a ferramenta já na bandeja quando vier uma (HTML: St.go("loja"), GWL8.open("loja")).</summary>
        internal void OpenGlassCo(string toolId = null)
        {
            if (_glassCo == null || _glassCo.Shown || Owner == null) return;
            _counter = new GlassCounter(State, _content, toolId);
            _glassCoLayer ??= Owner.Open(InputLayer.Paper);
            _glassCo.Show(GlassCoContent(), Reading.LastVia == InputVia.Gamepad, new GlassCoActions
            {
                Press = k => AtTheCounter(c => c.Press(k)),
                Sheet = i => AtTheCounter(c => c.ChooseSheet(i)),
                Drawer = i => AtTheCounter(c => c.ChooseTool(i)),
                Tenths = n => AtTheCounter(c => c.SetQuantity(n * GlassCounter.Step)),
                Add = () => AtTheCounter(c => c.Add()),
                CrossOut = i => AtTheCounter(c => c.CrossOut(i)),
                Talk = () => AtTheCounter(c => c.Talk()),
                Leave = () => AtTheCounter(c => c.Back()),
                Answer = pay => AtTheCounter(c => c.Answer(pay)),
                Gallery = ShowTheGalleryFolder,
            });
        }

        private void AtTheCounter(Action<GlassCounter> act)
        {
            if (_counter == null) return;
            act(_counter);
            if (!_counter.HasLeft)
            {
                _glassCo.Refresh(GlassCoContent());
                return;
            }
            LeaveGlassCo();
            // HTML: St.leave → o mapa, com os alfinetes e a lupa de quem acabou de chegar.
            if (Navigation.Screen == ScreenIds.Map && MapView != null) EnterMap(MapView);
        }

        // HTML: mostrarPasta: a oficina, com o foco na pasta e a legenda.
        private void ShowTheGalleryFolder()
        {
            if (_counter == null || !_counter.IsShort || !_counter.CanPointToGallery) return;
            LeaveGlassCo();
            GoToTheGalleryFolder();
        }

        private void GoToTheGalleryFolder()
        {
            GoToTheStation(RoomIds.Workshop, FolderStation);
            ShowPlain(Shop(GlassCoText.GalleryBuys));
        }

        // A camada sai no quadro seguinte, para a tecla que fechou a loja não chegar ao mapa.
        private async void LeaveGlassCo()
        {
            _counter = null;
            _glassCo.Close();
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            if (_glassCo != null && _glassCo.Shown) return;
            _glassCoLayer?.Dispose();
            _glassCoLayer = null;
        }

        // ---------- os textos ----------

        private GlassCoPage GlassCoContent()
        {
            var c = _counter;
            var page = new GlassCoPage
            {
                Close = Shop(GlassCoText.Close),
                Title = Shop(GlassCoText.Title),
                Subtitle = Shop(GlassCoText.Subtitle),
                Coins = State.Coins.ToString(CultureInfo.InvariantCulture),
                CoinsUnit = CoinsUnit(State.Coins),
                InTheTin = Shop(GlassCoText.InTheTin),
                ToolsHeading = Shop(GlassCoText.ToolsHeading),
                SignHeading = Shop(GlassCoText.Deliveries),
                SignGlass = GlassDelivery(),
                SignTools = ToolsDelivery(),
                Speech = "\u201C" + At(_haleLines, (int)c.Speech.Line, SpokenItem(c.Speech), Number(c.Speech.SquareMeters)) + "\u201D",
                Speaker = Shop(GlassCoText.Hale),
                SpeakerMore = Shop(GlassCoText.HaleMore),
                HasMoreToSay = c.HasMoreToSay,
                Face = c.Speech.Face,
            };
            AddRack(page);
            AddDrawers(page);
            AddShoppingList(page);
            if (c.OnTools) AddToolTray(page);
            else AddGlassTray(page);
            if (c.Receipt != null) AddReceipt(page);
            else AddBook(page);
            AddBell(page);
            AddQuestion(page);
            AddHints(page);
            return page;
        }

        // HTML: drawWall.
        private void AddRack(GlassCoPage page)
        {
            var next = 0;
            foreach (var family in GlassSheets.RackFamilies)
            {
                var waits = _counter.Need(family) > 0 && _counter.MissingBeforeBook(family) > 0;
                var missing = _counter.Missing(family);
                var bay = new GlassCoBay(FamilyPlural(family), !waits ? null
                    : missing > 0 ? Shop(GlassCoText.NoteTake, Number(missing)) : Shop(GlassCoText.InTheOrder));
                for (; next < GlassSheets.Rack.Count && GlassSheets.Families[GlassSheets.Rack[next]] == family; next++)
                {
                    var sheet = GlassSheets.Rack[next];
                    bay.Sheets.Add(new GlassCoSheet(sheet, next, !_counter.OnTools && _counter.RackIndex == next,
                        _counter.Book.Exists(l => l.IsGlass && l.Sheet == sheet)));
                }
                page.Bays.Add(bay);
            }
        }

        private void AddDrawers(GlassCoPage page)
        {
            for (var i = 0; i < GlassCounter.Tools.Count; i++)
            {
                var state = _counter.StateOf(GlassCounter.Tools[i]);
                var status = state switch
                {
                    CounterToolState.Owned => Shop(GlassCoText.DrawerOwned),
                    CounterToolState.InPackage => Shop(GlassCoText.DrawerInPackage),
                    CounterToolState.InBook => Shop(GlassCoText.InTheOrder),
                    _ => CoinsText(_content.ToolPrice(GlassCounter.Tools[i])),
                };
                page.Drawers.Add(new GlassCoDrawer(At(_drawerNames, i), status, _counter.OnTools && _counter.ToolIndex == i,
                    state == CounterToolState.InBook, state == CounterToolState.Owned || state == CounterToolState.InPackage));
            }
        }

        // HTML: drawCola: a lista da encomenda que espera vidro, ou o que há na estante.
        private void AddShoppingList(GlassCoPage page)
        {
            page.ListHeading = Shop(GlassCoText.MyList);
            var order = GuidanceRules.GlassTarget(State);
            var list = ShoppingList.For(State, _content, order);
            if (list == null || list.SetAside)
            {
                page.ListTitle = Shop(GlassCoText.NoWindow);
                page.ListSubtitle = Shop(GlassCoText.OnTheRack);
                foreach (var family in GlassSheets.RackFamilies)
                    page.List.Add(new GlassCoRow(FamilyPlural(family), Metres(State.Glass.Stock.Get(family)), on: IsOnTheTray(family),
                        rackIndex: GlassSheets.FirstOnRack(family)));
                return;
            }
            page.ListCanTick = true;
            page.ListTitle = Shop(GlassCoText.ForTheWindow, ClientNames.First(OrderClient(order)));
            var missing = new List<ShoppingRow>();
            foreach (var r in list.Rows)
            {
                var done = r.Status != ShoppingStatus.Missing;
                if (!done) missing.Add(r);
                var amount = r.Status switch
                {
                    ShoppingStatus.Missing => Shop(GlassCoText.RowTake, Number(r.Missing)),
                    ShoppingStatus.Paid => Shop(GlassCoText.RowPaid),
                    ShoppingStatus.InTheYard => Shop(GlassCoText.RowInTheYard),
                    ShoppingStatus.InTheBook => Shop(GlassCoText.InTheOrder),
                    _ => Shop(GlassCoText.RowInStock),
                };
                page.List.Add(new GlassCoRow(Shop(GlassCoText.RowName, FamilyPlural(r.Family), Number(r.Need)), amount,
                    on: IsOnTheTray(r.Family), done: done, rackIndex: GlassSheets.FirstOnRack(r.Family)));
            }
            page.ListFootGood = missing.Count == 0;
            page.ListFoot = missing.Count == 0 ? ListIsCovered(list)
                : Shop(GlassCoText.StillToNote,
                    missing.Count > 1 ? Shop(GlassCoText.Colours, missing.Count)
                        : Shop(GlassCoText.OfFamily, Number(missing[0].Missing), LowerFamily(missing[0].Family)),
                    CoinsText(list.Cost), list.Cost > State.Coins - _counter.Total ? Shop(GlassCoText.TinShort) : "");
        }

        private string ListIsCovered(ShoppingList list) => Shop(list.Any(ShoppingStatus.InTheBook) ? GlassCoText.AllNoted
            : list.Any(ShoppingStatus.InTheYard) ? GlassCoText.InTheCart
            : list.Any(ShoppingStatus.Paid) ? GlassCoText.AllPaid
            : GlassCoText.GlassForAll);

        // HTML: drawTray, S.t === "g".
        private void AddGlassTray(GlassCoPage page)
        {
            var c = _counter;
            var family = GlassSheets.Families[c.Sheet];
            page.TraySheet = c.Sheet;
            page.TrayTenths = (int)Unity.Mathematics.math.floor(c.SquareMeters / GlassCounter.Step + 0.5);
            page.TrayHeading = Shop(GlassCoText.FamilyHeading, LowerFamily(family), CoinsText(_content.FamilyPrices[family]));
            page.TrayName = At(_sheetNames, c.Sheet);
            page.TrayNote = SheetNote(family);
            page.TrayTotal = Shop(GlassCoText.TrayTotal, Number(c.SquareMeters), CoinsText(c.TrayPrice));
            OfferToAdd(page);
        }

        // O que a janela pede desta cor; sem pedido, a frase da folha.
        private string SheetNote(string family)
        {
            var need = _counter.Need(family);
            if (need <= 0) return At(_sheetPhrases, _counter.Sheet);
            var client = ClientNames.First(OrderClient(GuidanceRules.GlassTarget(State)));
            var before = _counter.MissingBeforeBook(family);
            if (before <= 0)
                return Shop(GlassCoText.WindowNeedsCovered, client, Number(need), LowerFamily(family),
                    Shop(State.Glass.Stock.Get(family) >= need - 1e-6 ? GlassCoText.AlreadyOnTheRack : GlassCoText.AlreadyPaid));
            var missing = _counter.Missing(family);
            return Shop(GlassCoText.WindowNeeds, client, Number(need), LowerFamily(family),
                missing <= 0 ? Shop(GlassCoText.ShortIsNoted)
                    : missing < before ? Shop(GlassCoText.StillShort, Number(missing))
                    : Shop(GlassCoText.Short, Number(before)));
        }

        // HTML: drawTray, a ferramenta.
        private void AddToolTray(GlassCoPage page)
        {
            var i = _counter.ToolIndex;
            page.TrayTool = i;
            page.TrayCaptions = At(_drawerCaptions, i).Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries);
            page.TrayHeading = Shop(GlassCoText.ToolHeading, i + 1, At(_drawerWheres, i));
            page.TrayName = At(_drawerNames, i);
            page.TrayNote = At(_drawerDoes, i);
            page.TrayDetail = Shop(GlassCoText.ToolDetail);
            page.TrayTotal = CoinsText(_counter.TrayPrice);
            switch (_counter.StateOf(_counter.Tool))
            {
                case CounterToolState.Owned:
                    page.TrayButton = Shop(GlassCoText.ToolOwned);
                    break;
                case CounterToolState.InPackage:
                    page.TrayButton = Shop(GlassCoText.ToolPaid,
                        WeekendWording.Apply(Shop(GlassCoText.Tomorrow), Language, State.Day));
                    break;
                case CounterToolState.InBook:
                    page.TrayButton = Shop(GlassCoText.CrossOff);
                    page.TrayEnabled = page.TrayCrossesOut = true;
                    break;
                default:
                    OfferToAdd(page);
                    break;
            }
        }

        private void OfferToAdd(GlassCoPage page)
        {
            var missing = _counter.Total + _counter.TrayPrice - State.Coins;
            page.TrayEnabled = missing <= 0;
            page.TrayButton = missing > 0 ? Shop(GlassCoText.CoinsMissing, CoinsText(missing)) : Shop(GlassCoText.AddToOrder);
        }

        // HTML: drawBook.
        private void AddBook(GlassCoPage page)
        {
            var c = _counter;
            var book = c.Book;
            var missing = c.Total - State.Coins;
            page.BookHeading = Shop(GlassCoText.BookHeading, book.Count > BookRows ? Shop(GlassCoText.BookLines, book.Count) : "");
            page.BookFocused = c.Level == CounterLevel.Book;
            page.BookShort = missing > 0;
            if (book.Count == 0) page.BookEmpty = Shop(GlassCoText.BookEmpty);
            var last = book.Count - BookRows;
            page.BookFirstLine = Math.Max(0, Math.Min(page.BookFocused ? c.BookLine - 1 : last, last));
            for (var i = page.BookFirstLine; i < book.Count && i < page.BookFirstLine + BookRows; i++)
                page.Book.Add(new GlassCoRow(ItemName(book[i]),
                    book[i].IsGlass ? Shop(GlassCoText.Metres, Number(book[i].SquareMeters)) : Shop(GlassCoText.OneUnit),
                    CoinsText(c.PriceOf(book[i])), on: page.BookFocused && c.BookLine == i));
            page.Totals.Add(new GlassCoRow(Shop(GlassCoText.Total), null, CoinsText(c.Total)));
            page.Totals.Add(new GlassCoRow(Shop(GlassCoText.InTheTin), null, CoinsText(State.Coins)));
            page.Totals.Add(new GlassCoRow(Shop(missing > 0 ? GlassCoText.Missing : GlassCoText.StaysInTheTin), null, CoinsText(Math.Abs(missing))));
            if (c.IsShort && c.CanPointToGallery)
            {
                page.BookGallery = Shop(GlassCoText.GalleryBuys);
                page.BookGalleryButton = Shop(GlassCoText.ShowFolder);
            }
            else
            {
                page.BookNote = BookNote();
            }
        }

        private string BookNote()
        {
            var parts = new List<string>();
            if (_counter.Book.Exists(l => l.IsGlass)) parts.Add(Shop(GlassCoText.NoteGlass) + Lower(Shop(GlassCoText.GlassWhen)));
            if (_counter.Book.Exists(l => !l.IsGlass)) parts.Add(Shop(GlassCoText.NoteTools) + Lower(Shop(GlassCoText.ToolsWhen)));
            return parts.Count == 0 ? Shop(GlassCoText.EachMark) : string.Join(". ", parts) + ".";
        }

        private void AddReceipt(GlassCoPage page)
        {
            var receipt = _counter.Receipt;
            page.BookHeading = Shop(GlassCoText.ReceiptHeading, ShortDate(State.Day));
            page.Stamp = Shop(GlassCoText.PaidStamp);
            page.PaidTotal = CoinsText(receipt.Total);
            page.PaidGlass = receipt.HasGlass ? GlassDelivery() : null;
            page.PaidTools = receipt.HasTools ? ToolsDelivery() : null;
            var items = new List<string>();
            foreach (var l in receipt.Lines)
                items.Add(l.IsGlass ? ItemName(l) + ", " + Shop(GlassCoText.Metres, Number(l.SquareMeters)) : ItemName(l));
            page.PaidItems = string.Join(Separator, items);
            page.Signature = Shop(GlassCoText.Signature);
        }

        private void AddBell(GlassCoPage page)
        {
            var c = _counter;
            page.Bell = Shop(GlassCoText.RingBell);
            page.BellEnabled = c.CanPay;
            page.BellNote = c.Receipt != null ? Shop(GlassCoText.BellPaid)
                : c.Book.Count == 0 ? Shop(GlassCoText.BellEmpty)
                : c.Total > State.Coins ? Shop(GlassCoText.BellShort, CoinsText(c.Total - State.Coins))
                : Shop(GlassCoText.BellClose, CoinsText(c.Total));
        }

        // HTML: drawAsk.
        private void AddQuestion(GlassCoPage page)
        {
            var c = _counter;
            page.Asking = c.Level == CounterLevel.Leaving;
            if (!page.Asking) return;
            page.AskHeading = Shop(GlassCoText.AskHeading);
            page.AskTitle = Shop(GlassCoText.AskTitle);
            page.AskText = c.Book.Count == 1 ? Shop(GlassCoText.AskOneLine, CoinsText(c.Total))
                : Shop(GlassCoText.AskManyLines, c.Book.Count, CoinsText(c.Total));
            page.AskPayEnabled = c.Total <= State.Coins;
            page.AskPay = page.AskPayEnabled ? Shop(GlassCoText.AskPay, CoinsText(c.Total))
                : Shop(GlassCoText.AskShort, CoinsText(c.Total - State.Coins));
            page.AskLeave = Shop(GlassCoText.AskLeave);
            page.AskLeaveFocused = c.LeaveWithoutPaying;
        }

        private void AddHints(GlassCoPage page)
        {
            void Hint(GlassCoText text, params string[] keys) => page.Hints.Add(new KeyValuePair<string[], string>(keys, Shop(text)));
            switch (_counter.Level)
            {
                case CounterLevel.Leaving:
                    Hint(GlassCoText.HintChoose, "\u2190", "\u2192");
                    Hint(GlassCoText.HintConfirm, "A");
                    Hint(GlassCoText.HintStay, "B");
                    break;
                case CounterLevel.Book:
                    Hint(GlassCoText.HintLine, "\u2191\u2193");
                    Hint(GlassCoText.HintAmount, "less", "more");
                    Hint(GlassCoText.HintCrossOut, "del");
                    Hint(GlassCoText.HintBell, "pay");
                    Hint(GlassCoText.HintBack, "B");
                    break;
                default:
                    Hint(GlassCoText.HintShelf, "\u2190\u2191\u2193\u2192");
                    if (!_counter.OnTools) Hint(GlassCoText.HintAmount, "less", "more");
                    Hint(GlassCoText.HintAdd, "A");
                    Hint(GlassCoText.HintBook, "tab");
                    Hint(GlassCoText.HintBell, "pay");
                    Hint(GlassCoText.HintLeave, "B");
                    break;
            }
        }

        private string GlassDelivery() =>
            Shop(GlassCoText.GlassLine, Shop(GlassCoText.GlassVia), Shop(GlassCoText.GlassWhen));

        private string ToolsDelivery() =>
            Shop(GlassCoText.ToolsLine, Shop(GlassCoText.ToolsVia), Shop(GlassCoText.ToolsWhen));

        private string ItemName(OrderBookLine line) => line.IsGlass ? At(_sheetNames, line.Sheet) : DrawerName(line.ToolId);

        private string DrawerName(string toolId)
        {
            for (var i = 0; i < GlassCounter.Tools.Count; i++)
                if (GlassCounter.Tools[i] == toolId) return At(_drawerNames, i);
            return toolId;
        }

        private string SpokenItem(HaleSpeech speech) =>
            speech.ToolId != null ? DrawerName(speech.ToolId) : speech.Sheet >= 0 ? At(_sheetNames, speech.Sheet) : "";

        private bool IsOnTheTray(string family) => !_counter.OnTools && GlassSheets.Families[_counter.Sheet] == family;

        // Os textos do balcão trazem o "m²": aqui vai só o número.
        private static string Number(double squareMeters) =>
            Metres(squareMeters).Replace(" m\u00B2", "");

        private string LowerFamily(string family) => Lower(FamilyPlural(family));

        private static string Lower(string text) =>
            text.ToLower(LocalizationSettings.SelectedLocale?.Identifier.CultureInfo ?? CultureInfo.InvariantCulture);

        private string Shop(GlassCoText text) => At(_glassCoTexts, (int)text);

        private string Shop(GlassCoText text, params object[] args) => At(_glassCoTexts, (int)text, args);
    }
}
