using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Calendar;
using Glasswright.Core.Content;
using Glasswright.Core.Economy;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.Options;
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

        /// <summary>
        /// A cor do lacre pelo remetente: Lucy terracota, Ellery azul, Irene lilás e os demais vermelho.
        /// HTML: GWdX.selo (o pacote e o disco vêm no maço, sem lacre).
        /// </summary>
        public static string SealColor(MailItem item) => item?.OrderId switch
        {
            "E01" => "#b5653a",
            "E02" => "#4f7a8a",
            "E05" => "#7d5a7a",
            _ => "#9a2a25",
        };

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
                case MailKind.Postcard:
                    return MailKeptMessage.PostcardInTheNotebook;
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
        /// A dica no alto da mesa do correio. HTML: correio hint(n): mesa vazia (sub 3 ou sem item) diz se há mais no
        /// monte; a carta pede a espátula e depois a leitura; o postal, virar e guardar; o maço, puxar o barbante.
        /// </summary>
        public static MailDeskHint HintFor(GameState s, IGameContent c, MailDeskStep step, MailItem item)
        {
            if (step == MailDeskStep.Done || item == null)
                return step == MailDeskStep.Waiting ? MailDeskHint.None
                    : s.Mail.Count > 0 ? MailDeskHint.StillMailInThePile : MailDeskHint.NothingMoreToday;
            if (step == MailDeskStep.Waiting) return MailDeskHint.None;
            var ready = step == MailDeskStep.Ready;
            switch (item.Kind)
            {
                case MailKind.Postcard: return ready ? MailDeskHint.TurnThePostcard : MailDeskHint.PostcardToTheNotebook;
                case MailKind.Payment: return ready ? MailDeskHint.PullTheString : MailDeskHint.ShillingsToTheTin;
                case MailKind.Record: return ready ? MailDeskHint.RecordPullTheString : MailDeskHint.RecordCaption;
                case MailKind.Package: return ready ? MailDeskHint.PackagePullTheString : MailDeskHint.PackageFromGlassCo;
            }
            if (ready) return MailDeskHint.RunTheSpatula;
            if (item.Kind == MailKind.Thanks) return MailDeskHint.ThanksToTheWall;
            if (item.Kind == MailKind.Order && !GlassFlow.HasGlassFor(s, c, item.OrderId)) return MailDeskHint.ReadCalmlyShortOfGlass;
            return MailDeskHint.ReadCalmly;
        }

        /// <summary>
        /// O banner do maço de pagamento, lido antes de guardar (guardar tira os pagamentos do de.pend). Null se o item
        /// não for um pagamento. HTML: rt "Puxar o barbante" done: pds = de.pend.filter(ids.includes(q.eid)).
        /// </summary>
        public static PaymentBanner PaymentBannerFor(GameState s, MailItem item)
        {
            if (item == null || item.Kind != MailKind.Payment) return null;
            var ids = item.OrderIds ?? new List<string> { item.OrderId };
            var paid = s.Pending.Where(p => ids.Contains(p.OrderId)).ToList();
            return new PaymentBanner(paid.Sum(p => p.Total), paid.Select(p => p.OrderId).ToList(),
                paid.Where(p => !p.Gallery && ReceiptOrders.Contains(p.OrderId))
                    .Select(p => new KeyValuePair<string, int>(p.OrderId, p.Total)).ToList(),
                paid.Count > 0 && paid.All(p => p.Gallery));
        }

        /// <summary>As encomendas com bilhete junto das moedas. HTML: NV.RECIBO (E01, E02, E03, E05, E06, E09).</summary>
        public static readonly IReadOnlyCollection<string> ReceiptOrders = new HashSet<string> { "E01", "E02", "E03", "E05", "E06", "E09" };

        /// <summary>
        /// Segundos que o verso do postal espera um gesto antes de ir sozinho para o caderno. HTML: T9 CART-03,
        /// Bt(25, () => n.GWguardar()).
        /// </summary>
        public const double PostcardAutoKeep = 25;

        /// <summary>
        /// O fim do texto do postal: no jeito Aconchego a Ada fala dos presentes; nos outros, da prateleira de
        /// ferramentas e dos xelins. HTML: NV.ftue("postal.texto")(NV.X.f.s.presetBase === "aconchego").
        /// </summary>
        public static bool PostcardMentionsGifts(GameState s) => s.PlayStyle == PlayStyle.Cozy;

        /// <summary>A encomenda que traz o bilhete da Ada sobre o vidro. HTML: "ada.vidroE03".</summary>
        public const string AdaGlassNoteOrder = "E03";

        /// <summary>A chave do bilhete em <see cref="GlassState.Seen"/>. HTML: de.vid.seen.e03.</summary>
        public const string AdaGlassNoteSeen = "e03";

        /// <summary>Segundos até o bilhete depois de guardar a carta no quadro. HTML: Bt(4.5) + o Bt(0.4) do NV.vidAda.</summary>
        public const double AdaGlassNoteAfterGuard = 4.9;

        /// <summary>Segundos até o bilhete depois de aceitar a carta. HTML: Bt(6) do NV.vidAvisoAceite + o Bt(0.4) do NV.vidAda.</summary>
        public const double AdaGlassNoteAfterAccept = 6.4;

        /// <summary>
        /// O bilhete da Ada sobre comprar vidro, uma vez no jogo, quando a carta da E03 é guardada no quadro (ou
        /// aceita da cidade sendo a que espera vidro, caminho que a E03, por correio, não percorre). Chamado depois de
        /// aplicar o efeito; marca o bilhete como visto e devolve em quantos segundos ele aparece (0: nenhum).
        /// HTML: o tap de "Guardar" (it.eid === "E03" && !de.vid.seen.e03) e NV.vidAvisoAceite.
        /// </summary>
        public static double TakeAdaGlassNote(GameState s, IGameContent c, string orderId, MailKeptMessage message)
        {
            if (orderId != AdaGlassNoteOrder || s.Glass == null || s.Glass.Seen.Contains(AdaGlassNoteSeen)) return 0;
            var delay = message switch
            {
                MailKeptMessage.OrderGuarded or MailKeptMessage.OrderGuardedShortOfGlass => AdaGlassNoteAfterGuard,
                MailKeptMessage.OrderAccepted when GuidanceRules.GlassTarget(s) == orderId => AdaGlassNoteAfterAccept,
                _ => 0,
            };
            if (delay > 0) s.Glass.Seen.Add(AdaGlassNoteSeen);
            return delay;
        }

        /// <summary>
        /// O aviso de vidro depois de aceitar a encomenda: só quando ela é a que espera vidro (o vidAlvo), e conforme a
        /// Glass Co. está aberta. Chamado depois do aceite. HTML: NV.vidAvisoAceite (a fala da Ada da E03 é o TakeAdaGlassNote).
        /// </summary>
        public static AcceptGlassNote AcceptGlassNote(GameState s, IGameContent c, string orderId)
        {
            if (GuidanceRules.GlassTarget(s) != orderId) return House.AcceptGlassNote.None;
            return GlassCoFlow.IsOpen(s, c) ? House.AcceptGlassNote.ShortBuyAtTheGlassCo : House.AcceptGlassNote.ShortGlassCoClosed;
        }

        /// <summary>
        /// A ficha presa com clipe na carta de encomenda: por correio ou da cidade, o pagamento previsto e o bloco de
        /// vidro. HTML: NV.fichaLetter, NV.pagaPrev e NV.vidLetter.
        /// </summary>
        public static OrderCard OrderCard(GameState s, IGameContent c, string orderId)
        {
            var pay = PaymentRules.PreviewPayment(c.Terms(orderId), c.CardPieces(orderId),
                CraftFlow.IsAuto(s, CraftStage.Cleaning)).Total;
            var need = c.GlassNeed(orderId);
            var shortfall = GlassFlow.Shortfall(s, c, orderId);
            var glass = s.GlassMode == GlassMode.Off || s.Glass == null ? OrderCardGlass.None
                : s.GlassMode == GlassMode.Relax ? OrderCardGlass.Relaxed
                : shortfall.Count == 0 ? OrderCardGlass.HasEverything
                : OrderCardGlass.Needs;
            return new House.OrderCard(!c.IsCityOrder(orderId), pay, glass, need, shortfall);
        }

        /// <summary>O preço na Glass Co. do que falta de uma família. HTML: NV.vidCusto({ [k]: falta }).</summary>
        public static int ShortfallCost(IGameContent c, string family, double squareMeters) =>
            GlassRules.Cost(new GlassAmounts().Set(family, squareMeters), c.FamilyPrices);

        /// <summary>
        /// A chave do carimbo da carta: a da Ada e as avulsas levam o "adaCarta", as outras o id da encomenda (sem
        /// carimbo próprio, vale o de Merrowby). HTML: drawLetter → GWselo e GWcarimbos.
        /// </summary>
        public static string PostmarkKey(MailKind kind, string orderId) =>
            kind == MailKind.Ada || kind == MailKind.Letter ? "adaCarta" : orderId;

        /// <summary>
        /// A data do carimbo, "AP 3 07": mês abreviado em inglês dos correios, dia e ano. HTML: GWcarimbo
        /// ({ abril: "AP", maio: "MY", junho: "JN", julho: "JL" }).
        /// </summary>
        public static string PostmarkDate(int day)
        {
            var d = CalendarRules.DateOfDay(day);
            var month = d.Month switch { 4 => "AP", 5 => "MY", 6 => "JN", 7 => "JL", _ => "AP" };
            return month + " " + d.Day + " 07";
        }

        // HTML: correio, it.eid === "E02" → drawDavy (a bola do Davy quebrou a janela dos Ellery).
        private const string DavyOrder = "E02";

        /// <summary>
        /// O papel que vem junto da carta: o bilhete do Davy na dos Ellery, a planta nas encomendas por correio e o
        /// esboço nas outras encomendas. HTML: correio, n.att (attP com drawDavy/drawSketch, attL com a planta).
        /// </summary>
        public static LetterAttachment Attachment(IGameContent c, MailKind kind, string orderId)
        {
            if (kind != MailKind.Order || orderId == null) return LetterAttachment.None;
            if (orderId == DavyOrder) return LetterAttachment.DavyNote;
            return c.IsCityOrder(orderId) ? LetterAttachment.Sketch : LetterAttachment.Plan;
        }
    }
}
