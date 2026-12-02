namespace Glasswright.Core.Flow
{
    /// <summary>Resultado da virada da agenda (HTML: NV.agendaVira → { salto, extra, de, para }).</summary>
    public readonly struct AgendaTurn
    {
        public AgendaTurn(int skip, bool extraDay, int from, int to)
        {
            Skip = skip;
            ExtraDay = extraDay;
            From = from;
            To = to;
        }

        /// <summary>Quantos dias o calendário avança (salto).</summary>
        public int Skip { get; }

        /// <summary>A história do dia não foi entregue: dia extra, a batida não avança (extra).</summary>
        public bool ExtraDay { get; }

        public int From { get; }
        public int To { get; }
    }
}
