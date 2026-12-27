using System;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D07 · o polimento na mesa, depois da solda: o pano no pó de giz pelo ponteiro (segurar e passar), ou a passada
    /// rápida da casa (1,7 s em 7 linhas de ida e volta), até tirar 90% do pó; o botão de pular; a dica, que some
    /// depois de 35%; o selo do fim à mão; e a saída do pó em ,35 s (sai aos ,38 s, ou na hora com o movimento
    /// reduzido). HTML: ftq_polir (escovar, pointerdown, pointermove, pointerup, passo, fim) e ftq_temPolir. Os sons
    /// (A05, A13, A24), a poeira e o desenho do pó ficam na apresentação, pelos eventos.
    /// </summary>
    public sealed class TablePolish
    {
        /// <summary>A duração da passada rápida (HTML: dur = 1700 ms).</summary>
        public const double QuickDuration = 1.7;

        /// <summary>As linhas da passada rápida (HTML: lin = 7).</summary>
        public const int QuickRows = 7;

        /// <summary>O progresso que termina o polimento (HTML: r.prog ≥ ,9).</summary>
        public const double FinishAt = .9;

        /// <summary>O progresso a partir do qual a dica some (HTML: r.prog &gt; ,35).</summary>
        public const double HintHideAfter = .35;

        /// <summary>O esmaecer do pó no fim (HTML: transition opacity .35s ease).</summary>
        public const double FadeTime = .35;

        /// <summary>Quando o pó sai e a mesa segue (HTML: setTimeout(ok, 380)).</summary>
        public const double CloseTime = .38;

        private readonly bool _reducedMotion;
        private double2? _last;
        private bool _held;
        private bool _hintGone;
        private double _time;
        private double? _endTime;
        private bool _closed;

        /// <summary>Baixo consumo: o pano não levanta poeira (HTML: R.baixoConsumo).</summary>
        public bool LowPower { get; set; }

        public TablePolish(PolishDust dust, PolishMode mode, bool reducedMotion, bool lowPower)
        {
            Dust = dust;
            Mode = mode;
            _reducedMotion = reducedMotion;
            LowPower = lowPower;
            // HTML: no rápido o laço de som já começa ligado, e o pointermove também escova até soltar.
            _held = mode == PolishMode.Quick;
        }

        /// <summary>O pó de giz do vitral.</summary>
        public PolishDust Dust { get; }

        /// <summary>O modo do polimento (HTML: oficio.polimento).</summary>
        public PolishMode Mode { get; }

        /// <summary>O pano está seguro (HTML: loop).</summary>
        public bool Held => _held;

        /// <summary>O polimento acabou (HTML: acabou).</summary>
        public bool Finished { get; private set; }

        /// <summary>O vitral foi polido: acabou sem pular (HTML: ftq_f4().polido = 1).</summary>
        public bool Polished { get; private set; }

        /// <summary>O selo do fim (HTML: gwSelo, só à mão).</summary>
        public PolishSeal Seal { get; private set; }

        /// <summary>O botão "Pular polimento" na tela: do começo ao fim (HTML: pular, removido no fim).</summary>
        public bool SkipVisible => !Finished;

        /// <summary>Movimento reduzido: o pó sai na hora e o selo fica menos tempo (HTML: R.movReduzido).</summary>
        public bool ReducedMotion => _reducedMotion;

        /// <summary>A dica "segure o botão e passe o pano" está na tela (HTML: .ftq-polir-dica, sem .some).</summary>
        public bool HintVisible => Mode == PolishMode.Gesture && !_hintGone && !Finished;

        /// <summary>O esmaecer do pó, de 0 a 1, depois do fim (HTML: opacity de 1 a 0 em ,35 s, ease).</summary>
        public double FadeProgress => _endTime is { } end && !_reducedMotion ? math.min(1, (_time - end) / FadeTime) : 0;

        /// <summary>Uma passada do pano: a apresentação apaga as estampas e toca a poeira.</summary>
        public event Action<PolishStroke> Brushed;

        /// <summary>O fim, com o selo e se pulou: a apresentação toca o A24 (ou o A13 ao pular) e mostra o selo.</summary>
        public event Action<PolishSeal, bool> Ended;

        /// <summary>O pó saiu da mesa: segue para depois do polimento (HTML: ok, seguir).</summary>
        public event Action Closed;

        /// <summary>Se há polimento: fora do só montar e sem a opção de pular (HTML: ftq_temPolir).</summary>
        public static bool Applies(PolishMode mode, bool assembleOnly) => !assembleOnly && mode != PolishMode.Skip;

        /// <summary>
        /// O ponto da passada rápida em k (0 a 1), em px do tabuleiro: 7 linhas, cada uma no meio da sua faixa, de ida
        /// nas pares e de volta nas ímpares. HTML: passo.
        /// </summary>
        public static double2 QuickPoint(double k, double width, double height)
        {
            var yk = k * QuickRows;
            var row = math.floor(yk);
            var fx = yk % 1;
            return new double2((row % 2 != 0 ? 1 - fx : fx) * width, (row + .5) / QuickRows * height);
        }

        /// <summary>Aperta o pano no ponto (px do tabuleiro). HTML: pointerdown.</summary>
        public void Press(double2 point)
        {
            if (_closed) return;
            _last = null;
            _held = true;
            Brush(point);
        }

        /// <summary>Move o pano; só escova seguro. HTML: pointermove.</summary>
        public void Move(double2 point)
        {
            if (_held && !_closed) Brush(point);
        }

        /// <summary>Solta o pano. HTML: pointerup, pointercancel, lostpointercapture (solta).</summary>
        public void Release()
        {
            _held = false;
            _last = null;
        }

        /// <summary>O botão "Pular polimento" (HTML: fim(true)).</summary>
        public void Skip() => Finish(true);

        /// <summary>
        /// Avança o tempo: a passada rápida e a saída do pó (HTML: requestAnimationFrame do passo e o setTimeout de
        /// 380 ms).
        /// </summary>
        public void Update(double dt)
        {
            if (_closed) return;
            _time += dt;
            if (!Finished && Mode == PolishMode.Quick)
            {
                var k = _time / QuickDuration;
                if (k >= 1) Finish(false);
                else Escovar(QuickPoint(k, Dust.Width, Dust.Height));
            }
            if (_endTime is { } end && _time - end >= CloseTime) Close();
        }

        private void Brush(double2 point)
        {
            if (!Finished) Escovar(point);
        }

        // HTML: escovar(x, y); o primeiro ponto depois do aperto escova só ele.
        private void Escovar(double2 point)
        {
            var stroke = Dust.Brush(_last ?? point, point, LowPower);
            _last = point;
            if (stroke.Progress > HintHideAfter) _hintGone = true;
            Brushed?.Invoke(stroke);
            if (!Finished && stroke.Progress >= FinishAt) Finish(false);
        }

        private void Finish(bool skipped)
        {
            if (Finished) return;
            Finished = true;
            Release();
            Polished = !skipped;
            Seal = skipped || Mode != PolishMode.Gesture ? PolishSeal.None
                : Dust.CornersClean ? PolishSeal.Corners : PolishSeal.Clean;
            Ended?.Invoke(Seal, skipped);
            _endTime = _time;
            if (_reducedMotion) Close();
        }

        private void Close()
        {
            if (_closed) return;
            _closed = true;
            Closed?.Invoke();
        }
    }
}
