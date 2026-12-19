using System;

namespace Glasswright.Core.House
{
    /// <summary>A legenda de perto do calendário: a data do dia e a encomenda em produção (ou null).</summary>
    public readonly struct CalendarCaption
    {
        public CalendarCaption(DateTime date, string orderInProgress)
        {
            Date = date;
            OrderInProgress = orderInProgress;
        }

        public DateTime Date { get; }

        public string OrderInProgress { get; }
    }
}
