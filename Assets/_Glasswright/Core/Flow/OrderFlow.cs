using System;
using Glasswright.Core.Bench;
using Glasswright.Core.Content;
using Glasswright.Core.Economy;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>B03/B04/B05/B08 · o ciclo de uma encomenda na casa: chega, é aceita (ou guardada), é entregue.</summary>
    public static class OrderFlow
    {
        /// <summary>Estações cujo lençol sai na entrega. HTML: NV.deliver (vit, quadro, mem).</summary>
        private static readonly string[] SheetsClearedOnDelivery = { "vit", "quadro", "mem" };

        /// <summary>
        /// A carta de uma encomenda chega ao correio (uma vez). Com carta guardada no quadro, nada chega.
        /// HTML: NV.arrive, com o embrulho do vidro (L16387).
        /// </summary>
        public static void Arrive(GameState s, IGameContent c, string orderId)
        {
            if (s.Glass != null && s.Glass.Guarded.Count > 0) return;
            if (string.IsNullOrEmpty(orderId) || s.Orders.Has(orderId)) return;
            s.Orders[orderId] = OrderStage.Letter;
            s.Mail.Add(MailItem.Order(orderId));
            s.MailDone = false;
        }

        /// <summary>Há uma encomenda em produção (aceita, medida ou montada). HTML: NV.curAtiva.</summary>
        public static bool HasActiveOrder(GameState s)
        {
            if (string.IsNullOrEmpty(s.CurrentOrder)) return false;
            var st = s.Orders[s.CurrentOrder];
            return st == OrderStage.Accepted || st == OrderStage.Measured || st == OrderStage.Built;
        }

        /// <summary>
        /// Aceita a encomenda. Semântica final dos embrulhos do HTML (L24336 → L16377 → NV.accept base):
        /// sem vidro, aceita mesmo assim e marca "sem vidro" (o débito fica para quando o vidro chegar);
        /// com outra encomenda em produção, a carta fica guardada no quadro; senão debita o vidro e aceita.
        /// </summary>
        /// <param name="random">O Math.random do sorteio da semente (padrão: System.Random).</param>
        public static void Accept(GameState s, IGameContent c, string orderId, Func<double> random = null)
        {
            GlassFlow.Init(s, c);
            var otherActive = HasActiveOrder(s) && s.CurrentOrder != orderId;

            if (!otherActive && s.GlassMode == GlassMode.On && !GlassFlow.HasGlassFor(s, c, orderId))
            {
                AcceptCore(s, c, orderId, debitGlass: false, random);
                s.Glass.AcceptedWithoutGlass = orderId;
                s.Glass.HadShortage = orderId;
                return;
            }
            AcceptCore(s, c, orderId, debitGlass: true, random);
        }

        private static void AcceptCore(GameState s, IGameContent c, string orderId, bool debitGlass,
            Func<double> random)
        {
            if (HasActiveOrder(s) && s.CurrentOrder != orderId)
            {
                GlassFlow.Guard(s, orderId);
                return;
            }
            if (debitGlass) GlassFlow.Debit(s, c, orderId);
            s.Glass.Guarded.Remove(orderId);

            // Bancada: f.aceitar(eid, corte, tamanho) com a escala do jogo (real por padrão).
            if (!s.BenchOrders.TryGetValue(orderId, out var record)) s.BenchOrders[orderId] = record = new BenchOrderRecord();
            record.ShortScale = false;
            record.Size = BenchSizeRules.TableSize(c.Cut(orderId), c.NominalSize(orderId), record.ShortScale, c.Cut(orderId));
            record.Pieces = null;
            BenchOpeningFlow.DrawSeeds(record, random);

            var isLetter = !c.IsCityOrder(orderId);
            s.CurrentOrder = orderId;
            s.CurrentKind = isLetter ? OrderKind.Letter : OrderKind.City;
            s.Accepted = true;
            s.Measured = isLetter; // encomenda por carta já vem com as medidas
            s.Built = false;
            s.Panels = PanelsLocation.None;
            s.Lit = s.Shipped = s.Installed = false;
            s.Orders[orderId] = OrderStage.Accepted;
            if (s.Sheets.ContainsKey("quadro")) s.Sheets["quadro"] = 0;
            GlassFlow.CleanGuarded(s);
        }

        /// <summary>
        /// Entrega a encomenda: o pagamento vai para o correio de amanhã, o prestígio sobe, a Glass Co. abre,
        /// a foto vai para a parede (presencial) ou o agradecimento fica na fila (carta). HTML: NV.deliver + bancada f.entregar.
        /// </summary>
        public static OrderPayment Deliver(GameState s, IGameContent c, string orderId)
        {
            if (!s.DispatchDay.ContainsKey(orderId)) s.DispatchDay[orderId] = s.Day;

            s.BenchOrders.TryGetValue(orderId, out var record);
            var payment = s.EconomyEnabled
                ? PaymentRules.QuotePayment(c.Terms(orderId), record?.Pieces, record?.Size, record != null && record.ShortScale,
                    CraftFlow.IsAuto(s, CraftStage.Cleaning))
                : new OrderPayment(0, 0, 0, 0, 0, 0);

            var titleBefore = TitleRules.CurrentTitleIndex(s.Prestige, c.TitleThresholds);
            s.Prestige += c.PrestigeReward(orderId);
            var titleAfter = TitleRules.CurrentTitleIndex(s.Prestige, c.TitleThresholds);

            s.Pending.Add(new PendingPayment
            {
                OrderId = orderId, Total = payment.Total, Parts = s.EconomyEnabled ? payment : (OrderPayment?)null, RecordsOnly = !s.EconomyEnabled,
            });
            if (!s.ShopOpenDay.HasValue) s.ShopOpenDay = s.Day;
            s.Orders[orderId] = OrderStage.Delivered;
            foreach (var sheet in SheetsClearedOnDelivery) if (s.Sheets.ContainsKey(sheet)) s.Sheets[sheet] = 0;

            if (c.IsCityOrder(orderId)) s.Wall.Add(new WallItem { IsPhoto = true, OrderId = orderId });
            else s.ThanksQueue.Add(new ThanksNote { OrderId = orderId, Wait = true });

            if (titleAfter > titleBefore && s.GlassMode != GlassMode.Relax)
            {
                s.PendingTitleIndex = titleAfter;
                s.PendingTitleOrder = orderId;
            }
            return payment;
        }
    }
}
