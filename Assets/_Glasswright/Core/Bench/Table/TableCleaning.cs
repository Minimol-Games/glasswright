using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D03 · a etapa de preparar a mesa e o pano no ponteiro. Ao abrir com peças sujas, elas vão para a bandeja de
    /// limpeza, maiores, e as outras saem da mesa; o pano limpa (traço, clique com os gestos por clique, ou a varrida
    /// rápida com a limpeza rápida ou o Pano macio); cada peça limpa vai para as vagas das limpas, e ,6 s depois da
    /// última a mesa passa a montar, com as peças da bandeja arrumadas em volta do tabuleiro. No montar, o pano é uma
    /// ferramenta que liga e desliga. HTML: ts, rs, v6, y6, L2, I7, ss, q7, o pointerdown/ha/A6 do canvas com K e o
    /// resto do E5 (a volta da bandeja). A separação manual (oficio.separacao, D08) não entra aqui.
    /// </summary>
    public sealed class TableCleaning
    {
        /// <summary>A bandeja de limpeza, em px da tela e da mesa (HTML: I1).</summary>
        public static readonly double4 Tray = new double4(560, 200, 800, 560);

        /// <summary>A área das peças limpas, à esquerda (HTML: y5).</summary>
        public static readonly double4 CleanArea = new double4(130, 200, 380, 560);

        /// <summary>Duração da ida das sujas à bandeja (HTML: ts, mover(…, ,45)).</summary>
        public const double TrayMoveDuration = .45;

        /// <summary>Duração e atraso da ida da peça limpa à vaga (HTML: E5, mover(…, ,35, ,2)).</summary>
        public const double SlotMoveDuration = .35;

        public const double SlotMoveDelay = .2;

        /// <summary>Espera entre a última peça limpa e o montar (HTML: v6, Q2.auto = ,6).</summary>
        public const double AutoAssembleDelay = .6;

        /// <summary>
        /// Fração da largura da bandeja que a varrida rápida precisa cobrir para limpar tudo (HTML: K.x1 − K.x0 ≥
        /// I1.w · ,7).
        /// </summary>
        public const double QuickSweepWidth = .7;

        private const double TrayFill = .62; // HTML: ts, min(l2, p2, 240) · ,62 / maior lado
        private const double TrayCellCap = 240;
        private const double MaxTrayScale = 3;
        private const double SlotFirstRow = 120; // HTML: rs, y5.y + 120 + 180 · linha
        private const double SlotRowStep = 180;

        private readonly BenchTable _table;
        private readonly TableCloth _cloth;
        private int _slots;
        private bool _quickStroke;
        private double2 _from;
        private double _x0, _x1;

        /// <param name="quick">A limpeza da oficina é a rápida (HTML: oficio.limpeza "rapida").</param>
        /// <param name="clickGestures">Gestos por clique na acessibilidade (HTML: acesso.gestos_clique).</param>
        /// <param name="softCloth">Ferramenta Pano macio: raio 40 e a varrida rápida (HTML: f.panoMacio()).</param>
        public TableCleaning(BenchTable table, TableCloth cloth, bool quick = false, bool clickGestures = false,
            bool softCloth = false)
        {
            _table = table;
            _cloth = cloth;
            Quick = quick || softCloth;
            ClickGestures = clickGestures;
            cloth.Radius = softCloth ? TableCloth.SoftClothRadius : TableCloth.DefaultRadius;
            cloth.PieceCleaned += OnCleaned;
            table.Completed += OnCompleted;
        }

        // D03 · HTML: ns, ao fechar a janela as peças ainda sujas começam a apagar a sujeira (sujaFade = 1). D05 · e o
        // pano desliga (B = false).
        private void OnCompleted()
        {
            ClothOn = false;
            foreach (var p in _table.Pieces)
                if (p.Dirt != null && !p.Dirt.Clean)
                    p.DirtFade = 1;
        }

        /// <summary>A etapa da mesa (HTML: S).</summary>
        public BenchStage Stage { get; private set; } = BenchStage.Assemble;

        /// <summary>O pano ligado no montar (HTML: B).</summary>
        public bool ClothOn { get; private set; }

        /// <summary>A varrida rápida com o ponteiro, ou o traço do pano, está em andamento (HTML: K).</summary>
        public bool Stroking => _quickStroke || _cloth.Stroking;

        /// <summary>O traço em andamento é a varrida rápida (HTML: K.rapida).</summary>
        public bool QuickStroke => _quickStroke;

        /// <summary>A varrida rápida limpa as sujas no preparar (HTML: I7, limpeza rápida ou Pano macio).</summary>
        public bool Quick { get; }

        /// <summary>Gestos por clique: um clique na suja a limpa sozinha (HTML: acesso.gestos_clique).</summary>
        public bool ClickGestures { get; }

        /// <summary>
        /// O preparar abriu com peças na bandeja: os rótulos "Bandeja de limpeza" e "Peças limpas" ficam à vista (HTML:
        /// ts, só com A.length).
        /// </summary>
        public bool HasTray { get; private set; }

        /// <summary>O botão "Limpar tudo" está à vista: no preparar com bandeja e a limpeza rápida (HTML: ts e I7).</summary>
        public bool ShowsCleanAll => Stage == BenchStage.Prepare && HasTray && Quick;

        /// <summary>
        /// D03 · o "Limpar tudo": varre todas as sujas à vista em ,8 s (HTML: q7). Só com o botão à vista; devolve false
        /// sem ele ou sem suja.
        /// </summary>
        public bool CleanAll() => ShowsCleanAll && _cloth.StartQuickClean();

        /// <summary>Segundos até o montar sozinho depois da última limpa, ou null (HTML: Q2.auto).</summary>
        public double? AutoAssembleIn { get; private set; }

        /// <summary>Há alguma peça suja ainda (HTML: z).</summary>
        public bool AnyDirty => _table.Pieces.Any(p => p.Dirt != null && !p.Dirt.Clean);

        /// <summary>A etapa mudou.</summary>
        public event Action<BenchStage> StageChanged;

        /// <summary>
        /// Apertou numa peça da bandeja fora do pano: a dica de limpar (HTML: gw103_dicaLimpar).
        /// </summary>
        public event Action<TablePiece> CleanHint;

        /// <summary>
        /// Abre a mesa: preparar se há peça suja fora do lugar, senão montar (HTML: gr, S = C() ? "preparar" :
        /// "montar", e ts). A mesa retomada (<paramref name="saved"/>) que já montava continua montando, mesmo com peça
        /// suja (o "Montar já").
        /// </summary>
        public void Open(TableCamera camera, BenchStage? saved = null)
        {
            if (AnyDirty && (saved ?? BenchStage.Prepare) == BenchStage.Prepare) Prepare(camera);
            else
            {
                Stage = BenchStage.Assemble;
                StageChanged?.Invoke(Stage);
            }
        }

        /// <summary>
        /// Entra no preparar: as sujas fora do lugar vão, em grade, para a bandeja de limpeza, por cima das outras e
        /// maiores (até 3×); as outras soltas saem da mesa (HTML: ts).
        /// </summary>
        public void Prepare(TableCamera camera)
        {
            Stage = BenchStage.Prepare;
            HasTray = false;
            camera?.FocusBoard(true);
            ClothOn = false;
            var dirty = _table.Pieces.Where(p => p.Dirt != null && !p.Dirt.Clean && !p.Placed).ToList();
            foreach (var p in _table.Pieces) p.Hidden = false;
            if (dirty.Count > 0)
            {
                HasTray = true;
                var d = dirty.Count;
                var cols = math.min(d, d <= 3 ? d : (int)math.ceil(math.sqrt(d * 1.6)));
                var rows = (int)math.ceil(d / (double)cols);
                double w = Tray.z / cols, h = Tray.w / rows;
                for (var i = 0; i < d; i++)
                {
                    var p = dirty[i];
                    int col = i % cols, row = i / cols;
                    _table.Slide(p, new double2(Tray.x + w * (col + .5), Tray.y + h * (row + .5)), TrayMoveDuration);
                    p.InCleaningTray = true;
                    _table.BringToFront(p);
                    var raw = p.Shape.RawBounds;
                    var size = math.max(raw.z, raw.w) * _table.BoardScale;
                    p.ScaleTarget = math.clamp(math.min(math.min(w, h), TrayCellCap) * TrayFill / size, 1,
                        MaxTrayScale);
                }
            }
            foreach (var p in _table.Pieces)
                if (!p.Placed && !p.InCleaningTray)
                    p.Hidden = true;
            _slots = 0;
            AutoAssembleIn = null;
            StageChanged?.Invoke(Stage);
        }

        /// <summary>
        /// A limpeza passou a ser da casa no meio da mesa (opção "A casa faz", oficio.limpeza = pular): as sujas ficam
        /// limpas na hora, sem o brilho nem a vaga das limpas, e no preparar o montar vem sozinho ,6 s depois (HTML: bs,
        /// limparTudo em cada suja e v6). A mesa nova com a opção já vem sem sujas (<c>BenchOpeningFlow</c>).
        /// </summary>
        public void SkipCleaning()
        {
            foreach (var p in _table.Pieces)
                if (p.Dirt != null && !p.Dirt.Clean)
                    p.Dirt.CleanAll();
            // HTML: v6, só no preparar e sem a separação manual (que o porte ainda não tem, D08).
            if (Stage == BenchStage.Prepare && !AnyDirty) AutoAssembleIn = AutoAssembleDelay;
        }

        /// <summary>
        /// Passa a montar (HTML: y6, também o botão "Montar já"): as peças voltam à mesa, as da bandeja no tamanho
        /// normal e arrumadas em volta do tabuleiro, e a câmera volta ao centro.
        /// </summary>
        public void Assemble(TableCamera camera)
        {
            if (Stage == BenchStage.Assemble) return;
            var fromPrepare = Stage == BenchStage.Prepare;
            Stage = BenchStage.Assemble;
            AutoAssembleIn = null;
            HasTray = false;
            if (fromPrepare) camera?.Center(false);
            var tray = _table.Pieces.Where(p => p.InCleaningTray).ToList();
            foreach (var p in _table.Pieces)
            {
                p.InCleaningTray = false;
                p.Hidden = false;
                p.ScaleTarget = 1;
            }
            if (fromPrepare && tray.Count > 0) _table.LayoutFromTray(tray);
            ClothOn = false;
            StageChanged?.Invoke(Stage);
        }

        /// <summary>
        /// D06 · passa a soldar, com a mesa completa (HTML: ca, S = "soldar"): o pano desliga e a câmera volta ao
        /// tabuleiro (HTML: v.focarTabuleiro()).
        /// </summary>
        public void BeginSolder(TableCamera camera)
        {
            if (Stage == BenchStage.Solder) return;
            Stage = BenchStage.Solder;
            AutoAssembleIn = null;
            ClothOn = false;
            camera?.FocusBoard(false);
            StageChanged?.Invoke(Stage);
        }

        /// <summary>
        /// D07 · passa a polir, depois da solda (HTML: aoFim → ftq_polir, Ftq.polindo): a câmera fica onde a solda a
        /// deixou.
        /// </summary>
        public void BeginPolish()
        {
            if (Stage == BenchStage.Polish) return;
            Stage = BenchStage.Polish;
            AutoAssembleIn = null;
            ClothOn = false;
            StageChanged?.Invoke(Stage);
        }

        /// <summary>
        /// Liga ou desliga o pano no montar; sem peça suja, fica desligado. Devolve false fora do montar (HTML: L2, só
        /// com S = "montar").
        /// </summary>
        public bool ToggleCloth()
        {
            if (Stage != BenchStage.Assemble) return false;
            ClothOn = AnyDirty && !ClothOn;
            return true;
        }

        /// <summary>
        /// A peça suja mais de cima sob o ponto, solta ou encaixada, fora as ocultas (HTML: ss, pecaEm com o filtro
        /// das sujas).
        /// </summary>
        public TablePiece DirtyAt(double2 world)
        {
            TablePiece best = null;
            foreach (var p in _table.Pieces)
                if (p.Dirt != null && !p.Dirt.Clean && !p.Hidden && (best == null || p.Z > best.Z) &&
                    _table.Contains(p, world))
                    best = p;
            return best;
        }

        /// <summary>
        /// Apertou o botão principal em <paramref name="world"/> (px da mesa) e <paramref name="screen"/> (px lógicos
        /// da tela). Devolve o que o pano fez; com <see cref="ClothPress.None"/>, o aperto segue para pegar peças
        /// (HTML: pointerdown, o ramo do pano antes de pecaEm).
        /// </summary>
        public ClothPress Press(double2 world, double2 screen)
        {
            if (Stage == BenchStage.Prepare || ClothOn)
            {
                var dirty = DirtyAt(world);
                var inTray = InTray(screen);
                if (Stage == BenchStage.Prepare && Quick)
                {
                    if (ClickGestures && inTray)
                    {
                        _cloth.StartQuickClean();
                        return ClothPress.Cloth;
                    }
                    if (inTray || dirty != null)
                    {
                        _quickStroke = true;
                        _from = world;
                        _x0 = _x1 = screen.x;
                        return ClothPress.Cloth;
                    }
                }
                else if (dirty != null && ClickGestures)
                {
                    _cloth.StartClickClean(dirty);
                    return ClothPress.Cloth;
                }
                else if (dirty != null || ClothOn || Stage == BenchStage.Prepare && inTray)
                {
                    _cloth.BeginStroke(world);
                    return ClothPress.Cloth;
                }
                if (ClothOn && Stage == BenchStage.Assemble) return ClothPress.Cloth;
            }

            if (Stage == BenchStage.Prepare)
            {
                var piece = _table.PieceAt(world);
                if (piece != null && piece.InCleaningTray)
                {
                    CleanHint?.Invoke(piece);
                    return ClothPress.Hint;
                }
            }
            return ClothPress.None;
        }

        /// <summary>
        /// O ponteiro andou: leva o traço do pano, ou a varrida rápida, que limpa tudo ao cobrir 70% da largura da
        /// bandeja. Devolve true se o pano usou o movimento (HTML: ha com K).
        /// </summary>
        public bool Move(double2 world, double2 screen)
        {
            if (_quickStroke)
            {
                _x0 = math.min(_x0, screen.x);
                _x1 = math.max(_x1, screen.x);
                _cloth.Rub(world, _from);
                if (_x1 - _x0 >= Tray.z * QuickSweepWidth)
                {
                    _quickStroke = false;
                    _cloth.StartQuickClean();
                    return true;
                }
                _from = world;
                return true;
            }
            if (!_cloth.Stroking) return false;
            _cloth.MoveStroke(world);
            return true;
        }

        /// <summary>Soltou o botão: termina o traço (HTML: A6, ia(K.tocadas), K = null). Devolve true se havia traço.</summary>
        public bool Release()
        {
            var had = Stroking;
            EndStroke();
            return had;
        }

        /// <summary>
        /// Avança <paramref name="dt"/> s, na ordem do laço da bancada: a escala das peças, o pano e, no preparar, a
        /// espera do montar sozinho (HTML: Vs, v.atualizar, o laço das sujas, _2, K.t e Q2.auto).
        /// </summary>
        public void Update(double dt, TableCamera camera)
        {
            _table.AdvanceScales(dt);
            _cloth.Update(dt);
            if (Stage != BenchStage.Prepare || AutoAssembleIn == null) return;
            AutoAssembleIn -= dt;
            if (AutoAssembleIn <= 0) Assemble(camera);
        }

        private static bool InTray(double2 s) =>
            s.x >= Tray.x && s.x <= Tray.x + Tray.z && s.y >= Tray.y && s.y <= Tray.y + Tray.w;

        private void EndStroke()
        {
            _quickStroke = false;
            _cloth.EndStroke();
        }

        // HTML: E5, depois de limpar: no preparar, a peça da bandeja vai para a próxima vaga das limpas, no tamanho
        // normal; sem suja, o pano desliga e o montar vem sozinho (v6).
        private void OnCleaned(TablePiece piece)
        {
            if (Stage == BenchStage.Prepare && piece.InCleaningTray)
            {
                var a = _slots++;
                var w = CleanArea.z / 2;
                _table.Slide(piece, new double2(CleanArea.x + w * (a % 2 + .5), CleanArea.y + SlotFirstRow +
                    SlotRowStep * (a / 2)), SlotMoveDuration, SlotMoveDelay);
                piece.ScaleTarget = 1;
            }
            if (AnyDirty) return;
            ClothOn = false;
            if (Stage == BenchStage.Prepare) AutoAssembleIn = AutoAssembleDelay;
        }
    }
}
