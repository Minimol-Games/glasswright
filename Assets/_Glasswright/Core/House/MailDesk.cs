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
    }
}
