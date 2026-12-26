using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// B09/B10 · galeria de Bath e estante de pranchas (v10.3): levar a prancha da pasta para a mesa ou a estante,
    /// montar na bancada, embalar, despachar, e a estante (até 3 com a da mesa).
    /// HTML: app.js L21465–21610 (estante, pedido rápido) e L23480–24017 (ciclo da galeria).
    /// </summary>
    public static class GalleryFlow
    {
        /// <summary>Pranchas que cabem: a da mesa mais as da estante. HTML: NV.PRS_MAX.</summary>
        public const int RackCapacity = 3;

        /// <summary>A estante está cheia (contando a prancha da mesa). HTML: NV.prsCheia.</summary>
        public static bool RackIsFull(GameState s) => s.BoardRack.Count + (s.ActiveBoard != null ? 1 : 0) >= RackCapacity;

        /// <summary>Dá para começar uma prancha nova pela pasta. HTML: NV.galNova.</summary>
        public static bool CanStartNewBoard(GameState s) => s.GalleryUnlocked && !RackIsFull(s);

        /// <summary>O pedido rápido do vidro que falta está liberado: conta aberta e loja aberta. HTML: NV.galPodePedir.</summary>
        public static bool CanQuickOrder(GameState s, IGameContent c) => s.GlassCoAccount && GlassCoFlow.IsOpen(s, c);

        /// <summary>
        /// Leva a prancha escolhida na pasta. HTML: NV.galLevar — calcula peças, valor e vidro; recusa combinação repetida;
        /// sem vidro, pede o que falta (se o jogador aceitou) e manda para a estante; com vidro, debita e vai para a mesa,
        /// ou para a estante se a mesa estiver ocupada por outra prancha ou pelos painéis de um cliente.
        /// </summary>
        public static TakeResult Take(GameState s, IGameContent c, BoardRequest request, bool quickOrderIfShort)
        {
            GlassFlow.Init(s, c);
            var pieces = c.PieceCount(request.StainedGlass, request.Cut, request.Size, request.Scale);
            var saleKey = GalleryBoard.SaleKeyOf(request.StainedGlass, request.Cut, pieces);
            var alreadySold = s.GallerySold.ContainsKey(saleKey);
            var board = new GalleryBoard
            {
                StainedGlass = request.StainedGlass,
                Cut = request.Cut,
                Size = request.Size,
                Scale = request.Scale,
                Pieces = pieces,
                Stage = BoardStage.Card,
                Value = SaleValueNow(s, request.StainedGlass, request.Cut, pieces),
                AlreadySold = alreadySold,
                Need = GalleryRules.Need(pieces, c.GallerySplit(request.StainedGlass)),
            };

            if (IsDuplicate(s, board.Key)) return TakeResult.Duplicate;

            var toRack = s.ActiveBoard != null || (s.Panels == PanelsLocation.Table && !string.IsNullOrEmpty(s.CurrentOrder) && !s.Built);
            var shortfall = Shortfall(s, board.Need);
            if (shortfall.Count > 0)
            {
                if (!quickOrderIfShort || QuickOrder(s, c, shortfall) == 0) return TakeResult.ShortOfGlass;
                s.BoardRack.Add(board);
                return TakeResult.OrderedGlassToRack;
            }

            Debit(s, board.Need);
            board.Debited = true;
            if (toRack)
            {
                s.BoardRack.Add(board);
                return TakeResult.ToRack;
            }
            s.ActiveBoard = board;
            return TakeResult.OnTable;
        }

        /// <summary>
        /// Pedido rápido do vidro que falta: paga o custo da Glass Co. e põe no pedido de amanhã, com cada família
        /// arredondada para cima em 0,2 m². Devolve o custo, ou 0 se não houver xelins. HTML: NV.galPedirFalta.
        /// </summary>
        public static int QuickOrder(GameState s, IGameContent c, GlassAmounts shortfall)
        {
            var cost = GlassRules.Cost(shortfall, c.FamilyPrices);
            if (s.Coins < cost) return 0;
            s.Coins -= cost;
            LedgerFlow.Record(s, -cost, LedgerReason.Purchase);
            s.Glass.Ordered ??= new GlassAmounts();
            foreach (var f in shortfall.Families)
                s.Glass.Ordered.Set(f, GlassRules.RoundTenth(s.Glass.Ordered.Get(f) + math.ceil(shortfall.Get(f) * 5 - 1e-6) / 5));
            return cost;
        }

        /// <summary>
        /// A bancada terminou a prancha da mesa: a bancada paga (marca a venda e a estreia do desenho) e o painel fica
        /// montado na mesa. HTML: f.pagarLivre + GWhook.galDone + GW.closeBench("gal").
        /// </summary>
        public static void CompleteOnBench(GameState s)
        {
            var b = s.ActiveBoard;
            if (b == null) return;
            // HTML: f.marcarLivre, antes de pagar.
            if (!s.GalleryCuts.TryGetValue(b.StainedGlass, out var cuts)) s.GalleryCuts.Add(b.StainedGlass, cuts = new HashSet<string>());
            cuts.Add(b.Cut);
            var value = s.EconomyEnabled ? SaleValueNow(s, b.StainedGlass, b.Cut, b.Pieces) : 0;
            if (value > 0)
            {
                s.GallerySold[b.SaleKey] = s.Day;
                s.GalleryShownDesigns.Add(b.StainedGlass);
            }
            b.Value = value;
            b.AlreadySold = value == 0;
            b.Stage = BoardStage.Built;
            s.GalleryTables.Remove(b.Key); // HTML: cs, ftq_tirarMesaLivre(h)
            s.ToolLevel++; // HTML: GWhook.galDone, de.ferrNiv++
        }

        /// <summary>
        /// A mesa da oficina é da encomenda em produção, não da prancha: o painel da galeria já montado fica. HTML:
        /// NV.galCede("mesa").
        /// </summary>
        public static bool OrderTakesTheTable(GameState s) =>
            s.ActiveBoard != null && OrderFlow.HasActiveOrder(s) && !s.Built && s.ActiveBoard.Stage != BoardStage.Built;

        /// <summary>
        /// O caixote do pátio está com a galeria e a encomenda espera o despacho para usá-lo. HTML: NV.galStation
        /// (96b64ee4).
        /// </summary>
        public static bool OrderWaitsForTheCrate(GameState s) =>
            s.ActiveBoard?.Stage == BoardStage.Crate && !string.IsNullOrEmpty(s.CurrentOrder) &&
            (s.Panels == PanelsLocation.Yard || s.Panels == PanelsLocation.Crate);

        /// <summary>O caixote da galeria está pronto e a charrete não tem vidro a descarregar. HTML: NV.galCarroca.</summary>
        public static bool CanShip(GameState s) =>
            s.ActiveBoard?.Stage == BoardStage.Crate && !(s.Glass?.Cargo?.Count > 0);

        /// <summary>Embala o painel montado no caixote do pátio. HTML: NV.galCaixoteFim.</summary>
        public static bool Pack(GameState s)
        {
            var b = s.ActiveBoard;
            if (b == null || b.Stage != BoardStage.Built) return false;
            b.Stage = BoardStage.Crate;
            return true;
        }

        /// <summary>
        /// Despacha o caixote para Bath: o vale vai para o correio de amanhã e a mesa fica livre. Quem chama vira o dia
        /// em seguida (HTML: virarDia("galeria")). HTML: NV.galCarroca + galDespachar.
        /// </summary>
        public static ShipResult Ship(GameState s)
        {
            var b = s.ActiveBoard;
            if (b == null || b.Stage != BoardStage.Crate) return ShipResult.NotPacked;
            if (s.Glass != null && s.Glass.Cargo != null && s.Glass.Cargo.Count > 0) return ShipResult.CartHasGlass;
            if (s.Panels == PanelsLocation.Cart) return ShipResult.CartHasOrder;

            s.GalleryShipments++;
            s.Pending.Add(new PendingPayment { OrderId = "GAL" + s.GalleryShipments, Gallery = true, Total = b.Value });
            s.ActiveBoard = null;
            return ShipResult.Shipped;
        }

        /// <summary>Devolve a prancha da mesa para a pasta (sem devolver o vidro). HTML: NV.galDevolver / galGuarda.</summary>
        public static void ReturnToFolder(GameState s) => s.ActiveBoard = null;

        /// <summary>
        /// Leva a prancha da estante para a mesa; a que estava na mesa volta para a estante como cartão.
        /// HTML: NV.prsLevar.
        /// </summary>
        public static RackResult RackTake(GameState s, IGameContent c, int index)
        {
            if (index < 0 || index >= s.BoardRack.Count) return RackResult.NotFound;
            var board = s.BoardRack[index];
            if (s.Panels == PanelsLocation.Table && !string.IsNullOrEmpty(s.CurrentOrder) && !s.Built) return RackResult.TableBusyWithOrder;
            if (s.ActiveBoard != null && (s.ActiveBoard.Stage == BoardStage.Built || s.ActiveBoard.Stage == BoardStage.Crate))
                return RackResult.BuiltBoardOnTable;
            if (!board.Debited)
            {
                GlassFlow.Init(s, c);
                if (Shortfall(s, board.Need).Count > 0) return RackResult.ShortOfGlass;
                Debit(s, board.Need);
                board.Debited = true;
            }

            s.BoardRack.RemoveAt(index);
            if (s.ActiveBoard != null)
            {
                s.ActiveBoard.Stage = BoardStage.Card;
                s.BoardRack.Add(s.ActiveBoard);
            }
            board.Stage = BoardStage.Card;
            s.ActiveBoard = board;
            return RackResult.OnTable;
        }

        /// <summary>Desfaz uma prancha da estante: as peças voltam à pasta e o vidro debitado volta à estante. HTML: NV.prsDesfazer.</summary>
        public static bool RackUndo(GameState s, int index)
        {
            if (index < 0 || index >= s.BoardRack.Count) return false;
            var board = s.BoardRack[index];
            s.BoardRack.RemoveAt(index);
            s.GalleryTables.Remove(board.Key); // HTML: __gw103.tirar
            if (board.Debited && s.GlassMode == GlassMode.On && s.Glass != null)
                foreach (var f in board.Need.Families)
                    s.Glass.Stock.Set(f, GlassRules.RoundTenth(s.Glass.Stock.Get(f) + board.Need.Get(f)));
            return true;
        }

        /// <summary>Quanto a galeria paga agora por esta combinação. HTML: f.galValor (gw103_galValor).</summary>
        private static int SaleValueNow(GameState s, string stainedGlass, string cut, int pieces)
        {
            if (!s.EconomyEnabled) return 0;
            return GalleryRules.SaleValue(
                pieces,
                cut == "classico",
                s.GallerySold.ContainsKey(GalleryBoard.SaleKeyOf(stainedGlass, cut, pieces)),
                s.GalleryShownDesigns.Contains(stainedGlass));
        }

        private static bool IsDuplicate(GameState s, string key)
        {
            if (s.ActiveBoard != null && s.ActiveBoard.Key == key) return true;
            foreach (var b in s.BoardRack) if (b.Key == key) return true;
            return false;
        }

        /// <summary>O que falta de vidro para a prancha. HTML: NV.galFaltaDe.</summary>
        public static GlassAmounts Shortfall(GameState s, GlassAmounts need)
        {
            var missing = new GlassAmounts();
            if (s.GlassMode != GlassMode.On) return missing;
            foreach (var f in need.Families)
            {
                var d = GlassRules.RoundTenth(need.Get(f) - s.Glass.Stock.Get(f));
                if (d > 0) missing.Set(f, d);
            }
            return missing;
        }

        /// <summary>Tira o vidro da estante. HTML: NV.galDebitar.</summary>
        private static void Debit(GameState s, GlassAmounts need)
        {
            if (s.GlassMode != GlassMode.On) return;
            foreach (var f in need.Families)
                s.Glass.Stock.Set(f, math.max(0, GlassRules.RoundTenth(s.Glass.Stock.Get(f) - need.Get(f))));
        }
    }
}
