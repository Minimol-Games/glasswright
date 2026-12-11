using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cutting
{
    /// <summary>
    /// D02 · a mesa de corte (HTML: gw10_mesaCorte), aberta na bancada na primeira vez que uma encomenda de desenho da
    /// v10 vai para o corte de chumbo. Cor por cor: escolher a folha na estante, riscar os moldes com o cortador de roda
    /// (1 a 3 canetas, até 2,6 s) e destacar as peças, que caem no monte da cor. "A casa corta" corta o resto com as
    /// folhas como estão. No fim, as folhas escolhidas vão para a encomenda (HTML: E.folhas, E.cortado).
    /// </summary>
    public sealed class CuttingTable
    {
        /// <summary>O passo máximo do relógio, em segundos (HTML: dt = min(,05, …)).</summary>
        public const double MaxStep = .05;

        /// <summary>Quanto a mesa leva para aparecer (HTML: aberto, ,35 s; ,01 s no movimento reduzido).</summary>
        public const double OpenTime = .35, OpenTimeReduced = .01;

        /// <summary>Quanto a mesa leva para sumir depois de levar as peças (HTML: saida, ,45 s; ,05 s reduzido).</summary>
        public const double CloseTime = .45, CloseTimeReduced = .05;

        /// <summary>Quanto o riscado espera antes de destacar (HTML: ,15 s; ,05 s reduzido).</summary>
        public const double ScoredPause = .15, ScoredPauseReduced = .05;

        /// <summary>Quanto cada peça leva para cair no monte (HTML: dur ,6 s; ,2 s reduzido).</summary>
        public const double FallTime = .6, FallTimeReduced = .2;

        /// <summary>O risco no movimento reduzido (HTML: ,4 s).</summary>
        public const double ScoreTimeReduced = .4;

        /// <summary>Quanto o monte espera depois da última peça cair (HTML: st.t &gt; ,1).</summary>
        public const double PileWait = .1;

        private readonly bool _reducedMotion;
        private readonly Dictionary<ColorFamily, SheetLayout> _layouts;
        private readonly Dictionary<ColorFamily, int> _chosen;
        private readonly HashSet<ColorFamily> _done = new HashSet<ColorFamily>();
        private readonly Dictionary<ColorFamily, int> _piles = new Dictionary<ColorFamily, int>();
        private readonly List<double> _falls = new List<double>();
        private double _time;

        /// <param name="patterns">Os moldes das peças de vidro soltas, sem as fixas e as sujas (HTML: pec).</param>
        /// <param name="chosen">As folhas já escolhidas na encomenda (HTML: E.folhas), ou null.</param>
        /// <param name="fromClient">Quantos vidros vieram do cliente, as peças sujas (HTML: daCasa).</param>
        public CuttingTable(IEnumerable<CutPattern> patterns, IReadOnlyDictionary<ColorFamily, int> chosen,
            bool reducedMotion, int fromClient = 0)
        {
            _reducedMotion = reducedMotion;
            FromClient = fromClient;
            var list = patterns.ToList();
            Families = SheetOptions.FamilyOrder.Where(f => list.Any(p => p.Family == f)).ToArray();
            _layouts = Families.ToDictionary(f => f, f => SheetLayout.Arrange(list.Where(p => p.Family == f)));
            _chosen = chosen != null ? new Dictionary<ColorFamily, int>(chosen) : new Dictionary<ColorFamily, int>();
        }

        /// <summary>As cores com peças, na ordem da mesa (HTML: fams).</summary>
        public IReadOnlyList<ColorFamily> Families { get; }

        /// <summary>Quantos vidros vieram do cliente (HTML: daCasa).</summary>
        public int FromClient { get; }

        /// <summary>O índice da cor da vez em <see cref="Families"/> (HTML: st.i).</summary>
        public int Current { get; private set; }

        /// <summary>A cor da vez (HTML: fam()).</summary>
        public ColorFamily Family => Families[Current];

        public CuttingPhase Phase { get; private set; }

        /// <summary>A mesa aparecendo, de 0 a 1 (HTML: st.aberto).</summary>
        public double Opening { get; private set; }

        /// <summary>
        /// A mesa sumindo depois de levar as peças, de 0 a 1, ou null antes (HTML: 1 − alfa, saida / ,45).
        /// </summary>
        public double? Closing => _closeTime is { } t ? math.min(1, t / CloseTime) : (double?)null;

        private double? _closeTime;

        /// <summary>A mesa terminou de sumir: a bancada fecha a tela (HTML: fechar).</summary>
        public bool Closed { get; private set; }

        /// <summary>As folhas foram levadas para a encomenda (HTML: st.fim).</summary>
        public bool Finished { get; private set; }

        /// <summary>Quantas canetas riscam a folha da vez: 1, 2 com mais de 5 moldes, 3 com mais de 10 (HTML: np).</summary>
        public int Pens => Pen(Layout(Family).Count);

        /// <summary>Quanto o risco dura, em segundos (HTML: st.risco.dur).</summary>
        public double ScoreDuration { get; private set; }

        /// <summary>Quanto do risco foi feito, de 0 a 1 (HTML: u0).</summary>
        public double ScoreProgress =>
            Phase == CuttingPhase.Scoring ? math.min(1, _scoreTime / ScoreDuration) : Phase == CuttingPhase.Scored ? 1 : 0;

        private double _scoreTime;

        /// <summary>
        /// O relógio de cada molde da folha da vez caindo, em segundos (HTML: st.queda[j].t): negativo ainda espera; de
        /// 0 a <see cref="FallDuration"/> cai; vazio fora do destacar.
        /// </summary>
        public IReadOnlyList<double> Falls => _falls;

        /// <summary>Quanto cada molde leva para cair (HTML: q.dur).</summary>
        public double FallDuration => _reducedMotion ? FallTimeReduced : FallTime;

        /// <summary>Os moldes de uma cor na folha.</summary>
        public SheetLayout Layout(ColorFamily family) => _layouts[family];

        /// <summary>A folha escolhida para a cor, 0 (catedral) se nenhuma (HTML: st.esc[fm] || 0).</summary>
        public int Chosen(ColorFamily family) => _chosen.TryGetValue(family, out var o) ? o : 0;

        /// <summary>A cor já foi cortada (HTML: st.feito).</summary>
        public bool IsDone(ColorFamily family) => _done.Contains(family);

        /// <summary>Quantas peças o monte da cor tem (HTML: st.montes).</summary>
        public int Pile(ColorFamily family) => _piles.TryGetValue(family, out var n) ? n : 0;

        /// <summary>A caneta que risca o molde <paramref name="spot"/> da folha da vez (HTML: canetas[j % np]).</summary>
        public int PenOf(int spot) => spot % Pens;

        /// <summary>Dá para escolher a folha e riscar a cor da vez (HTML: fase escolher e a cor não cortada).</summary>
        public bool CanChoose => Phase == CuttingPhase.Choose && !IsDone(Family);

        /// <summary>"A casa corta" está ativo (HTML: fase ≠ pronto e não st.fim).</summary>
        public bool CanHouseCut => Phase != CuttingPhase.Done && !Finished;

        /// <summary>As folhas da encomenda depois de levar: a de cada cor da mesa (HTML: fol).</summary>
        public IReadOnlyDictionary<ColorFamily, int> Sheets => Families.ToDictionary(f => f, Chosen);

        /// <summary>Escolhe a cor da vez entre as não cortadas (HTML: clique na cor).</summary>
        public void Select(int family)
        {
            if (Phase != CuttingPhase.Choose || family < 0 || family >= Families.Count || IsDone(Families[family]))
                return;
            Current = family;
        }

        /// <summary>Anda para a próxima (ou a anterior) cor não cortada (HTML: setas para cima e para baixo).</summary>
        public void Step(int direction)
        {
            if (Phase != CuttingPhase.Choose) return;
            var j = Current;
            for (var n = 0; n < Families.Count; n++)
            {
                j = (j + direction + Families.Count) % Families.Count;
                if (!IsDone(Families[j])) break;
            }
            Current = j;
        }

        /// <summary>Escolhe a folha da cor da vez (HTML: escolher, teclas 1, 2, 3).</summary>
        public void Choose(int option)
        {
            if (!CanChoose || option < 0 || option >= SheetOptions.All.Count) return;
            _chosen[Family] = option;
        }

        /// <summary>A folha seguinte (ou a anterior) da estante (HTML: setas para os lados).</summary>
        public void Cycle(int direction) => Choose((Chosen(Family) + (direction > 0 ? 1 : 2)) % 3);

        /// <summary>
        /// Risca os moldes da cor da vez (HTML: riscar): até 2,6 s, ,8 + ,12 s por molde de cada caneta; ,4 s no
        /// movimento reduzido.
        /// </summary>
        public void Score()
        {
            if (!CanChoose) return;
            var n = Layout(Family).Count;
            ScoreDuration = _reducedMotion ? ScoreTimeReduced : math.min(2.6, .8 + .12 * math.ceil(n / (double)Pen(n)));
            _scoreTime = 0;
            Phase = CuttingPhase.Scoring;
        }

        /// <summary>O botão principal: riscar, ou levar para a bancada no fim (HTML: Enter e Espaço).</summary>
        public void Confirm()
        {
            if (Phase == CuttingPhase.Done) Finish();
            else Score();
        }

        /// <summary>A casa corta as cores que faltam com as folhas como estão, e leva (HTML: casaCorta).</summary>
        public void HouseCut()
        {
            if (!CanHouseCut) return;
            foreach (var f in Families)
            {
                if (IsDone(f)) continue;
                _chosen[f] = Chosen(f);
                _done.Add(f);
                _piles[f] = Layout(f).Total;
            }
            Phase = CuttingPhase.Done;
            Finish();
        }

        /// <summary>Leva as peças para a bancada: as folhas vão para a encomenda e a mesa some (HTML: concluir).</summary>
        public void Finish()
        {
            if (Finished) return;
            Finished = true;
            _closeTime = 0;
        }

        /// <summary>Anda o relógio da mesa (HTML: loop).</summary>
        public void Update(double dt)
        {
            if (Closed) return;
            dt = math.min(MaxStep, dt);
            _time += dt;
            Opening = math.min(1, Opening + dt / (_reducedMotion ? OpenTimeReduced : OpenTime));
            switch (Phase)
            {
                case CuttingPhase.Scoring:
                    _scoreTime += dt;
                    if (_scoreTime >= ScoreDuration)
                    {
                        Phase = CuttingPhase.Scored;
                        _time = 0;
                    }
                    break;
                case CuttingPhase.Scored when _time > (_reducedMotion ? ScoredPauseReduced : ScoredPause):
                    Break();
                    break;
                case CuttingPhase.Breaking:
                    var all = true;
                    for (var i = 0; i < _falls.Count; i++)
                    {
                        _falls[i] += dt;
                        if (_falls[i] < FallDuration) all = false;
                    }
                    if (all && _time > PileWait) Next();
                    break;
            }
            if (_closeTime is { } c)
            {
                _closeTime = c + dt;
                if (_closeTime > (_reducedMotion ? CloseTimeReduced : CloseTime)) Closed = true;
            }
        }

        /// <summary>
        /// Onde o molde que cai está, com <paramref name="u"/> de 0 a 1: em ease-in até o monte, num arco para cima e
        /// para a esquerda, encolhendo até 45% (HTML: as peças caindo nos montes). Devolve o centro e a escala.
        /// </summary>
        public static (double2 Center, double Scale) FallPoint(double u, double2 from, double2 pile)
        {
            double ee = u * u, arc = math.sin(u * math.PI_DBL);
            var p = from + (pile - from) * ee + new double2(-30 * arc, -40 * arc);
            return (p, 1 - .55 * ee);
        }

        /// <summary>O centro do monte da cor <paramref name="family"/> entre <paramref name="count"/> (HTML: mx, my).</summary>
        public static double2 PileCenter(int family, int count) => new double2(520 + family * (960.0 / count) + 60, 930);

        private static int Pen(int n) => n > 10 ? 3 : n > 5 ? 2 : 1;

        // HTML: destacar.
        private void Break()
        {
            var n = Layout(Family).Count;
            var step = math.min(.05, 1.1 / math.max(1, n));
            _falls.Clear();
            for (var j = 0; j < n; j++) _falls.Add(-(_reducedMotion ? 0 : j * step));
            Phase = CuttingPhase.Breaking;
            _time = 0;
        }

        // HTML: proxima.
        private void Next()
        {
            _done.Add(Family);
            _piles[Family] = Layout(Family).Total;
            _falls.Clear();
            var j = Families.ToList().FindIndex(f => !IsDone(f));
            if (j >= 0)
            {
                Current = j;
                Phase = CuttingPhase.Choose;
            }
            else
            {
                Phase = CuttingPhase.Done;
            }
        }
    }
}
