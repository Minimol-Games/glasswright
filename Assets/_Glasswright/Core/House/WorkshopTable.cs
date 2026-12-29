using System;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C02, C13 · o que está sobre a mesa de montagem e atrás da pasta da galeria: de que vitral é o cartão 1:1, se os
    /// painéis prontos estão em cima dele e quantas pranchas há. HTML: NV.v (setOrder, galSetVitral), o me.sync dos
    /// tablePanels e o me.GWpanels das pranchas.
    /// </summary>
    public readonly struct WorkshopTable : IEquatable<WorkshopTable>
    {
        private WorkshopTable(string stainedGlass, string order, bool panels, bool notMeasured, int boards)
        {
            StainedGlass = stainedGlass;
            Order = order;
            PanelsOnTable = panels;
            NotMeasured = notMeasured;
            Boards = boards;
        }

        /// <summary>O vitral do cartão.</summary>
        public string StainedGlass { get; }

        /// <summary>A encomenda em curso de que o cartão é, ou null (prancha da galeria, vitral já entregue).</summary>
        public string Order { get; }

        /// <summary>Os painéis prontos estão sobre o cartão, à espera do caixote.</summary>
        public bool PanelsOnTable { get; }

        /// <summary>O vão ainda não foi medido: o cartão escreve "? × ?" (HTML: NV.semMedida).</summary>
        public bool NotMeasured { get; }

        /// <summary>As pranchas atrás da pasta: as guardadas e a da mesa.</summary>
        public int Boards { get; }

        public static WorkshopTable Of(GameState s, IGameContent c)
        {
            var board = s.ActiveBoard;
            var boards = Math.Min(GalleryFlow.RackCapacity, s.BoardRack.Count + (board != null ? 1 : 0));
            var boardBuilt = board?.Stage == BoardStage.Built;
            var order = s.CurrentOrder;
            // A prancha montada fica à vista até sair da mesa; fora isso, a encomenda vem antes (HTML: galCede).
            if (order != null && (s.Panels == PanelsLocation.Table || !boardBuilt))
                return new WorkshopTable(c.OrderStainedGlass(order), order, s.Panels == PanelsLocation.Table,
                    s.CurrentKind == OrderKind.City && !s.Measured, boards);
            if (board != null) return new WorkshopTable(board.StainedGlass, null, boardBuilt, false, boards);
            return new WorkshopTable(c.OrderStainedGlass(LastDelivered(s, c)), null, false, false, boards);
        }

        // Sem nada em curso o cartão continua o do último vitral; num jogo novo, o da primeira encomenda (HTML: NV.boot).
        private static string LastDelivered(GameState s, IGameContent c)
        {
            for (var i = c.OrderSequence.Count - 1; i >= 0; i--)
                if (s.Orders[c.OrderSequence[i]] == OrderStage.Delivered)
                    return c.OrderSequence[i];
            return c.OrderSequence[0];
        }

        public bool Equals(WorkshopTable other) => StainedGlass == other.StainedGlass && Order == other.Order
            && PanelsOnTable == other.PanelsOnTable && NotMeasured == other.NotMeasured && Boards == other.Boards;

        public override bool Equals(object obj) => obj is WorkshopTable other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(StainedGlass, Order, PanelsOnTable, NotMeasured, Boards);
    }
}
