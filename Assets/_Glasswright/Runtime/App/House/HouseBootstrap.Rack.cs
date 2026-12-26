using System;
using System.Collections.Generic;
using System.Globalization;
using Glasswright.Core.Calendar;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using Glasswright.Framework.Reading;
using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // E03 · o registro da estante: abre de perto, na estante de vidros da oficina, e volta a ela. A regra é do RackLedger;
    // aqui só se montam os textos (HTML: SCR.est).
    public sealed partial class HouseBootstrap
    {
        [Header("Registro da estante (E03)")]
        [SerializeField] private RackLedgerView _rackView;

        [Tooltip("Os textos, na ordem do RackText.")]
        [SerializeField] private LocalizedString[] _rackTexts = new LocalizedString[0];

        private RackLedger _rack;
        private IDisposable _rackLayer;

        /// <summary>A tela do registro (para os testes).</summary>
        internal RackLedgerView RackScreen => _rackView;

        /// <summary>Abre o registro (HTML: NV.t6Estante).</summary>
        internal void OpenRackLedger()
        {
            if (_rackView == null || _rackView.Shown || Owner == null) return;
            _rack = new RackLedger(State, _content);
            _rackLayer ??= Owner.Open(InputLayer.Paper);
            _rackView.Show(RackContent(), Reading.LastVia == InputVia.Gamepad, new RackActions
            {
                Select = f => InTheRackLedger(r => r.Select(f)),
                Move = step => InTheRackLedger(r => r.Move(step)),
                Shop = () => LeaveRackLedger(() => GoToTheMap(TownMap.GlassCo)),
                Gallery = () => LeaveRackLedger(GoToTheGalleryFolder),
                Leave = () => LeaveRackLedger(null),
            });
        }

        private void InTheRackLedger(Action<RackLedger> act)
        {
            if (_rack == null) return;
            act(_rack);
            _rackView.Refresh(RackContent());
        }

        // A camada sai no quadro seguinte, para a tecla que fechou o registro não chegar à casa.
        private async void LeaveRackLedger(Action then)
        {
            if (_rack == null) return;
            _rack = null;
            _rackView.Close();
            then?.Invoke();
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            if (_rackView != null && _rackView.Shown) return;
            _rackLayer?.Dispose();
            _rackLayer = null;
        }

        private RackPage RackContent()
        {
            var open = GlassCoFlow.IsOpen(State, _content);
            var page = new RackPage
            {
                Close = Rack(RackText.Close),
                Title = Rack(RackText.Title),
                Subtitle = Rack(RackText.Subtitle),
                Coins = State.Coins.ToString(CultureInfo.InvariantCulture),
                CoinsUnit = CoinsUnit(State.Coins),
                InTheTin = Shop(GlassCoText.InTheTin),
                ShelfNote = Rack(RackText.ShelfNote),
                Heading = Rack(RackText.Heading),
                SheetTitle = Rack(RackText.SheetTitle),
                AdaNote = Rack(RackText.AdaNote),
                ColumnFamily = Rack(RackText.ColumnFamily),
                ColumnStock = Rack(RackText.ColumnStock),
                ColumnComing = Rack(RackText.ColumnComing),
                ColumnNeed = Rack(RackText.ColumnNeed),
                CatalogueHeading = Rack(RackText.CatalogueHeading, FamilyPlural(_rack.Selected), _content.FamilyPrices[_rack.Selected]),
                OrderHeading = Rack(RackText.OrderHeading),
                Verdict = RackVerdictText(),
                VerdictKind = _rack.Verdict,
                Arrived = _rack.JustArrived ? Rack(RackText.Arrived) : null,
                ShopButton = open ? Rack(RackText.ShopButton) : null,
                FootNote = open ? OnMonday(Rack(RackText.FootNote)) : GlassCoClosedText(),
                Offcuts = Rack(RackText.Offcuts),
            };
            foreach (var row in _rack.Rows) page.Rows.Add(RackRowContent(row));
            foreach (var sheet in RackLedgerView.SheetsOf(_rack.Selected))
                page.Catalogue.Add(new KeyValuePair<int, string>(sheet, At(_sheetNames, sheet)));
            if (_rack.ShortOfCoins && GuidanceRules.CanPointToGallery(State, _content))
            {
                page.NoteTitle = Rack(RackText.NoteTitle);
                page.NoteText = Rack(RackText.NoteText);
                page.NoteButton = Rack(RackText.NoteButton);
            }
            void Hint(RackText text, string key) => page.Hints.Add(new KeyValuePair<string[], string>(new[] { key }, Rack(text)));
            Hint(RackText.HintFamily, "\u2191\u2193");
            if (open) Hint(RackText.HintShop, "g");
            if (page.NoteButton != null) Hint(RackText.HintFolder, "gallery");
            Hint(RackText.HintBack, "B");
            return page;
        }

        private RackRow RackRowContent(RackLedgerRow r)
        {
            const string nothing = "\u2014";
            var row = new RackRow
            {
                Family = r.Family,
                Name = FamilyPlural(r.Family),
                Selected = r.Family == _rack.Selected,
                Sheets = r.Sheets,
                ComingSheets = r.ComingSheets,
                Empty = r.Sheets + r.ComingSheets == 0 ? Rack(RackText.Empty) : null,
                Stock = Metres(r.Stock),
                MoreMarks = r.Sheets > RackLedger.MaxMarks
                    ? "+" + (r.Sheets - RackLedger.MaxMarks).ToString(CultureInfo.InvariantCulture) : null,
                Used = r.Used > 0 ? Rack(RackText.Used, Number(r.Used), LowerFamily(r.Family)) : null,
                Coming = r.Coming > 0 ? "+ " + Metres(r.Coming) : nothing,
                Need = r.State == RackNeed.None ? nothing : Metres(r.Need),
                NeedNote = r.State switch
                {
                    RackNeed.Missing => Rack(RackText.NeedMissing, Number(r.Missing)),
                    RackNeed.OnTheRack => Rack(RackText.NeedOnTheRack),
                    RackNeed.WithTheCart => Rack(RackText.NeedWithTheCart),
                    _ => null,
                },
                State = r.State,
            };
            if (!(r.Coming > 0)) return row;
            row.TagTitle = Rack(r.InTheYard ? RackText.InTheYard : RackText.ColumnComing);
            row.TagText = r.InTheYard ? Rack(RackText.TagUnload, Metres(r.Coming)) : OnMonday(Rack(RackText.TagTomorrow, Metres(r.Coming)));
            row.ComingWhere = r.InTheYard ? Rack(RackText.ComingInTheYard) : OnMonday(Rack(RackText.ComingTomorrow));
            return row;
        }

        private string RackVerdictText()
        {
            // HTML: cliente = NV.primeiro.
            var client = _rack.OrderId != null ? ClientNames.First(OrderClient(_rack.OrderId)) : "";
            return _rack.Verdict switch
            {
                RackVerdict.GlassComesWithTheLetter => Rack(RackText.VerdictRelaxed),
                RackVerdict.Missing => Rack(RackText.VerdictMissing, client, Number(_rack.MissingTotal), _rack.MissingCost),
                RackVerdict.OnTheWay => OnMonday(Rack(RackText.VerdictOnTheWay, client)),
                RackVerdict.Enough => Rack(RackText.VerdictEnough, client),
                _ => Rack(RackText.VerdictNoLetter),
            };
        }

        // HTML: NV.fds.
        private string OnMonday(string text) => WeekendWording.Apply(text, Language, State.Day);

        private string Rack(RackText text) => At(_rackTexts, (int)text);

        private string Rack(RackText text, params object[] args) => At(_rackTexts, (int)text, args);
    }
}
