using System;
using Glasswright.Core.Calendar;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// O que dizem as legendas de perto das estações da loja que leem o estado (C01). A apresentação escolhe os textos
    /// localizados a partir disto.
    /// </summary>
    public static class ZoomCaptions
    {
        /// <summary>
        /// A placa da porta (HTML: ge.st placa, caption): o texto muda com uma encomenda em produção (de.cur) e ganha a
        /// linha do Sr. Tobin com vidro pedido (de.vid.pedido).
        /// </summary>
        public static SignCaption Sign(GameState s) =>
            new SignCaption(s.CurrentOrder != null, s.Glass?.Ordered != null);

        /// <summary>
        /// O calendário (HTML: ge.st cal, caption): a data longa do dia (NV.dataTxt(NV.dia()).longo) e, com encomenda em
        /// produção, o título dela.
        /// </summary>
        public static CalendarCaption Calendar(GameState s) =>
            new CalendarCaption(CalendarRules.DateOfDay(Math.Max(1, s.Day)), s.CurrentOrder);
    }
}
