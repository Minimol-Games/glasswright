using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// E09 · a pasta da galeria: escolhe o desenho já montado, o corte e o tamanho da próxima prancha, e diz quanto Bath paga e
    /// o vidro que ela leva. Levar é do <see cref="GalleryFlow"/>. HTML: T07 com NV.pastaVestir e NV.pastaCortes.
    /// </summary>
    public sealed class GalleryFolder
    {
        /// <summary>O mostruário de cortes, na ordem da tela (HTML: NV.CORTES20).</summary>
        public static readonly IReadOnlyList<string> Cuts = new[]
        {
            "classico", "chumbo", "estrutura", "radial", "losangos", "escamas", "favo", "espinha", "tijolinho", "mosaico",
            "leque", "espiral", "ondas", "faixas", "xadrez", "estrela", "teia", "rosacea", "craquele", "caco",
        };

        private const string Classic = "classico";
        private const string Scale = "real";

        // HTML: e.tamanho || 108.
        private const int FirstSize = 108;

        // Os cortes de tamanho fixo têm as mesmas peças em qualquer tamanho (HTML: tamanho null).
        private const int FixedSize = 48;

        private readonly GameState _state;
        private readonly IGameContent _content;
        private int _size = FirstSize;

        public GalleryFolder(GameState state, IGameContent content)
        {
            _state = state;
            _content = content;
            GlassFlow.Init(state, content);
            Designs = DesignsOf(state, content);
            // HTML: vitral: ids[ids.length - 1].
            Design = Designs.Count > 0 ? Designs[Designs.Count - 1] : null;
            KeepSizeOpen();
        }

        /// <summary>
        /// Os desenhos da pasta, na ordem das encomendas: só os de encomenda entregue. HTML: NV.vidMontados e f.vitralAberto
        /// (a montada que ainda não foi entregue continua fechada na pasta).
        /// </summary>
        public static IReadOnlyList<string> DesignsOf(GameState s, IGameContent c) =>
            c.OrderSequence.Where(e => s.Orders[e] == OrderStage.Delivered).Select(c.OrderStainedGlass).Distinct().ToList();

        public IReadOnlyList<string> Designs { get; }

        public string Design { get; private set; }

        public string Cut { get; private set; } = Classic;

        /// <summary>O tamanho da prancha.</summary>
        public int Size => SizeIsFixed ? FixedSize : _size;

        /// <summary>O corte escolhido tem um tamanho só (pelo chumbo e estrutura).</summary>
        public bool SizeIsFixed => BenchSizeRules.RealSizes(Cut).Count == 0;

        /// <summary>Quantas combinações do desenho já estão em Bath (HTML: vendidos).</summary>
        public int SoldOf(string design) => _state.GallerySold.Keys.Count(k => k.StartsWith(design + "|", StringComparison.Ordinal));

        public FolderCutLock LockOf(string cut)
        {
            if (cut == Classic) return FolderCutLock.Open;
            var teacher = cut switch { "chumbo" => "E03", "estrutura" => "E06", "radial" => "E09", _ => null };
            if (teacher == null) return FolderCutLock.FullGame;
            return _state.Orders[teacher] == OrderStage.Delivered ? FolderCutLock.Open : FolderCutLock.TaughtByAnOrder;
        }

        public int OpenCuts => Cuts.Count(c => LockOf(c) == FolderCutLock.Open);

        /// <summary>Os cortes que só existem no jogo completo.</summary>
        public static int FullGameCuts => Cuts.Count - 4;

        /// <summary>Os tamanhos do corte escolhido, com os gigantes no fim; vazio no corte de tamanho fixo.</summary>
        public IReadOnlyList<FolderSize> Sizes
        {
            get
            {
                var sizes = BenchSizeRules.RealSizes(Cut).Select(size =>
                {
                    var pieces = _content.PieceCount(Design, Cut, size, Scale);
                    return new FolderSize(size, pieces, ValueOf(pieces), IsCopy(pieces), SalesToOpen(Cut, size), false);
                });
                return sizes.Concat(BenchSizeRules.GiantSizes(Cut)
                    .Select(size => new FolderSize(size, size, 0, false, FolderSize.FullGame, true))).ToList();
            }
        }

        public int Pieces => _content.PieceCount(Design, Cut, Size, Scale);

        /// <summary>Quanto Bath paga pela escolhida (HTML: f.galValor).</summary>
        public int Value => ValueOf(Pieces);

        public bool Copy => IsCopy(Pieces);

        /// <summary>O desenho ainda não esteve em Bath (HTML: estreia).</summary>
        public bool Premiere => !_state.GalleryShownDesigns.Contains(Design);

        /// <summary>Quanto o corte acrescenta ao preço; 0 no clássico (HTML: ×1,1).</summary>
        public int CutBonus => Cut == Classic || !_state.EconomyEnabled
            ? 0
            : GalleryRules.SaleValue(Pieces, false, false, true) - GalleryRules.SaleValue(Pieces, true, false, true);

        public GlassAmounts Need => GalleryRules.Need(Pieces, _content.GallerySplit(Design));

        public GlassAmounts Missing => GalleryFlow.Shortfall(_state, Need);

        /// <summary>O preço do vidro que falta (HTML: NV.vidCusto).</summary>
        public int MissingCost => GlassRules.Cost(Missing, _content.FamilyPrices);

        public FolderGlass Glass
        {
            get
            {
                if (_state.GlassMode != GlassMode.On) return FolderGlass.NotCounted;
                if (Missing.Count == 0) return FolderGlass.Enough;
                if (!GalleryFlow.CanQuickOrder(_state, _content)) return FolderGlass.BuyAtTheShop;
                return _state.Coins < MissingCost ? FolderGlass.TooExpensive : FolderGlass.CanOrder;
            }
        }

        public bool RackIsFull => GalleryFlow.RackIsFull(_state);

        /// <summary>A prancha escolhida pode sair da pasta, com o vidro da estante ou pedindo o que falta.</summary>
        public bool CanTake => !RackIsFull && Glass != FolderGlass.BuyAtTheShop && Glass != FolderGlass.TooExpensive;

        /// <summary>O bilhete da Ada, só no dia em que a pasta abre pela 1ª vez (HTML: de.galBil).</summary>
        public bool ReadAdasNote()
        {
            _state.GalleryFolderFirstDay ??= _state.Day;
            return _state.GalleryFolderFirstDay == _state.Day;
        }

        public void SelectDesign(string design)
        {
            if (Designs.Contains(design)) Design = design;
        }

        /// <summary>Troca o corte, levando o tamanho para o equivalente dele (HTML: a3); o fechado não muda nada.</summary>
        public bool SelectCut(string cut)
        {
            if (LockOf(cut) != FolderCutLock.Open) return false;
            _size = BenchSizeRules.TableSize(cut, _size, false, Cut) ?? _size;
            Cut = cut;
            KeepSizeOpen();
            return true;
        }

        public bool SelectSize(int size)
        {
            if (!Sizes.Any(s => s.Size == size && s.Open)) return false;
            _size = size;
            return true;
        }

        /// <summary>Leva a prancha, pedindo o vidro que faltar. HTML: NV.galLevar.</summary>
        public TakeResult Take() => GalleryFlow.Take(_state, _content, new BoardRequest(Design, Cut, Size, Scale), Glass == FolderGlass.CanOrder);

        // HTML: gw103_tamFechado: dois tamanhos abertos e mais um por venda; o radial de 360 não entra na demo (tamTrancados).
        private int SalesToOpen(string cut, int size)
        {
            if (cut == "radial" && size == 360) return FolderSize.FullGame;
            var sizes = BenchSizeRules.RealSizes(cut);
            for (var i = 2; i < sizes.Count; i++)
                if (sizes[i] == size) return Math.Max(0, i - 1 - _state.GallerySold.Count);
            return 0;
        }

        // HTML: gw103_tamFechado(n, c) && (c = P.find(aberto)).
        private void KeepSizeOpen()
        {
            if (SizeIsFixed || SalesToOpen(Cut, _size) == 0) return;
            _size = BenchSizeRules.RealSizes(Cut).First(s => SalesToOpen(Cut, s) == 0);
        }

        private int ValueOf(int pieces) => GalleryFlow.SaleValueNow(_state, Design, Cut, pieces);

        private bool IsCopy(int pieces) => _state.GallerySold.ContainsKey(GalleryBoard.SaleKeyOf(Design, Cut, pieces));
    }
}
