using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Glasswright.Core.Calendar;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.Notebook;
using Glasswright.Core.State;
using Glasswright.Core.Windows;
using Glasswright.Framework.Input;
using Glasswright.Framework.Reading;
using Glasswright.House;
using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Glasswright.App.House
{
    // E07 · o caderno da oficina: abre pela estação da loja, pela tecla Y, pela pausa e pela confirmação do dia; os
    // atalhos fecham o papel e terminam com o foco no objeto (HTML: GWL8 SCR.cad, NV.cadAbrir, irCasa, irMapa).
    public sealed partial class HouseBootstrap
    {
        [Header("Caderno da oficina (E07)")]
        [SerializeField] private NotebookView _notebook;

        [Tooltip("Y no teclado e no gamepad, só na loja (HTML: Pf(Is(\"cad\"))).")]
        [SerializeField] private InputActionReference _notebookKey;

        [Tooltip("A pílula da loja: \"{0} Caderno\" (7f43e738).")]
        [SerializeField] private LocalizedString _pillNotebook;

        [Tooltip("Os textos fixos, na ordem do NotebookText.")]
        [SerializeField] private LocalizedString[] _notebookTexts = new LocalizedString[0];

        [Tooltip("O botão do passo, na ordem do NotebookPlace a partir de OrderGlassHere ({0} = xelins).")]
        [SerializeField] private LocalizedString[] _notebookButtons = new LocalizedString[0];

        [Tooltip("O \"Onde\" de cada botão, na mesma ordem ({0} = o lugar do cliente, no mapa).")]
        [SerializeField] private LocalizedString[] _notebookWheres = new LocalizedString[0];

        [Tooltip("Os oito passos da trilha e, no fim, \"Planta\" e \"Despacho\" (a medida e a entrega por correio).")]
        [SerializeField] private LocalizedString[] _notebookSteps = new LocalizedString[0];

        [Tooltip("O título das linhas de \"Depois\", na ordem do LaterKind.")]
        [SerializeField] private LocalizedString[] _notebookLater = new LocalizedString[0];

        [Tooltip("A linha de baixo de \"Depois\", na mesma ordem ({0} = xelins do pedido).")]
        [SerializeField] private LocalizedString[] _notebookLaterWhere = new LocalizedString[0];

        [Tooltip("Por onde vem cada coisa, na ordem do ArrivingKind.")]
        [SerializeField] private LocalizedString[] _notebookVia = new LocalizedString[0];

        [Tooltip("\"Chegou · …\" do vidro, do pacote e do disco.")]
        [SerializeField] private LocalizedString[] _notebookArrived = new LocalizedString[0];

        [Tooltip("O destinatário das cartas por correio, no pé delas (Title; HTML: NV.tx(\"para\", eid)).")]
        [SerializeField] private OrderTitleText[] _orderAddressees = new OrderTitleText[0];

        private static readonly string[] KeyNotebook = { "Y" };

        // HTML: /^(.*?)\s*\(([^)]*)\)\s*$/, o passo e o lugar entre parênteses.
        private static readonly Regex StepWithPlace = new Regex(@"^(.*?)\s*\(([^)]*)\)\s*$");

        private const string FolderStation = "cav";
        private const int PlanStep = OrderTrail.StepCount;
        private const int DispatchStep = PlanStep + 1;
        private const int MeasureStep = 1;
        private const int DeliveryStep = OrderTrail.StepCount - 1;

        private IDisposable _notebookLayer;

        /// <summary>O caderno (para os testes).</summary>
        internal NotebookView Notebook => _notebook;

        /// <summary>
        /// Abre o caderno na página Hoje, na loja, com o foco na estação dele (HTML: St.go("caderno"), GWL8.open("cad")).
        /// </summary>
        internal void OpenNotebook()
        {
            if (_notebook == null || _notebook.Shown || Owner == null) return;
            Unzoom();
            if (Navigation.Current != RoomIds.Shop) Navigation.Enter(RoomIds.Shop);
            _input.Focus(_house.Find(RoomIds.Shop).Station(NotebookStation));
            var step = TodayPage.Now(State, _content);
            var later = TodayPage.Later(State, _content);
            LettersPage.Open(State, _content);
            _notebookLayer ??= Owner.Open(InputLayer.Paper);
            _notebook.Closed -= OnNotebookClosed;
            _notebook.Closed += OnNotebookClosed;
            _notebook.Show(TodayContent(step, later), Reading.LastVia == InputVia.Gamepad, new NotebookActions
            {
                Step = () => GoToThePlace(step.Place),
                Later = i => GoToThePlace(LaterPlace(later[i])),
                Orders = OrdersContent,
                Letters = LettersContent,
                Craft = CraftContent,
                OrderStep = id => GoToThePlace(OrdersPage.StepOf(State, _content, id)?.Place ?? NotebookPlace.None),
                Shop = () => GoToThePlace(NotebookPlace.GlassCo),
            });
        }

        // A camada sai no quadro seguinte, para a tecla que fechou o caderno não chegar à casa.
        private async void OnNotebookClosed()
        {
            _notebook.Closed -= OnNotebookClosed;
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            if (_notebook != null && _notebook.Shown) return;
            _notebookLayer?.Dispose();
            _notebookLayer = null;
        }

        // HTML: o f de cada d em depois().
        private NotebookPlace LaterPlace(LaterKind kind)
        {
            switch (kind)
            {
                case LaterKind.ReadMail: return NotebookPlace.Mail;
                case LaterKind.BuildGallery:
                case LaterKind.CrateGallery: return NotebookPlace.Table;
                case LaterKind.ShipGallery:
                case LaterKind.UnloadCart: return NotebookPlace.Cart;
                case LaterKind.AcceptGuarded: return NotebookPlace.OrderBoard;
                case LaterKind.OrderGlassHere: return NotebookPlace.OrderGlassHere;
                case LaterKind.BuyGlass: return NotebookPlace.GlassCo;
                case LaterKind.GalleryFolder: return NotebookPlace.GalleryFolder;
                case LaterKind.TurnPage: return NotebookPlace.Calendar;
                default: return NotebookPlace.None;
            }
        }

        private void GoToThePlace(NotebookPlace place)
        {
            switch (place)
            {
                case NotebookPlace.OrderGlassHere: OrderGlassFromTheNotebook(); break;
                case NotebookPlace.GlassCo: GoToTheMap(TownMap.GlassCo); break;
                case NotebookPlace.Map: GoToTheMap(State.CurrentOrder); break;
                case NotebookPlace.GalleryFolder: GoToTheStation(RoomIds.Workshop, FolderStation); break;
                case NotebookPlace.Table: GoToTheStation(RoomIds.Workshop, TableStation); break;
                case NotebookPlace.Calendar: GoToTheStation(RoomIds.Shop, CalendarStation); break;
                case NotebookPlace.Mail: GoToTheStation(RoomIds.Shop, MailStation); break;
                case NotebookPlace.OrderBoard: GoToTheStation(RoomIds.Shop, BoardStation); break;
                case NotebookPlace.Crate: GoToTheStation(RoomIds.Yard, CrateYardStation); break;
                case NotebookPlace.Cart: GoToTheStation(RoomIds.Yard, CartStation); break;
            }
        }

        // HTML: irCasa: o cômodo e o foco no objeto (o Bt de 1,3 s esperava a câmera, que aqui corta).
        private void GoToTheStation(string room, string station)
        {
            Unzoom();
            if (Navigation.Current != room) Navigation.Enter(room);
            var h = _house.Find(room).Station(station);
            if (h != null) _input.Focus(h);
        }

        // HTML: irMapa: o mapa sai pela porta da rua, com o foco no destino.
        private void GoToTheMap(string destination)
        {
            Unzoom();
            if (Navigation.Current != RoomIds.Shop) Navigation.Enter(RoomIds.Shop);
            Navigation.OpenScreen(ScreenIds.Map);
            var pin = MapView != null && destination != null ? MapView.Pin(destination) : null;
            if (pin != null && pin.Hotspot != null && pin.isActiveAndEnabled) _input.Focus(pin.Hotspot);
        }

        // HTML: NV.galPedirFalta(NV.vidFalta(al)) e a legenda do pedido.
        private void OrderGlassFromTheNotebook()
        {
            var target = GuidanceRules.GlassTarget(State);
            if (target == null) return;
            if (GalleryFlow.QuickOrder(State, _content, GlassFlow.Shortfall(State, _content, target)) <= 0) return;
            ShowPlain(WeekendWording.Apply(NotebookFormat(NotebookText.Ordered, GlassList(State.Glass.Ordered)), Language, State.Day));
        }

        // ---------- a página Hoje ----------

        /// <summary>Os textos da página Hoje (HTML: pgHoje).</summary>
        internal NotebookToday TodayContent(TodayStep step, IReadOnlyList<LaterKind> later)
        {
            var words = WordsOf(step);
            var openCount = TodayPage.OpenOrders(State, _content).Count;
            var page = new NotebookToday
            {
                Close = NotebookLine(NotebookText.Close),
                Title = NotebookLine(NotebookText.Title),
                Date = LongDate(State.Day),
                Coins = State.Coins.ToString(),
                CoinsUnit = CoinsUnit(State.Coins),
                InTheTin = NotebookLine(NotebookText.InTheTin),
                TabLine = NotebookLine(NotebookText.TabToday),
                HintChoose = NotebookLine(NotebookText.Choose),
                HintStep = NotebookLine(NotebookText.DoTheStep),
                HintOpen = NotebookLine(NotebookText.Open),
                HintClose = NotebookLine(NotebookText.CloseHint),
                OrdersTab = NotebookLine(NotebookText.Orders),
                OrdersTabLine = openCount == 0 ? NotebookLine(NotebookText.NoneOpen)
                    : NotebookFormat(openCount == 1 ? NotebookText.OneOpen : NotebookText.ManyOpen, openCount),
                LettersTab = NotebookLine(NotebookText.Letters),
                LettersTabLine = LettersTabLine(LettersPage.Kept(State, _content).Count),
                AnyNewLetter = LettersPage.NewCount(State, _content) > 0,
                CraftTab = NotebookLine(NotebookText.Craft),
                CraftTabLine = NotebookLine(NotebookText.CraftTabLine),
                HintTab = NotebookLine(NotebookText.HintTab),
                Heading = NotebookLine(NotebookText.Today),
                NowHeading = NotebookLine(NotebookText.Now),
                OrderCaption = step.OrderId != null ? OrderTitle(step.OrderId) + " \u00B7 " + OrderClient(step.OrderId) : null,
                Step = words.Name.Length > 0 ? words.Name : NotebookLine(NotebookText.NothingPending),
                Button = words.Button,
                Where = words.Where,
                Detail = words.Detail,
                LaterHeading = NotebookLine(NotebookText.Later),
                ArrivalsHeading = NotebookLine(NotebookText.OnTheWay),
                ArrivalsEmpty = NotebookLine(NotebookText.NothingOnTheWay),
                OrdersHeading = NotebookLine(NotebookText.OpenOrders),
                TinHeading = NotebookLine(NotebookText.TinTitle),
                TinCoins = CoinsText(State.Coins),
            };
            AddGlass(page, step.OrderId);
            foreach (var kind in later)
                page.Later.Add(new NotebookRow(IconOf(kind), At(_notebookLater, (int)kind),
                    At(_notebookLaterWhere, (int)kind, TodayPage.QuickOrderCost(State, _content))));
            var delivered = TodayPage.AnyDelivered(State, _content);
            if (step.TurnsThePage || delivered)
            {
                page.FootHeading = NotebookLine(step.TurnsThePage ? NotebookText.FreeTitle : NotebookText.IdleTitle);
                page.FootText = NotebookLine(step.TurnsThePage ? NotebookText.FreeText : NotebookText.IdleText);
            }
            AddArrivals(page);
            AddOrders(page, delivered);
            return page;
        }

        // O passo por extenso: o nome, o botão, o lugar e o texto de quando não há botão (HTML: destino).
        private (string Name, string Button, string Where, string Detail) WordsOf(TodayStep step)
        {
            var name = CapitalStepName(step.Kind, out var place);
            string button = null;
            if (step.Place != NotebookPlace.None)
            {
                var i = (int)step.Place - 1;
                button = At(_notebookButtons, i, step.Cost);
                place = step.Place == NotebookPlace.Map ? At(_notebookWheres, i, PlaceOf(State.CurrentOrder)) : At(_notebookWheres, i);
            }
            return (name, button, string.IsNullOrEmpty(place) ? null : NotebookFormat(NotebookText.Where, place), StepDetail(step));
        }

        // HTML: cap1(m ? m[1] : pp.curto) e m[2].
        private string CapitalStepName(NextStepKind kind, out string place)
        {
            place = null;
            if ((int)kind >= _stepNames.Length) return "";
            var text = WeekendWording.Apply(Text(_stepNames[(int)kind]), Language, State.Day);
            var m = StepWithPlace.Match(text);
            if (m.Success)
            {
                text = m.Groups[1].Value;
                place = m.Groups[2].Value;
            }
            return text.Length > 0 ? char.ToUpper(text[0]) + text.Substring(1) : text;
        }

        // HTML: pp.t, que só aparece sem botão: a falta de vidro com a Glass Co. ou a galeria ainda fechada.
        private string StepDetail(TodayStep step)
        {
            var target = GuidanceRules.GlassTarget(State);
            if (step.Place != NotebookPlace.None || target == null) return null;
            var active = GuidanceRules.HasActiveOrder(State);
            var title = OrderTitle(target);
            var missing = GlassList(GlassFlow.Shortfall(State, _content, target));
            return step.Kind switch
            {
                NextStepKind.BuyMissingGlass =>
                    NotebookFormat(active ? NotebookText.BuyActive : NotebookText.BuyFromBoard, title, missing),
                NextStepKind.EarnInGallery =>
                    NotebookFormat(active ? NotebookText.EarnActive : NotebookText.EarnFromBoard, title, missing),
                _ => null,
            };
        }

        // HTML: vidro(a.eid, !0), só quando falta, está pago ou espera no pátio.
        private void AddGlass(NotebookToday page, string orderId)
        {
            var list = ShoppingList.For(State, _content, orderId);
            if (list == null || list.SetAside) return;
            var missing = list.Any(ShoppingStatus.Missing);
            var yard = list.Any(ShoppingStatus.InTheYard);
            if (!missing && !yard && !list.Any(ShoppingStatus.Paid)) return;
            var slip = GlassSlip(list);
            page.Glass.AddRange(slip.Rows);
            page.GlassHeading = slip.Heading;
            page.GlassNote = slip.Note;
        }

        // HTML: vidro.
        private NotebookGlassSlip GlassSlip(ShoppingList list)
        {
            var missing = list.Any(ShoppingStatus.Missing);
            var slip = new NotebookGlassSlip();
            foreach (var r in list.Rows)
            {
                var status = r.Status switch
                {
                    ShoppingStatus.SetAside => NotebookLine(NotebookText.RowSetAside),
                    ShoppingStatus.InTheYard => NotebookLine(NotebookText.RowCargo),
                    ShoppingStatus.Paid => NotebookLine(NotebookText.RowPaid),
                    ShoppingStatus.InTheBook => NotebookLine(NotebookText.RowInTheBook),
                    ShoppingStatus.Missing => (r.Have > 0 ? NotebookFormat(NotebookText.Have, Metres(r.Have)) : "")
                        + NotebookFormat(NotebookText.Take, Metres(r.Missing), CoinsText(r.Cost)),
                    _ => NotebookLine(NotebookText.RowInStock),
                };
                slip.Rows.Add(new NotebookGlassRow(r.Status != ShoppingStatus.Missing, FamilyPlural(r.Family), Metres(r.Need), status));
            }
            slip.Heading = NotebookLine(missing ? NotebookText.ShoppingList : NotebookText.ThisWindow);
            slip.Note = missing ? NotebookFormat(NotebookText.StillToTake, CoinsText(list.Cost), CoinsText(State.Coins))
                : NotebookLine(list.SetAside ? NotebookText.SetAsideNote
                    : list.Any(ShoppingStatus.InTheYard) ? NotebookText.CargoNote
                    : list.Any(ShoppingStatus.Paid) ? NotebookText.PaidNote
                    : NotebookText.AllThere);
            if (list.Cost > State.Coins && TodayPage.GalleryBuys(State, _content))
                slip.Note += NotebookLine(NotebookText.GalleryBuys);
            return slip;
        }

        private void AddArrivals(NotebookToday page)
        {
            foreach (var tag in TodayPage.Arrivals(State))
            {
                string content;
                switch (tag.Kind)
                {
                    case ArrivingKind.Glass:
                        content = GlassOnTheWay(tag.Arrived ? State.Glass.Cargo : State.Glass.Ordered);
                        break;
                    case ArrivingKind.Package:
                        content = string.Join(" \u00B7 ", Names(_toolNames, tag.Arrived ? State.PackagesMailed : State.Package));
                        break;
                    case ArrivingKind.Record:
                        var ids = new List<string>();
                        foreach (var r in State.OrderedRecords)
                            if (r.Mailed == tag.Arrived && (tag.Arrived || r.ArrivalDay == tag.Day)) ids.Add(r.RecordId);
                        content = string.Join(" \u00B7 ", Names(_recordNames, ids));
                        break;
                    default:
                        var names = new List<string>();
                        foreach (var p in State.Pending)
                            if (!p.Mailed && !p.RecordsOnly) names.Add(p.Gallery ? "Sra. Pembroke" : ClientNames.First(OrderClient(p.OrderId)));
                        content = Format(_panelItemTexts[4], string.Join(", ", names));
                        break;
                }
                var when = tag.Arrived ? At(_notebookArrived, (int)tag.Kind)
                    : tag.Kind == ArrivingKind.Glass ? Text(_panelItemTexts[1])
                    : tag.Kind == ArrivingKind.Record ? Format(_panelItemTexts[3], ShortDate(tag.Day))
                    : Text(_panelItemTexts[2]);
                page.Arrivals.Add(new NotebookTag(content, At(_notebookVia, (int)tag.Kind) + " \u00B7 " + when, tag.Arrived));
            }
        }

        private void AddOrders(NotebookToday page, bool delivered)
        {
            var open = TodayPage.OpenOrders(State, _content);
            foreach (var id in open)
            {
                var at = OrderTrail.Of(State, _content, id).Current;
                page.Orders.Add(new NotebookRow(NotebookIcon.None, OrderTitle(id),
                    NotebookFormat(NotebookText.OrderLine, OrderClient(id), Math.Min(OrderTrail.StepCount, at + 1), StepName(id, at)),
                    CoinsText(PayPreview(id)), id));
            }
            page.OrdersEmpty = NotebookFormat(NotebookText.NoOpenOrders,
                NotebookLine(delivered ? NotebookText.PostmanComes : NotebookText.OrdersByPost));
            if (open.Count == 0) return;
            // HTML: a que está em curso, ou a primeira aberta.
            var next = GuidanceRules.HasActiveOrder(State) && open.Contains(State.CurrentOrder) ? State.CurrentOrder : open[0];
            page.TinLine = NotebookFormat(NotebookText.PaysOnDelivery, ClientNames.First(OrderClient(next)), CoinsText(PayPreview(next)));
        }

        // HTML: passoNome: por correio a medida vem da planta.
        private string StepName(string orderId, int step) =>
            At(_notebookSteps, step == MeasureStep && !_content.IsCityOrder(orderId) ? PlanStep : step);

        // ---------- a página Encomendas ----------

        /// <summary>Os textos da aba Encomendas, com a encomenda pedida (ou a que o jogo escolhe) aberta (HTML: pgEnc).</summary>
        internal NotebookOrders OrdersContent(string selected)
        {
            var listed = OrdersPage.Listed(State, _content);
            if (selected == null || !listed.Contains(selected)) selected = OrdersPage.Default(State, _content);
            var delivered = 0;
            var page = new NotebookOrders
            {
                Heading = NotebookLine(NotebookText.Orders),
                Selected = selected,
                FullGame = NotebookFormat(NotebookText.FullGame, OrdersPage.FullGameExtra),
                Empty = NotebookLine(NotebookText.OrdersAppearHere),
                HintChoose = NotebookLine(NotebookText.HintOrder),
                HintStep = NotebookLine(NotebookText.HintOrderStep),
            };
            foreach (var id in listed)
            {
                var done = State.Orders[id] == OrderStage.Delivered;
                if (done) delivered++;
                var at = OrderTrail.Of(State, _content, id).Current;
                var stamp = done ? NotebookStamp.Delivered : at == 0 ? NotebookStamp.New : NotebookStamp.None;
                page.Rows.Add(new NotebookOrderRow(id, OrderTitle(id), OrderClientAndPlace(id),
                    done ? NotebookLine(NotebookText.StampDelivered) : at == 0 ? NotebookLine(NotebookText.StampNew) : StepName(id, at), stamp));
            }
            var total = _content.OrderSequence.Count;
            page.Count = NotebookFormat(NotebookText.OrdersDelivered, delivered, total);
            page.ListNote = listed.Count == 0 ? NotebookLine(NotebookText.NoOrdersYet)
                : listed.Count < total ? NotebookFormat(NotebookText.OthersArrive, total - listed.Count) : null;
            if (selected != null) page.Sheet = OrderSheet(selected);
            return page;
        }

        // HTML: nomeCli e onde.
        private string OrderClientAndPlace(string orderId) => OrderClient(orderId) + " \u00B7 "
            + (_content.IsCityOrder(orderId) ? PlaceName(orderId) : NotebookFormat(NotebookText.ByLetter, PlaceOf(orderId)));

        private NotebookOrderSheet OrderSheet(string id)
        {
            var city = _content.IsCityOrder(id);
            var delivered = State.Orders[id] == OrderStage.Delivered;
            var shape = _content.StainedGlassShape(_content.OrderStainedGlass(id));
            var size = WindowSize.Of(shape);
            var paid = State.Receipts.TryGetValue(id, out var total);
            var sheet = new NotebookOrderSheet
            {
                Caption = OrderClientAndPlace(id),
                Title = OrderTitle(id),
                Size = OrdersPage.SizeKnown(State, id) ? NotebookFormat(NotebookText.SizeMeasured, size.Width, size.Height)
                    : NotebookLine(city ? NotebookText.SizeToTake : NotebookText.SizeOnPlan),
                Pay = delivered && paid ? NotebookFormat(NotebookText.Paid, CoinsText(total))
                    : NotebookFormat(delivered ? NotebookText.Agreed : NotebookText.Pays, CoinsText(PayPreview(id))),
            };
            if (_stainedGlassCatalog != null)
            {
                var glass = OrderGlass(id);
                sheet.WindowSize = new Vector2((float)glass.Width, (float)glass.Height);
                sheet.Silhouette = new Vector2[glass.Silhouette.Length];
                for (var i = 0; i < sheet.Silhouette.Length; i++)
                    sheet.Silhouette[i] = new Vector2((float)glass.Silhouette[i].x, (float)glass.Silhouette[i].y);
                if (delivered) sheet.Picture = WindowPicture(id);
            }
            var trail = OrderTrail.Of(State, _content, id);
            for (var i = 0; i < OrderTrail.StepCount; i++)
                sheet.Steps.Add(new NotebookStepMark(i == DeliveryStep && !city ? At(_notebookSteps, DispatchStep) : StepName(id, i),
                    trail.Done[i], i == trail.Current));

            if (delivered) AddReceipt(sheet, id, total);
            else AddNote(sheet, id);
            return sheet;
        }

        // HTML: cbc87168 e 735b9b2e, com o detalhe das partes de de.recibos[].det.
        private void AddReceipt(NotebookOrderSheet sheet, string id, int total)
        {
            sheet.Delivered = NotebookLine(NotebookText.StampDelivered)
                + (State.DispatchDay.TryGetValue(id, out var day) ? " \u00B7 " + ShortDate(day) : "");
            sheet.ReceiptHeading = NotebookLine(NotebookText.Receipt);
            var status = OrdersPage.Receipt(State, id);
            if (status != ReceiptStatus.Paid)
            {
                sheet.ReceiptNote = NotebookLine(status == ReceiptStatus.InTheMail ? NotebookText.ReceiptInMail : NotebookText.ReceiptOnTheWay);
                return;
            }
            sheet.ReceiptFrom = NotebookFormat(NotebookText.ReceivedFrom, OrderClient(id));
            sheet.ReceiptAmount = "<b>" + CoinsText(total) + "</b>";
            sheet.ReceiptNote = ReceiptDetail(id);
        }

        // HTML: de.recibos[].det; null sem as partes.
        private string ReceiptDetail(string id)
        {
            if (!State.ReceiptParts.TryGetValue(id, out var parts)) return null;
            var words = new List<string>();
            if (parts.Letter != 0) words.Add(NotebookFormat(NotebookText.PartLetter, parts.Letter));
            if (parts.Pieces != 0) words.Add(NotebookFormat(NotebookText.PartPieces, parts.Pieces));
            if (parts.Dirty != 0) words.Add(NotebookFormat(NotebookText.PartDirty, parts.Dirty));
            if (parts.Level != 0) words.Add(NotebookFormat(NotebookText.PartLevel, parts.Level));
            return words.Count > 0 ? string.Join(", ", words) : null;
        }

        // O bilhete amarelo e a lista de vidro de uma encomenda aberta.
        private void AddNote(NotebookOrderSheet sheet, string id)
        {
            var note = OrdersPage.Note(State, _content, id);
            if (OrdersPage.StepOf(State, _content, id) is { } step)
            {
                var words = WordsOf(step);
                sheet.NoteHeading = NotebookLine(note == OrderNote.Now ? NotebookText.Now : NotebookText.OwnStep);
                sheet.Step = words.Name;
                sheet.Where = words.Where;
                sheet.Button = words.Button;
                sheet.Detail = words.Detail;
            }
            else
            {
                var inMail = note == OrderNote.LetterInMail;
                sheet.NoteHeading = NotebookLine(NotebookText.Queued);
                sheet.Step = NotebookLine(inMail ? NotebookText.LetterInMail : NotebookText.Waiting);
                sheet.Detail = NotebookLine(inMail ? NotebookText.LetterInMailText : NotebookText.WaitingText);
            }
            var list = OrdersPage.Glass(State, _content, id);
            if (list == null) return;
            sheet.Glass = GlassSlip(list);
            if (OrdersPage.ShopShortcut(State, _content, list)) sheet.ShopButton = NotebookLine(NotebookText.GoToShop);
        }

        private static NotebookIcon IconOf(LaterKind kind)
        {
            switch (kind)
            {
                case LaterKind.ReadMail: return NotebookIcon.Letter;
                case LaterKind.BuildGallery:
                case LaterKind.CrateGallery:
                case LaterKind.ShipGallery:
                case LaterKind.GalleryFolder: return NotebookIcon.Gallery;
                default: return NotebookIcon.Clock;
            }
        }

        private string NotebookLine(NotebookText text) => At(_notebookTexts, (int)text);

        private string NotebookFormat(NotebookText text, params object[] args) => At(_notebookTexts, (int)text, args);

        private static string At(LocalizedString[] list, int i, params object[] args) =>
            i < 0 || i >= list.Length ? "" : args.Length > 0 ? Format(list[i], args) : list[i].GetLocalizedString();

        // HTML: xelT.
        private string CoinsText(int n) => NotebookFormat(n == 1 ? NotebookText.OneShilling : NotebookText.Shillings, n);

        private string CoinsUnit(int n) => NotebookFormat(n == 1 ? NotebookText.OneShilling : NotebookText.Shillings, "").Trim();

        private static string Metres(double m2)
        {
            var culture = LocalizationSettings.SelectedLocale?.Identifier.CultureInfo;
            return GlassRules.FormatSquareMeters(m2, culture != null ? culture.NumberFormat.NumberDecimalSeparator[0] : ',');
        }

        // HTML: NV.pagaPrev.
        private int PayPreview(string orderId) => MailDesk.OrderCard(State, _content, orderId).PayPreview;

        // HTML: "1,2 m² de rubis · 0,4 m² de âmbares", as famílias em minúsculas.
        private string GlassOnTheWay(GlassAmounts glass)
        {
            var culture = LocalizationSettings.SelectedLocale?.Identifier.CultureInfo ?? System.Globalization.CultureInfo.InvariantCulture;
            var parts = new List<string>();
            foreach (var f in glass.Families)
                parts.Add(Format(_panelItemTexts[0], Metres(glass.Get(f)), FamilyPlural(f).ToLower(culture)));
            return string.Join(" \u00B7 ", parts);
        }

        // HTML: famN, as famílias da prancheta (Rubis, Âmbares…).
        private string FamilyPlural(string family)
        {
            var i = Array.IndexOf(GlassFlow.Families, family);
            return i >= 0 && i < _panelFamilies.Length ? Text(_panelFamilies[i]) : family;
        }
    }
}
