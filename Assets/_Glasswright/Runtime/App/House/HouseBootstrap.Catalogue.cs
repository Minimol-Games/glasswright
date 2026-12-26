using System;
using System.Collections.Generic;
using System.Globalization;
using Glasswright.Core.House;
using Glasswright.Core.Flow;
using Glasswright.Framework.Input;
using Glasswright.Framework.Reading;
using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // E04 · o catálogo de discos por correspondência: abre pela revista em cima do gabinete ou por uma divisória vaga, e
    // volta ao gramofone. A regra é do RecordCatalogue; aqui só se montam os textos (HTML: SCR.discos).
    public sealed partial class HouseBootstrap
    {
        [Header("Catálogo de discos (E04)")]
        [SerializeField] private RecordCatalogueView _catalogueView;

        [Tooltip("Os textos fixos, na ordem do CatalogueText.")]
        [SerializeField] private LocalizedString[] _catalogueTexts = new LocalizedString[0];

        private RecordCatalogue _catalogue;
        private IDisposable _catalogueLayer;

        /// <summary>A tela do catálogo (para os testes).</summary>
        internal RecordCatalogueView CatalogueScreen => _catalogueView;

        /// <summary>O catálogo aberto, ou null (para os testes).</summary>
        internal RecordCatalogue Catalogue => _catalogue;

        /// <summary>Abre o catálogo, na página do disco quando vier um (HTML: GWL8.open("discos", id)).</summary>
        internal void OpenCatalogue(string recordId = null)
        {
            if (_catalogueView == null || _catalogueView.Shown || Owner == null) return;
            _catalogue = new RecordCatalogue(State, _content, recordId);
            _catalogueLayer ??= Owner.Open(InputLayer.Paper);
            _catalogueView.Show(CatalogueContent(), Reading.LastVia == InputVia.Gamepad, new CatalogueActions
            {
                Press = k => InTheCatalogue(c => c.Press(k)),
                Select = id => InTheCatalogue(c => c.Select(id)),
                Page = i => InTheCatalogue(c => c.TurnTo(i)),
                Play = id => InTheCatalogue(c => c.Play(id)),
                Note = () => InTheCatalogue(c => c.Note()),
                CrossOut = id => InTheCatalogue(c => c.CrossOut(id)),
                Post = () => InTheCatalogue(c => c.Post()),
                KeepReceipt = () => InTheCatalogue(c => c.KeepReceipt()),
                Leave = () => InTheCatalogue(c => c.Press(CatalogueKey.Back)),
                Gallery = ShowTheGalleryFolderFromTheCatalogue,
            });
        }

        private void InTheCatalogue(Action<RecordCatalogue> act)
        {
            if (_catalogue == null) return;
            var record = State.RecordOnPlatter;
            var playing = State.RecordPlaying;
            act(_catalogue);
            if (record != State.RecordOnPlatter || playing != State.RecordPlaying)
            {
                // HTML: tocar → cr.vitrola.enter: corda nova, e a legenda do disco espera embaixo do catálogo.
                Spring.Wind();
                SyncGramophone(null);
                ShowPlain(NowPlaying());
            }
            if (!_catalogue.HasLeft)
            {
                _catalogueView.Refresh(CatalogueContent());
                return;
            }
            LeaveCatalogue();
            FillSleeves();
            SyncGramophone(Gramophone.CatalogueSpot);
        }

        // HTML: mostrar, como na Glass Co.
        private void ShowTheGalleryFolderFromTheCatalogue()
        {
            if (_catalogue == null || _catalogue.Missing == 0 || !GuidanceRules.CanPointToGallery(State, _content)) return;
            LeaveCatalogue();
            GoToTheGalleryFolder();
        }

        // A camada sai no quadro seguinte, para a tecla que fechou o catálogo não chegar ao gramofone.
        private async void LeaveCatalogue()
        {
            _catalogue = null;
            _catalogueView.Close();
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            if (_catalogueView != null && _catalogueView.Shown) return;
            _catalogueLayer?.Dispose();
            _catalogueLayer = null;
        }

        // ---------- os textos ----------

        private CataloguePage CatalogueContent()
        {
            var page = new CataloguePage
            {
                Close = Say(CatalogueText.Close),
                Title = Say(CatalogueText.Title),
                Subtitle = Say(CatalogueText.Subtitle),
                Coins = State.Coins.ToString(CultureInfo.InvariantCulture),
                CoinsUnit = CoinsUnit(State.Coins),
                InTheTin = Shop(GlassCoText.InTheTin),
            };
            AddCabinet(page);
            AddCataloguePage(page);
            AddChosenRecord(page);
            AddCoupon(page);
            if (_catalogue.Receipt != null) AddCouponReceipt(page);
            AddCatalogueHints(page);
            return page;
        }

        private void AddCabinet(CataloguePage page)
        {
            var c = _catalogue;
            var playing = State.RecordPlaying;
            var onPlatter = State.RecordOnPlatter;
            page.Stopped = !playing;
            page.Platter = playing ? GramophonePapers.LabelColor(RecordOnPlatterIndex) : new Color32(58, 48, 40, 255);
            page.NowPlaying = playing ? Say(CatalogueText.Playing, RecordTitle(onPlatter), Text(RecordInfo(onPlatter).Players))
                : Say(CatalogueText.Stopped);
            var owned = RecordCabinet.CatalogCount(State);
            page.CabinetHeading = Say(CatalogueText.CabinetHeading, owned);
            for (var i = 0; i <= c.Records.Count; i++)
            {
                var id = c.RecordAt(i);
                var house = i == c.Records.Count;
                var kind = RecordCabinet.Slot(State, _content, id);
                page.Slots.Add(new CatalogueSlot
                {
                    RecordId = id,
                    Kind = kind,
                    Number = house ? Text(_sleeveHouse) : Format(_sleeveNumber, RecordIndex(id)),
                    Title = house ? RecordTitle(id) : null,
                    Date = kind == RecordSlotKind.OnTheWay ? RecordArrival(id) : null,
                    Label = GramophonePapers.LabelColor(RecordIndex(id)),
                    Playing = playing && onPlatter == id,
                    Focused = c.OnCabinet && c.CabinetIndex == i,
                });
            }
            page.CabinetNote = c.OnCabinet ? CabinetSlotNote(c.RecordAt(c.CabinetIndex))
                : RecordCabinet.IsFull(State, _content) ? Text(_cabinetFull)
                : Say(owned > 0 ? CatalogueText.CabinetChoose : CatalogueText.CabinetEmpty);
        }

        private string CabinetSlotNote(string id) => RecordCabinet.Slot(State, _content, id) switch
        {
            RecordSlotKind.Owned => Say(CatalogueText.PlayThis, RecordTitle(id)),
            RecordSlotKind.OnTheWay => Format(_recordComing, RecordArrival(id)),
            RecordSlotKind.Vacant => Text(_recordVacant),
            _ => Text(_recordNotInDemo),
        };

        private void AddCataloguePage(CataloguePage page)
        {
            var c = _catalogue;
            page.CoverHeading = Say(CatalogueText.CoverHeading);
            page.CoverTitle = Say(CatalogueText.CoverTitle);
            page.CoverLine = Say(CatalogueText.CoverLine);
            page.PageIndex = c.Page;
            page.PageCount = c.PageCount;
            page.PageFoot = Say(CatalogueText.PageFoot, c.Page + 1, c.PageCount);
            var first = c.Page * RecordCatalogue.PageSize;
            for (var i = first; i < c.Records.Count && i < first + RecordCatalogue.PageSize; i++)
            {
                var id = c.Records[i];
                page.Rows.Add(new CatalogueRow
                {
                    RecordId = id,
                    Number = RecordIndex(id).ToString(CultureInfo.InvariantCulture),
                    Title = RecordTitle(id),
                    Players = Text(RecordInfo(id).Players),
                    Label = GramophonePapers.LabelColor(RecordIndex(id)),
                    Price = CoinsText(_content.RecordPrice(id)),
                    Stamp = RecordStamp(id, true),
                    Selected = id == c.Selected,
                    Focused = !c.OnCabinet && id == c.Selected,
                    Faded = c.StateOf(id) == CatalogueRecordState.NotInDemo,
                });
            }
        }

        // O carimbo de um disco; o do cupom e o do pedido só aparecem na lista.
        private CatalogueStamp RecordStamp(string id, bool onTheList) => _catalogue.StateOf(id) switch
        {
            CatalogueRecordState.NotInDemo => new CatalogueStamp(Say(CatalogueText.NotInDemo), CatalogueStampInk.Grey),
            CatalogueRecordState.Owned => new CatalogueStamp(Say(CatalogueText.InCabinet), CatalogueStampInk.Green),
            CatalogueRecordState.OnTheWay when onTheList =>
                new CatalogueStamp(Say(CatalogueText.Ordered, RecordArrival(id)), CatalogueStampInk.Blue),
            CatalogueRecordState.OnCoupon when onTheList => new CatalogueStamp(Say(CatalogueText.OnCoupon), CatalogueStampInk.GreenDashed),
            _ => null,
        };

        private void AddChosenRecord(CataloguePage page)
        {
            var id = _catalogue.Selected;
            var info = RecordInfo(id);
            page.RecordLabel = Text(info.Label);
            page.RecordTitle = RecordTitle(id);
            page.RecordPlayers = Text(info.Players);
            page.RecordDescription = Text(info.About);
            page.RecordCover = Text(info.Cover);
            page.RecordColor = GramophonePapers.LabelColor(RecordIndex(id));
            page.RecordStamp = RecordStamp(id, false);
            switch (_catalogue.StateOf(id))
            {
                case CatalogueRecordState.NotInDemo:
                    page.RecordNote = Text(_recordNotInDemo);
                    break;
                case CatalogueRecordState.Owned:
                    page.RecordNote = Say(CatalogueText.InCabinetNote);
                    break;
                case CatalogueRecordState.OnTheWay:
                    page.TagWhen = Say(CatalogueText.TagWhen, RecordArrival(id));
                    page.TagVia = Say(CatalogueText.TagVia);
                    page.TagNote = Say(CatalogueText.TagNote);
                    break;
                case CatalogueRecordState.OnCoupon:
                    page.NoteButton = Say(CatalogueText.CrossOff);
                    page.NoteEnabled = page.NoteCrossesOff = true;
                    break;
                default:
                    page.NoteEnabled = !_catalogue.CouponIsFull;
                    page.NoteButton = page.NoteEnabled ? Say(CatalogueText.Note, CoinsText(_content.RecordPrice(id)))
                        : Say(CatalogueText.CouponFull);
                    break;
            }
        }

        private void AddCoupon(CataloguePage page)
        {
            var c = _catalogue;
            page.CouponHeading = Say(CatalogueText.CouponHeading);
            page.CouponHow = Say(CatalogueText.CouponHow);
            if (c.Coupon.Count == 0) page.CouponEmpty = Say(CatalogueText.CouponEmpty);
            foreach (var id in c.Coupon)
                page.Coupon.Add(new CatalogueCouponLine(id, RecordTitle(id), CoinsText(_content.RecordPrice(id))));
            page.Sum = Say(CatalogueText.Sum, CoinsText(c.Total));
            page.Tin = Say(CatalogueText.InTin, CoinsText(State.Coins));
            page.Short = c.Missing > 0;
            page.SendEnabled = c.CanPost;
            if (!page.Short)
            {
                page.Stays = Say(CatalogueText.Stays, CoinsText(State.Coins - c.Total));
                page.Send = Say(CatalogueText.Send);
                page.SendNote = Say(CatalogueText.Arrives, ShortDate(c.ArrivalDay));
                return;
            }
            page.Stays = page.Send = Say(CatalogueText.Missing, CoinsText(c.Missing));
            var gallery = GuidanceRules.CanPointToGallery(State, _content);
            page.SendNote = gallery ? Say(CatalogueText.GalleryBuys) : Say(CatalogueText.MissingLine, CoinsText(c.Missing));
            if (gallery) page.GalleryButton = Say(CatalogueText.ShowFolder);
        }

        private void AddCouponReceipt(CataloguePage page)
        {
            var receipt = _catalogue.Receipt;
            var titles = new List<string>();
            foreach (var id in receipt.RecordIds) titles.Add(RecordTitle(id));
            page.ReceiptStamp = Say(CatalogueText.ReceiptStamp, ShortDate(State.Day));
            page.ReceiptTitle = Say(CatalogueText.ReceiptTitle);
            page.ReceiptBody = Say(CatalogueText.ReceiptBody, string.Join(", ", titles), CoinsText(receipt.Total));
            page.ReceiptWhen = Say(CatalogueText.ReceiptWhen, ShortDate(receipt.ArrivalDay));
            page.ReceiptButton = Say(CatalogueText.ReceiptButton);
        }

        private void AddCatalogueHints(CataloguePage page)
        {
            void Hint(string text, params string[] keys) => page.Hints.Add(new KeyValuePair<string[], string>(keys, text));
            if (_catalogue.Receipt != null)
            {
                Hint(Lower(page.ReceiptButton), "A");
                return;
            }
            if (_catalogue.OnCabinet)
            {
                Hint(Say(CatalogueText.HintSlot), "\u2190\u2191\u2193\u2192");
                Hint(Say(CatalogueText.HintPlay), "A");
                Hint(Say(CatalogueText.HintToCatalogue), "tab");
            }
            else
            {
                Hint(Say(CatalogueText.HintRecord), "\u2191\u2193");
                Hint(Say(CatalogueText.HintPage), "\u2190\u2192");
                Hint(Say(CatalogueText.HintNote), "A");
                Hint(Say(CatalogueText.HintSend), "pay");
                Hint(Say(CatalogueText.HintToCabinet), "tab");
            }
            Hint(Say(CatalogueText.HintBack), "B");
        }

        private string RecordArrival(string id) => ShortDate(RecordCabinet.ArrivalDay(State, id).GetValueOrDefault());

        private RecordInfoText RecordInfo(string id) => Array.Find(_recordInfo, r => r.Id == id);

        private string Say(CatalogueText text) => At(_catalogueTexts, (int)text);

        private string Say(CatalogueText text, params object[] args) => At(_catalogueTexts, (int)text, args);
    }
}
