using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// E06 · uma prancha da estante: a encomenda em curso (fita vermelha), uma da galeria (fita verde) ou a vaga de uma nova.
    /// </summary>
    public sealed class BoardShelfItem
    {
        internal BoardShelfItem(string orderId, GalleryBoard board, int rackIndex, string stainedGlass, BoardShelfPlace place)
        {
            OrderId = orderId;
            Board = board;
            RackIndex = rackIndex;
            StainedGlass = stainedGlass;
            Place = place;
        }

        /// <summary>A encomenda, ou null.</summary>
        public string OrderId { get; }

        /// <summary>A prancha da galeria, ou null.</summary>
        public GalleryBoard Board { get; }

        /// <summary>A posição em <see cref="GameState.BoardRack"/>, ou -1 fora da estante.</summary>
        public int RackIndex { get; }

        public string StainedGlass { get; }

        public BoardShelfPlace Place { get; }

        /// <summary>A vaga "Nova prancha".</summary>
        public bool IsNew => OrderId == null && Board == null;

        /// <summary>Espera na estante: pode ir à mesa ou ser desfeita.</summary>
        public bool OnTheRack => RackIndex >= 0;

        /// <summary>A da galeria que já está na mesa e ainda se monta (HTML: estado "cartao").</summary>
        public bool CanGoToTheTable => Board != null && !OnTheRack && Board.Stage == BoardStage.Card;
    }
}
