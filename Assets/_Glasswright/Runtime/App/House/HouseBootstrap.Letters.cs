using System;
using Glasswright.Core.Calendar;
using Glasswright.Core.House;
using Glasswright.Core.Notebook;
using Glasswright.Core.State;
using Glasswright.UI.Paper;

namespace Glasswright.App.House
{
    // E07 · a aba Cartas lidas do caderno (HTML: SCR.cad cartas e pgCar, NV.carta, mailLetter).
    public sealed partial class HouseBootstrap
    {
        /// <summary>Os textos da aba Cartas lidas, com a carta da posição pedida aberta e já sem a marca de nova.</summary>
        internal NotebookLetters LettersContent(int selected, int visible)
        {
            var kept = LettersPage.Kept(State, _content);
            selected = Math.Max(0, Math.Min(selected, kept.Count - 1));
            if (kept.Count > 0) LettersPage.MarkSeen(State, kept[selected]);
            var page = new NotebookLetters
            {
                Heading = NotebookLine(NotebookText.Letters),
                Count = kept.Count == 0 ? NotebookLine(NotebookText.NoneKept)
                    : NotebookFormat(kept.Count == 1 ? NotebookText.OneLetterCount : NotebookText.ManyLettersCount, kept.Count),
                Total = kept.Count,
                Selected = selected,
                Empty = NotebookLine(NotebookText.NoLettersYet),
                Newer = NotebookLine(NotebookText.Newer),
                Older = NotebookLine(NotebookText.Older),
                TabLine = LettersTabLine(kept.Count),
                AnyNew = LettersPage.NewCount(State, _content) > 0,
                HintLetter = NotebookLine(NotebookText.HintLetter),
                HintList = NotebookLine(NotebookText.HintLetterList),
                HintOrder = NotebookLine(NotebookText.HintSeeOrder),
            };
            if (kept.Count == 0)
            {
                page.ListNote = NotebookLine(NotebookText.LettersAreKeptHere);
                return page;
            }
            var first = LettersPage.FirstVisible(kept.Count, selected, visible);
            for (var i = first; i < Math.Min(kept.Count, first + visible); i++)
                page.Rows.Add(new NotebookLetterRow(i, LetterSender(kept[i]), LetterSubject(kept[i]),
                    kept[i].Day is { } day ? ShortDate(day) : "", LettersPage.IsNew(State, kept[i])));
            if (kept.Count > visible)
            {
                var below = kept.Count - first - visible;
                page.ListNote = below > 0 ? NotebookFormat(NotebookText.MoreBelow, below) : NotebookLine(NotebookText.EndOfBundle);
                if (first > 0) page.ListNote += " \u00B7 " + NotebookFormat(NotebookText.MoreAbove, first);
            }
            page.Sheet = LetterSheet(kept[selected]);
            page.Sheet.Caption = NotebookFormat(NotebookText.LetterOf, selected + 1, kept.Count);
            page.Sheet.Position = selected + 1 + " / " + kept.Count;
            return page;
        }

        // HTML: ec381193 com carta nova, senão 3a7b9a5d.
        private string LettersTabLine(int kept)
        {
            var fresh = LettersPage.NewCount(State, _content);
            return fresh > 0 ? NotebookFormat(fresh == 1 ? NotebookText.OneNewLetter : NotebookText.ManyNewLetters, fresh)
                : NotebookFormat(kept == 1 ? NotebookText.OneKeptLetter : NotebookText.ManyKeptLetters, kept);
        }

        // HTML: o "de" de cada carta; nas avulsas, a assinatura sem o travessão.
        private string LetterSender(NotebookLetter letter) => letter.Kind switch
        {
            NotebookLetterKind.Ada => NotebookLine(NotebookText.Ada),
            NotebookLetterKind.Loose => Text(LooseLetter(letter.Id).Signature).TrimStart('\u2014', ' '),
            _ => OrderClient(letter.Id),
        };

