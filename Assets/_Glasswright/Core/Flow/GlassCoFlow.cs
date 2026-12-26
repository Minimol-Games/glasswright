using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// B07/B12 · Merrowby Glass Co.: quando a loja está aberta e a compra no balcão (vidro para a charrete de amanhã,
    /// ferramentas para o pacote do correio). HTML: NV.lojaAberta (L1883), GWL8 pay (L19016) e ferrBuy (L18297).
    /// </summary>
    public static class GlassCoFlow
    {
        /// <summary>
        /// A Glass Co. está aberta: com carta guardada por falta de vidro, sempre; com o cartão do Sr. Hale ainda no correio,
        /// não; depois disso, na manhã seguinte à 1ª entrega. HTML: NV.lojaAberta (sem o caso "visita pendente" do fornGuard,
        /// que depende da cena).
        /// </summary>
        public static bool IsOpen(GameState s, IGameContent c)
        {
            if (HasGuardedLetterShortOfGlass(s, c)) return true;
            foreach (var m in s.Mail)
                if (m.Kind == MailKind.Letter && m.LetterId == "hale") return false;
            if (s.ShopOpenDay.HasValue) return s.Day > s.ShopOpenDay.Value;
            foreach (var e in c.OrderSequence)
                if (s.Orders[e] == OrderStage.Delivered) return true;
            return false;
        }

        /// <summary>Carta guardada que ainda não tem vidro (HTML: NV.fornGuard).</summary>
        public static bool HasGuardedLetterShortOfGlass(GameState s, IGameContent c) =>
            s.Glass != null && s.Glass.Guarded.Count > 0 && !GlassFlow.HasGlassFor(s, c, s.Glass.Guarded[0]);

        /// <summary>Preço de uma linha: vidro = round(m² × preço da família); ferramenta = preço da loja. HTML: GWL8 val().</summary>
        public static int LinePrice(IGameContent c, GlassCoLine line)
        {
            if (!line.IsGlass) return c.ToolPrice(line.ToolId);
            c.FamilyPrices.TryGetValue(line.Family, out var price);
            return (int)math.floor(line.SquareMeters * price + 0.5);
        }

        /// <summary>
        /// Toca a sineta: paga o livro de pedidos inteiro, se couber na lata. O vidro vai para o pedido (chega amanhã na
        /// charrete) e abre a conta da oficina; cada ferramenta que ainda não é da Ada vai para o pacote do correio.
        /// Devolve o total pago (0 se recusado). HTML: GWL8 pay + ferrBuy.
        /// </summary>
        public static int Buy(GameState s, IGameContent c, IReadOnlyList<GlassCoLine> lines)
        {
            var sum = 0;
            foreach (var line in lines) sum += LinePrice(c, line);
            if (lines.Count == 0 || sum > s.Coins) return 0;

            GlassFlow.Init(s, c);
            var from = s.Coins;
            foreach (var line in lines)
            {
                if (!line.IsGlass) continue;
                s.Glass.Ordered ??= new GlassAmounts();
                s.Glass.Ordered.Set(line.Family, GlassRules.RoundTenth(s.Glass.Ordered.Get(line.Family) + line.SquareMeters));
                s.GlassCoAccount = true;
                var linePrice = LinePrice(c, line);
                s.Coins -= linePrice;
                LedgerFlow.Record(s, -linePrice, LedgerReason.Glass, family: line.Family, squareMeters: line.SquareMeters,
                    sheet: line.Sheet);
            }
            foreach (var line in lines)
            {
                if (line.IsGlass) continue;
                var price = c.ToolPrice(line.ToolId);
                if (s.OwnedTools.Contains(line.ToolId) || s.Coins < price) continue;
                s.Coins -= price;
                LedgerFlow.Record(s, -price, LedgerReason.Tool, new List<string> { line.ToolId });
                s.OwnedTools.Add(line.ToolId);
                if (!s.Package.Contains(line.ToolId)) s.Package.Add(line.ToolId);
            }
            return from - s.Coins;
        }

        /// <summary>Por que a Glass Co. está fechada; None quando aberta. HTML: NV.lojaMotivo.</summary>
        public static GlassCoClosedReason ClosedReason(GameState s, IGameContent c)
        {
            if (IsOpen(s, c)) return GlassCoClosedReason.None;
            foreach (var m in s.Mail)
                if (m.Kind == MailKind.Letter && m.LetterId == "hale") return GlassCoClosedReason.HalesCardInTheMail;
            foreach (var e in c.OrderSequence)
                if (s.Orders[e] == OrderStage.Delivered) return GlassCoClosedReason.OpensTomorrow;
            return GlassCoClosedReason.AfterTheFirstDelivery;
        }
    }
}
