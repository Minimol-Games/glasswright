using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>C11 · regras da mesa do correio (V03) que a apresentação desenha.</summary>
    public static class MailDesk
    {
        /// <summary>Folhas que a pilha do canto mostra (o HTML monta 4).</summary>
        public const int PileSize = 4;

        /// <summary>
        /// Quantas folhas da pilha ficam à vista: as cartas na fila, menos a que já está no centro da mesa, até 4.
        /// HTML: correio n.refreshPile (rest = max(0, de.mail.length − (n.sub > 0 ? 1 : 0)); pile[q].visible = q &lt; rest).
        /// </summary>
        public static int PileSheets(int mailCount, bool letterOut) =>
            math.clamp(mailCount - (letterOut ? 1 : 0), 0, PileSize);

        /// <summary>O objeto que leva o item ao centro. HTML: kindObj (pag, pres, disco → g; postal → S; resto → l).</summary>
        public static MailDeskObject ObjectFor(MailKind kind) => kind switch
        {
            MailKind.Payment or MailKind.Package or MailKind.Record => MailDeskObject.Bundle,
            MailKind.Postcard => MailDeskObject.Postcard,
            _ => MailDeskObject.Letter,
        };

        /// <summary>
        /// O botão da carta aberta. HTML: correio rt verb (agr → "Guardar na parede"; enc → !NV.curAtiva() ?
        /// carta.btnAceitar : carta.btnGuardar; o resto → "Ler e guardar").
        /// </summary>
        public static MailKeepAction KeepAction(GameState s, MailItem item) => item.Kind switch
        {
            MailKind.Thanks => MailKeepAction.PutOnTheWall,
            MailKind.Order => OrderFlow.HasActiveOrder(s) ? MailKeepAction.GuardOrder : MailKeepAction.AcceptOrder,
            _ => MailKeepAction.ReadAndKeep,
        };

        /// <summary>
        /// A legenda depois de guardar o item, decidida antes de aplicar o efeito (a guarda depende da encomenda em
        /// curso e do vidro). HTML: o tap de "Ler e guardar" (msg por it.k; enc com NV.curAtiva() e de.cur ≠ eid é
        /// guardada, com NV.vidOk decidindo a frase; senão NV.postal escolhe a frase do aceite).
        /// </summary>
        public static MailKeptMessage KeptMessage(GameState s, IGameContent c, MailItem item)
        {
            switch (item.Kind)
            {
                case MailKind.Ada:
                    return MailKeptMessage.AdaInTheNotebook;
                case MailKind.Letter:
                    return MailKeptMessage.LetterInTheNotebook;
                case MailKind.Thanks:
                    return MailKeptMessage.ThanksOnTheWall;
                case MailKind.Order:
                    if (OrderFlow.HasActiveOrder(s) && s.CurrentOrder != item.OrderId)
                        return GlassFlow.HasGlassFor(s, c, item.OrderId)
                            ? MailKeptMessage.OrderGuarded
                            : MailKeptMessage.OrderGuardedShortOfGlass;
                    return c.IsCityOrder(item.OrderId) ? MailKeptMessage.OrderAccepted : MailKeptMessage.OrderAcceptedByPost;
                default:
                    return MailKeptMessage.None;
            }
        }

        /// <summary>
        /// O dia que a carta leva no local: a avulsa foi escrita "ontem", a de encomenda e o agradecimento hoje.
        /// HTML: NV.carta (ont = NV.dataTxt(Math.max(1, NV.dia() − 1))); mailLetter enc e agr (NV.dataTxt(NV.dia())).
        /// </summary>
        public static int LetterDay(MailKind kind, int today) =>
            kind == MailKind.Letter ? math.max(1, today - 1) : today;

        /// <summary>A notícia de Bath fala da venda já feita. HTML: NV.carta("bath"), de.galN > 0.</summary>
        public static bool BathNewsSent(GameState s) => s.GalleryShipments > 0;

        /// <summary>
        /// O aviso de vidro depois de aceitar a encomenda: só quando ela é a que espera vidro (o vidAlvo), e conforme a
        /// Glass Co. está aberta. Chamado depois do aceite. HTML: NV.vidAvisoAceite (sem a fala da Ada da E03).
        /// </summary>
        public static AcceptGlassNote AcceptGlassNote(GameState s, IGameContent c, string orderId)
        {
            if (GuidanceRules.GlassTarget(s) != orderId) return House.AcceptGlassNote.None;
            return GlassCoFlow.IsOpen(s, c) ? House.AcceptGlassNote.ShortBuyAtTheGlassCo : House.AcceptGlassNote.ShortGlassCoClosed;
        }
    }
}