        // HTML: o "as" de cada carta.
        private string LetterSubject(NotebookLetter letter)
        {
            switch (letter.Kind)
            {
                case NotebookLetterKind.Order: return NotebookFormat(NotebookText.SubjectOrder, OrderTitle(letter.Id));
                case NotebookLetterKind.Payment: return NotebookFormat(NotebookText.SubjectPayment, CoinsText(State.Receipts[letter.Id]));
                case NotebookLetterKind.Thanks: return NotebookLine(NotebookText.SubjectThanks);
                case NotebookLetterKind.Ada: return NotebookLine(NotebookText.SubjectAda);
                default:
                    var subject = Text(LooseLetter(letter.Id).Subject);
                    return subject.Length > 0 ? char.ToUpper(subject[0]) + subject.Substring(1) : subject;
            }
        }

        // HTML: o L de cada carta. A data é sempre a do dia da carta (o HTML refaz a das avulsas com a data de ontem).
        private NotebookLetterSheet LetterSheet(NotebookLetter letter)
        {
            var id = letter.Id;
            var sheet = new NotebookLetterSheet { OrderId = letter.OrderId };
            if (letter.OrderId != null) sheet.OrderButton = NotebookLine(NotebookText.SeeOrder);
            switch (letter.Kind)
            {
                case NotebookLetterKind.Order:
                    var order = Array.Find(_orderLetters, x => x.OrderId == id);
                    var signature = Text(order.Signature);
                    sheet.Place = letter.Day is { } arrived ? LetterPlace(id, arrived) : null;
                    sheet.Body = Text(order.Body);
                    sheet.Signature = signature.Length > 0 ? signature : OrderClient(id);
                    sheet.Footer = _content.IsCityOrder(id) ? PlaceName(id) : AddresseeOf(id);
                    break;
                case NotebookLetterKind.Payment:
                    sheet.Body = Format(Array.Find(_receipts, x => x.OrderId == id).Title, State.Receipts[id]);
                    sheet.Footer = ReceiptDetail(id);
                    break;
                case NotebookLetterKind.Thanks:
                    var thanks = Array.Find(_thanksLetters, x => x.OrderId == id);
                    sheet.Place = letter.Day is { } written ? LetterPlace(id, written) : null;
                    sheet.Body = Text(thanks.Body);
                    sheet.Signature = Text(thanks.Signature);
                    sheet.Footer = _content.IsCityOrder(id) ? null : AddresseeOf(id);
                    break;
                case NotebookLetterKind.Loose:
                    var loose = LooseLetter(id);
                    var date = CalendarRules.DateOfDay(MailDesk.LetterDay(MailKind.Letter, letter.Day ?? State.Day));
                    sheet.Place = Format(loose.Place, date.Day, _months[date.Month - 1].GetLocalizedString());
                    sheet.Greeting = NullIfEmpty(Text(loose.Greeting));
                    sheet.Body = LooseLetterBody(loose);
                    sheet.Signature = Text(loose.Signature);
                    sheet.Footer = NullIfEmpty(Text(loose.Footer));
                    break;
                default:
                    sheet.Place = Text(_adaPlace);
                    sheet.Greeting = Text(_adaGreeting);
                    sheet.Body = Text(_adaBody);
                    sheet.Signature = Text(_adaSignature);
                    break;
            }
            return sheet;
        }

        // HTML: `${cidade}, ${dataD(d)} de 1907`, com Merrowby-on-Sea nas da cidade.
        private string LetterPlace(string orderId, int day) => _content.IsCityOrder(orderId)
            ? Format(_letterPlaceTown, ShortDate(day))
            : Format(_letterPlaceCity, PlaceOf(orderId), ShortDate(day));

        private string AddresseeOf(string orderId) => NullIfEmpty(Text(Array.Find(_orderAddressees, x => x.OrderId == orderId).Title));

        private static string NullIfEmpty(string text) => string.IsNullOrEmpty(text) ? null : text;
    }
}
