using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Glasswright.Core.Economy;
using Glasswright.Core.Notebook;
using Glasswright.Core.State;
using Glasswright.House;
using Glasswright.UI.Paper;
using UnityEngine;

namespace Glasswright.App.House
{
    // E07, B14, B15 · a aba Ofício do caderno (HTML: SCR.cad pgOfi).
    public sealed partial class HouseBootstrap
    {
        [Tooltip("O que cada encomenda ensina (Title; HTML: M2[eid].ensina).")]
        [SerializeField] private OrderTitleText[] _orderLessons = new OrderTitleText[0];

        // HTML: dataD(l.d).replace(/ de (\w{3})\w*/, " $1."), "3 de abril" vira "3 abr.".
        private static readonly Regex MonthAfterDe = new Regex(@" de (\w{3})\w*");

        /// <summary>Os textos da aba Ofício, com no máximo tantas linhas do livro e tantas lições.</summary>
        internal NotebookCraft CraftContent(int entries, int lessons)
        {
            var page = new NotebookCraft
            {
                Heading = NotebookLine(NotebookText.Craft),
                LedgerHeading = NotebookLine(NotebookText.CashBook),
                ColumnDay = NotebookLine(NotebookText.LedgerDay),
                ColumnReason = NotebookLine(NotebookText.LedgerReason),
                ColumnAmount = NotebookLine(NotebookText.LedgerAmount),
                ColumnBalance = NotebookLine(NotebookText.InTheTin),
                LedgerEmpty = NotebookLine(NotebookText.LedgerEmpty),
                Tin = NotebookFormat(NotebookText.TinHolds, "<size=26><b>" + CoinsText(State.Coins) + "</b></size>"),
                WindowsHeading = NotebookLine(NotebookText.WindowsMade),
                LessonsHeading = NotebookLine(NotebookText.WhatIKnow),
                LessonsEmpty = NotebookLine(NotebookText.EachOrderTeaches),
            };
            var older = CraftPage.OlderEntries(State, entries);
            if (older > 0) page.Older = NotebookFormat(older == 1 ? NotebookText.OneOlderEntry : NotebookText.ManyOlderEntries, older);
            foreach (var e in CraftPage.LastEntries(State, entries))
                page.Ledger.Add(new NotebookLedgerRow(MonthAfterDe.Replace(ShortDate(e.Day), " $1."), LedgerText(e),
                    (e.Amount < 0 ? "\u2212" : "+") + Math.Abs(e.Amount), e.Balance.ToString(), e.Amount < 0));

            if (State.GlassMode != GlassMode.Relax)
            {
                AddTitle(page);
                AddCuttings(page);
            }

            var done = 0;
            foreach (var id in _content.OrderSequence)
            {
                var kind = CraftPage.Window(State, id);
                var thumb = new NotebookWindowThumb { Title = kind == CraftWindow.Unseen ? null : OrderTitle(id) };
                if (kind == CraftWindow.Done)
                {
                    done++;
                    var glass = OrderGlass(id);
                    thumb.WindowSize = new Vector2((float)glass.Width, (float)glass.Height);
                    thumb.Picture = WindowPicture(id);
                }
                else
                    thumb.Mark = kind == CraftWindow.Unseen ? "?"
                        : NotebookLine(kind == CraftWindow.Working ? NotebookText.InProgress : NotebookText.NewOrder);
                page.Windows.Add(thumb);
            }
            page.WindowsCount = NotebookFormat(NotebookText.CountOf, done, _content.OrderSequence.Count);
            foreach (var id in CraftPage.Lessons(State, _content, lessons))
                page.Lessons.Add(new KeyValuePair<string, string>(OrderTitle(id),
                    Text(Array.Find(_orderLessons, x => x.OrderId == id).Title)));
            return page;
        }

        // HTML: GWf 5c973a3b.
        private void AddTitle(NotebookCraft page)
        {
            var thresholds = _content.TitleThresholds;
            page.TitleHeading = NotebookLine(NotebookText.NameInTown);
            foreach (var t in thresholds) page.Rosettes.Add(t <= State.Prestige);
            var next = TitleRules.NextTitleIndex(State.Prestige, thresholds);
            page.TitleLine = "<b>" + Text(_titleNames[TitleRules.CurrentTitleIndex(State.Prestige, thresholds)]) + ".</b> "
                + (next < 0 ? NotebookLine(NotebookText.TopTitle) : NotebookFormat(NotebookText.NextTitle, Text(_titleNames[next])));
        }

        // HTML: o t de cada linha (CX.olha).
        internal string LedgerText(LedgerEntry e)
        {
            switch (e.Reason)
            {
                case LedgerReason.AdaTin: return NotebookLine(NotebookText.LedgerAdaTin);
                case LedgerReason.PreviousBalance: return NotebookLine(NotebookText.LedgerPreviousBalance);
                case LedgerReason.OrderPayment when e.Ids != null && e.Ids.Count > 0:
                    return string.Join(", ", e.Ids.ConvertAll(id => OrderTitle(id) + " \u00B7 " + OrderClient(id)));
                case LedgerReason.GalleryVoucher: return NotebookLine(NotebookText.LedgerGallery);
                case LedgerReason.OrderPayment:
                case LedgerReason.Voucher: return NotebookLine(NotebookText.LedgerVoucher);
                case LedgerReason.TinAdjustment: return NotebookLine(NotebookText.LedgerAdjustment);
                case LedgerReason.Tool when e.Ids != null && e.Ids.Count > 0: return string.Join(", ", e.Ids.ConvertAll(DrawerName));
                case LedgerReason.Records when e.Ids != null && e.Ids.Count > 0:
                    return string.Join(", ", e.Ids.ConvertAll(id => NotebookFormat(NotebookText.LedgerRecord, RecordTitle(id))));
                case LedgerReason.Glass when e.Family != null:
                    return (e.Sheet >= 0 ? At(_sheetNames, e.Sheet) : FamilyPlural(e.Family)) + ", " + Metres(e.SquareMeters);
                default: return NotebookLine(NotebookText.LedgerPurchase);
            }
        }
    }
}
