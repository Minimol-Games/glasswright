using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// E06 · a estante de pranchas: tudo o que está em andamento, a encomenda e as da galeria, e a vaga de uma nova enquanto
    /// couber. Levar à mesa e desfazer são do <see cref="GalleryFlow"/>. HTML: SCR.pran.
    /// </summary>
    public sealed class BoardShelf
    {
        private readonly GameState _state;
        private readonly IGameContent _content;
        private int _selected;

        public BoardShelf(GameState state, IGameContent content)
        {
            _state = state;
            _content = content;
        }

        /// <summary>As pranchas, na ordem: a encomenda, a da mesa, as da estante e a nova (HTML: itens).</summary>
        public IReadOnlyList<BoardShelfItem> Items
        {
            get
            {
                var s = _state;
                var items = new List<BoardShelfItem>();
                if (ActiveOrder(s) is { } order)
                    items.Add(new BoardShelfItem(order, null, -1, _content.OrderStainedGlass(order),
                        !s.Measured ? BoardShelfPlace.MeasureFirst : !s.Built ? BoardShelfPlace.OnTable : BoardShelfPlace.OrderBuilt));
                if (s.ActiveBoard is { } active)
                    items.Add(new BoardShelfItem(null, active, -1, active.StainedGlass, active.Stage switch
                    {
                        BoardStage.Built => BoardShelfPlace.ReadyForTheCrate,
                        BoardStage.Crate => BoardShelfPlace.InTheCrate,
                        _ => BoardShelfPlace.OnTable,
                    }));
                for (var i = 0; i < s.BoardRack.Count; i++)
                    items.Add(new BoardShelfItem(null, s.BoardRack[i], i, s.BoardRack[i].StainedGlass, OnTheRack(s.BoardRack[i])));
                if (!GalleryFlow.RackIsFull(s)) items.Add(new BoardShelfItem(null, null, -1, null, BoardShelfPlace.None));
                return items;
            }
        }

        /// <summary>A posição escolhida, sempre dentro da lista (HTML: draw).</summary>
        public int Selected => math.clamp(_selected, 0, Items.Count - 1);

        public BoardShelfItem Current => Items[Selected];

        /// <summary>A pasta da galeria já abriu (HTML: galLib).</summary>
        public bool FolderOpen => _state.GalleryUnlocked;

        public void Select(int index) => _selected = math.clamp(index, 0, Items.Count - 1);

        public void Move(int step) => Select(Selected + step);

        /// <summary>As peças da encomenda (HTML: pecasEnc).</summary>
        public int OrderPieces(string orderId) => _content.CardPieces(orderId);

        /// <summary>Quanto da prancha já está montado, em % (HTML: NV.prsPct, ftq_pctMesa).</summary>
        public int Percent(GalleryBoard board)
        {
            if (!_state.GalleryTables.TryGetValue(board.Key, out var record) || record.Table == null) return 0;
            var pieces = record.Table.Pieces;
            return pieces.Count == 0 ? 0 : (int)math.floor((double)pieces.Count(p => p.Placed) / pieces.Count * 100 + 0.5);
        }

        /// <summary>As peças montadas que a ficha conta (HTML: feitas).</summary>
        public int PiecesDone(GalleryBoard board) => board.Stage == BoardStage.Card
            ? (int)math.floor(Percent(board) * board.Pieces / 100.0 + 0.5)
            : board.Pieces;

        /// <summary>
        /// O nome do tamanho da janela pelas peças, de 0 (bandeira) a 5 (vitral de igreja). HTML: NV.galTamNome.
        /// </summary>
        public static int SizeNameIndex(int pieces) =>
            pieces <= 60 ? 0 : pieces <= 120 ? 1 : pieces <= 200 ? 2 : pieces <= 320 ? 3 : pieces <= 450 ? 4 : 5;

        /// <summary>O vidro que falta para uma prancha (HTML: NV.galFaltaDe).</summary>
        public GlassAmounts Missing(GalleryBoard board) => GalleryFlow.Shortfall(_state, board.Need);

        // HTML: encAtiva.
        private static string ActiveOrder(GameState s)
        {
            if (string.IsNullOrEmpty(s.CurrentOrder)) return null;
            var stage = s.Orders[s.CurrentOrder];
            return stage == OrderStage.NotArrived || stage == OrderStage.Delivered || stage == OrderStage.Letter
                ? null : s.CurrentOrder;
        }

        private BoardShelfPlace OnTheRack(GalleryBoard board)
        {
            if (board.Debited) return BoardShelfPlace.WaitingForTheTable;
            GlassFlow.Init(_state, _content);
            if (GalleryFlow.Shortfall(_state, board.Need).Count == 0) return BoardShelfPlace.GlassArrived;
            return _state.Glass.Ordered != null || _state.Glass.Cargo != null ? BoardShelfPlace.GlassOnTheWay : BoardShelfPlace.ShortOfGlass;
        }
    }
}
