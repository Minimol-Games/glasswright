using System;
using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.Notebook
{
    /// <summary>
    /// A colinha de compras de uma encomenda: por cor, quanto pede, quanto há e em que pé está o que falta. A mesma lista
    /// serve ao caderno e ao balcão da Glass Co. HTML: GWL8 colaDe.
    /// </summary>
    public sealed class ShoppingList
    {
        // HTML: FAMS.
        private static readonly string[] Families = { "rb", "am", "vd", "az", "cl" };

        private ShoppingList(bool setAside, List<ShoppingRow> rows)
        {
            SetAside = setAside;
            Rows = rows;
        }

        /// <summary>O vidro já foi separado para a encomenda aceita (HTML: sep).</summary>
        public bool SetAside { get; }

        public IReadOnlyList<ShoppingRow> Rows { get; }

        /// <summary>Quanto custa o que falta levar.</summary>
        public int Cost
        {
            get
            {
                var sum = 0;
                foreach (var r in Rows) sum += r.Cost;
                return sum;
            }
        }

        public bool Any(ShoppingStatus status)
        {
            foreach (var r in Rows)
                if (r.Status == status) return true;
            return false;
        }

        /// <summary>A lista da encomenda, ou null (entregue, sem vidro na conta ou vidro fora do modo ligado).</summary>
        public static ShoppingList For(GameState s, IGameContent c, string orderId)
        {
            if (orderId == null || s.Glass == null || s.GlassMode != GlassMode.On || s.Orders[orderId] == OrderStage.Delivered) return null;
            var g = s.Glass;
            var need = c.GlassNeed(orderId);
            var aside = orderId == s.CurrentOrder && s.Orders[orderId] != OrderStage.Letter && g.AcceptedWithoutGlass != orderId;
            var rows = new List<ShoppingRow>();
            foreach (var k in Families)
            {
                var asked = need.Get(k);
                if (asked <= 0) continue;
                var stock = g.Stock.Get(k);
                var cargo = Amount(g.Cargo, k);
                var pending = GlassRules.RoundTenth(Amount(g.Ordered, k) + cargo);
                var have = aside ? asked : Math.Min(asked, GlassRules.RoundTenth(stock));
                var gap = aside ? 0 : Math.Max(0, GlassRules.RoundTenth(asked - stock));
                var missing = Math.Max(0, GlassRules.RoundTenth(gap - pending - InTheBook(s, k)));
                var status = aside ? ShoppingStatus.SetAside
                    : gap <= 0 ? ShoppingStatus.InStock
                    : pending >= gap - 1e-6 ? cargo > 0 ? ShoppingStatus.InTheYard : ShoppingStatus.Paid
                    : missing <= 0 ? ShoppingStatus.InTheBook
                    : ShoppingStatus.Missing;
                // O preço do balcão: de 0,1 em 0,1 m².
                var cost = status == ShoppingStatus.Missing ? (int)math.floor(missing * c.FamilyPrices[k] + 0.5) : 0;
                rows.Add(new ShoppingRow(k, asked, have, missing, status, cost));
            }
            return rows.Count > 0 ? new ShoppingList(aside, rows) : null;
        }

        // HTML: cart, o que está no livro de pedidos.
        private static double InTheBook(GameState s, string family)
        {
            double sum = 0;
            foreach (var l in s.OrderBook)
                if (l.IsGlass && GlassSheets.Families[l.Sheet] == family) sum += l.SquareMeters;
            return GlassRules.RoundTenth(sum);
        }

        private static double Amount(GlassAmounts a, string family) => a == null ? 0 : a.Get(family);
    }
}
