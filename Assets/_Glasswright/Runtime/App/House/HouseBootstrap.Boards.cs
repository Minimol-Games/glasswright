using System;
using System.Collections.Generic;
using System.Globalization;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using Glasswright.Framework.Reading;
using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // E06 · a estante de pranchas: abre pelo cavalete da oficina. As regras são do BoardShelf e do GalleryFlow; aqui só se montam
    // os textos e se leva o jogador à mesa ou à pasta (HTML: SCR.pran, NV.prsLevar, NV.prsDesfazer e NV.galNova).
    public sealed partial class HouseBootstrap
    {
        // Os cortes na ordem do _boardCuts (HTML: CORTE).
        private static readonly string[] BoardCutIds = { "classico", "chumbo", "estrutura", "radial" };

        [Header("Estante de pranchas (E06)")]
        [SerializeField] private BoardShelfView _boardsView;

        [Tooltip("Os textos, na ordem do BoardShelfText.")]
        [SerializeField] private LocalizedString[] _boardsTexts = new LocalizedString[0];

        [Tooltip("Em que pé está cada prancha, na ordem do BoardShelfPlace, sem o None.")]
        [SerializeField] private LocalizedString[] _boardPlaces = new LocalizedString[0];

        [Tooltip("O nome do tamanho da janela, da bandeira ao vitral de igreja (HTML: NV.galTamNome).")]
        [SerializeField] private LocalizedString[] _boardSizes = new LocalizedString[0];

        [Tooltip("O nome do corte: clássico, pelo chumbo, estrutura primeiro e radial.")]
        [SerializeField] private LocalizedString[] _boardCuts = new LocalizedString[0];

        private BoardShelf _boards;
        private IDisposable _boardsLayer;

        /// <summary>A tela da estante de pranchas (para os testes).</summary>
        internal BoardShelfView BoardsScreen => _boardsView;

        /// <summary>Abre a estante de pranchas (HTML: NV.estanteAbrir).</summary>
        internal void OpenBoards()
        {
            if (_boardsView == null || _boardsView.Shown || Owner == null) return;
            _boards = new BoardShelf(State, _content);
            _boardsLayer ??= Owner.Open(InputLayer.Paper);
            _boardsView.Show(BoardsContent(null), Reading.LastVia == InputVia.Gamepad, new BoardShelfActions
            {
                Select = SelectBoard,
                Move = step =>
                {
                    _boards.Move(step);
                    _boardsView.Refresh(BoardsContent(null));
                },
                Main = ActOnTheBoard,
                Undo = AskToUndoTheBoard,
                Leave = () => LeaveBoards(null),
            });
        }

        // HTML: act("sel"): o clique na escolhida vale por Enter.
        private void SelectBoard(int index)
        {
            if (index == _boards.Selected)
            {
                ActOnTheBoard();
                return;
            }
            _boards.Select(index);
            _boardsView.Refresh(BoardsContent(null));
        }

        // HTML: act("enter").
        private void ActOnTheBoard()
        {
            var item = _boards.Current;
            if (item.IsNew) LeaveBoards(OpenTheFolder);
            else if (item.CanGoToTheTable) LeaveBoards(WorkOnTheBoard);
            else if (item.OnTheRack) TakeBoard(item);
        }

        private void TakeBoard(BoardShelfItem item)
        {
            var refused = GalleryFlow.RackTake(State, _content, item.RackIndex) switch
            {
                RackResult.TableBusyWithOrder => Board(BoardShelfText.BusyWithOrder, ClientNames.First(OrderClient(State.CurrentOrder))),
                RackResult.BuiltBoardOnTable => Board(BoardShelfText.BuiltOnTable),
                RackResult.ShortOfGlass => Board(BoardShelfText.ShortOfGlass, GlassList(_boards.Missing(item.Board))),
                _ => null,
            };
            if (refused == null) LeaveBoards(WorkOnTheBoard);
            else _boardsView.Refresh(BoardsContent(refused));
        }

        // HTML: St.go("oficina") e NV.galMesa().
        private void WorkOnTheBoard()
        {
            GoToTheStation(RoomIds.Workshop, TableStation);
            OpenGalleryTable();
        }

        // HTML: NV.galNova.
        private void OpenTheFolder()
        {
            if (State.GalleryUnlocked) GoToTheGalleryFolder();
            else ShowPlain(Board(BoardShelfText.FolderTied));
        }

        // HTML: NV.prsDesfazer: pergunta e, no "Desfazer", a prancha sai e o vidro volta.
        private void AskToUndoTheBoard()
        {
            var item = _boards.Current;
            if (!item.OnTheRack || _confirm == null || _confirm.Shown) return;
            _boardsView.Waiting = true;
            _confirmLayer ??= Owner.Open(InputLayer.Confirm);
            _confirm.Closed -= OnConfirmClosed;
            _confirm.Closed += OnConfirmClosed;
            _confirm.Closed -= BackToTheBoards;
            _confirm.Closed += BackToTheBoards;
            _confirm.Show(Board(BoardShelfText.UndoQuestion), Board(BoardShelfText.Undo), () =>
            {
                GalleryFlow.RackUndo(State, item.RackIndex);
                _boardsView.Refresh(BoardsContent(null));
            }, Board(BoardShelfText.Keep), null);
        }

        // As teclas voltam à estante no quadro seguinte ao da resposta.
        private async void BackToTheBoards()
        {
            _confirm.Closed -= BackToTheBoards;
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            _boardsView.Waiting = false;
        }

        // A camada sai no quadro seguinte, para a tecla que fechou a tela não chegar à casa.
        private async void LeaveBoards(Action then)
        {
            if (_boards == null) return;
            _boards = null;
            _boardsView.Close();
            then?.Invoke();
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            if (_boardsView != null && _boardsView.Shown) return;
            _boardsLayer?.Dispose();
            _boardsLayer = null;
        }

        // ---------- os textos ----------

        private BoardShelfPage BoardsContent(string message)
        {
            var page = new BoardShelfPage
            {
                Close = Board(BoardShelfText.Close),
                Title = Board(BoardShelfText.Title),
                Subtitle = Board(BoardShelfText.Subtitle),
                Coins = State.Coins.ToString(CultureInfo.InvariantCulture),
                CoinsUnit = CoinsUnit(State.Coins),
                InTheTin = Shop(GlassCoText.InTheTin),
                Selected = _boards.Selected,
                Message = message,
            };
            foreach (var item in _boards.Items)
                page.Cards.Add(item.IsNew ? NewBoardCard() : item.OrderId != null ? OrderBoardCard(item) : GalleryBoardCard(item));
            void Hint(BoardShelfText text, string key) => page.Hints.Add(new KeyValuePair<string[], string>(new[] { key }, Board(text)));
            Hint(BoardShelfText.HintBoard, "\u2190\u2192");
            Hint(BoardShelfText.HintTake, "A");
            Hint(BoardShelfText.HintBack, "B");
            return page;
        }

        private BoardShelfCard NewBoardCard()
        {
            var open = _boards.FolderOpen;
            return new BoardShelfCard
            {
                New = true,
                Name = Board(BoardShelfText.NewName),
                Note = Board(BoardShelfText.NewNote),
                Heading = Board(BoardShelfText.NewHeading),
                Title = Board(BoardShelfText.NewTitle),
                Text = Board(BoardShelfText.NewText),
                SmallText = Board(BoardShelfText.NewGlass) + (open ? "" : "<br><br>" + Board(BoardShelfText.NewClosed)),
                MainButton = open ? Board(BoardShelfText.NewOpen) : null,
            };
        }

        private BoardShelfCard OrderBoardCard(BoardShelfItem item)
        {
            var id = item.OrderId;
            var card = new BoardShelfCard
            {
                Order = true,
                Picture = GlassPicture(item.StainedGlass),
                Name = ClientNames.First(OrderClient(id)),
                Heading = Board(BoardShelfText.OrderHeading, OrderClient(id)),
                Title = OrderTitle(id),
                Subtitle = PlaceOf(id),
            };
            AddBoardFacts(card, item, _boards.OrderPieces(id).ToString(CultureInfo.InvariantCulture),
                Board(BoardShelfText.OnDelivery, CoinsText(PayPreview(id))));
            return card;
        }

        private BoardShelfCard GalleryBoardCard(BoardShelfItem item)
        {
            var board = item.Board;
            var card = new BoardShelfCard
            {
                Picture = GlassPicture(item.StainedGlass),
                Percent = _boards.Percent(board),
                Name = item.OnTheRack ? null : Board(BoardShelfText.OnTheTable),
                Heading = Board(BoardShelfText.GalleryHeading),
                Title = StainedGlassName(item.StainedGlass),
                Subtitle = At(_boardSizes, BoardShelf.SizeNameIndex(board.Pieces)) + " \u00B7 "
                    + At(_boardCuts, Array.IndexOf(BoardCutIds, board.Cut)),
                MainButton = item.OnTheRack ? Board(BoardShelfText.TakeToTheTable)
                    : item.CanGoToTheTable ? Board(BoardShelfText.GoToTheTable) : null,
                UndoButton = item.OnTheRack ? Board(BoardShelfText.Undo) : null,
            };
            AddBoardFacts(card, item, Board(BoardShelfText.PiecesOf, _boards.PiecesDone(board), board.Pieces),
                Board(board.AlreadySold ? BoardShelfText.CopyPays : BoardShelfText.BathPays, CoinsText(board.Value)));
            return card;
        }

        private void AddBoardFacts(BoardShelfCard card, BoardShelfItem item, string pieces, string pay)
        {
            void Fact(BoardShelfText name, string value) => card.Facts.Add(new KeyValuePair<string, string>(Board(name), value));
            Fact(BoardShelfText.Pieces, pieces);
            Fact(BoardShelfText.Pays, pay);
            Fact(BoardShelfText.Now, At(_boardPlaces, (int)item.Place - 1));
        }

        private string Board(BoardShelfText text, params object[] args) => At(_boardsTexts, (int)text, args);
    }
}
