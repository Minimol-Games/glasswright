using System.Collections.Generic;
using Glasswright.Core.Flow;
using Glasswright.Core.State;
using Glasswright.Core.Windows;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C09 · a medição da janela do cliente: para cada cota, prender o instrumento, puxar e soltar para ler. A ficha
    /// guarda sempre a medida real; a mão só decide o grau. HTML: ln("medicao").
    /// </summary>
    public sealed class MeasureSession
    {
        // HTML: jn(t, 0, 1.08), o curso do gesto livre.
        private const double MaxPosition = 1.08;

        private readonly GameState _state;
        private readonly Dictionary<string, MeasureGrade> _grades = new Dictionary<string, MeasureGrade>();
        private readonly double _compassMin, _compassSpan;
        private int _tries;

        public MeasureSession(GameState state, WindowShape shape)
        {
            _state = state;
            Dimensions = WindowDimensions.Of(shape);
            // HTML: rmin = 0,35·rW, rmax = 1,25·rW.
            var width = Dimensions[0].Real;
            _compassMin = 0.35 * width;
            _compassSpan = 1.25 * width - _compassMin;
        }

        public IReadOnlyList<WindowDimension> Dimensions { get; }

        /// <summary>A cota da vez (HTML: n.step).</summary>
        public int Step { get; private set; }

        /// <summary>Todas as cotas medidas: falta guardar a ficha.</summary>
        public bool Done => Step >= Dimensions.Count;

        /// <summary>A cota da vez, ou a última quando acabou (HTML: n.GWdim).</summary>
        public WindowDimension Current => Dimensions[math.min(Step, Dimensions.Count - 1)];

        /// <summary>A ponta está presa: já dá para puxar (HTML: n.GWpreso).</summary>
        public bool Attached { get; private set; }

        /// <summary>Quanto o instrumento correu: 1 é a medida certa na fita e na régua (HTML: n.GWk).</summary>
        public double Position { get; private set; }

        /// <summary>O valor na lupa, em cm (HTML: n.GWlido).</summary>
        public double Reading { get; private set; }

        /// <summary>A fita está torta (HTML: n.GWtorta).</summary>
        public bool Bent { get; private set; }

        /// <summary>As leituras já feitas da cota da vez (HTML: n.tries[d]).</summary>
        public int Tries => _tries;

        /// <summary>Onde a mão soltou longe demais na cota da vez, em cm (HTML: n.GWrisco[d].lido).</summary>
        public double? LastMiss { get; private set; }

        /// <summary>A marca encosta na aresta, ou o giz deita na pedra (HTML: tocou, coin).</summary>
        public bool Touching => !Bent && math.abs(Reading - Current.Real) <= ExactTolerance(Current);

        /// <summary>A posição em que a leitura é a medida certa (HTML: kReal).</summary>
        public double TargetPosition => PositionOf(Current.Real);

        /// <summary>
        /// Segundos segurando a tecla para correr de 0 a 1: 45 cm/s, ou 25 cm/s no compasso (HTML: prog.hold).
        /// </summary>
        public double HoldSeconds => IsCompass ? _compassSpan / 25 : Current.Real / 45.0;

        // HTML: unid(d), os cm de um curso inteiro.
        private double Unit => IsCompass ? _compassSpan : Current.Real;

        private bool IsCompass => Current.Tool == MeasuringTool.BeamCompass;

        /// <summary>A leitura em cm numa posição (HTML: lidoDe).</summary>
        public double ReadingAt(double position) =>
            IsCompass ? _compassMin + position * _compassSpan : position * Current.Real;

        /// <summary>A posição que dá uma leitura em cm.</summary>
        public double PositionOf(double centimeters) =>
            IsCompass ? (centimeters - _compassMin) / _compassSpan : centimeters / Current.Real;

        /// <summary>Prende a ponta da fita, o pé da régua ou a ponta seca (HTML: prender).</summary>
        public void Attach()
        {
            if (!Done) Attached = true;
        }

        /// <summary>Leva o instrumento a uma posição; a fita torta lê a mais, por 1/cos (HTML: prog.set).</summary>
        public void Pull(double position, double tilt = 0)
        {
            if (!Attached || Done) return;
            Position = math.clamp(position, 0, MaxPosition);
            Bent = tilt != 0 && Current.Tool == MeasuringTool.Tape;
            Reading = ReadingAt(Position) / (Bent ? math.cos(tilt) : 1);
        }

        /// <summary>As setas ajustam 1 mm (HTML: n.key, D0(k + dir·0,1/unid)).</summary>
        public void Nudge(int direction) => Pull(Position + direction * 0.1 / Unit);

        /// <summary>
        /// A inclinação da fita, em radianos, quando a mão sai da linha mais de 18 px (HTML: n.GWnivel).
        /// </summary>
        /// <param name="offsetPx">Desvio perpendicular à linha, a partir de onde se prendeu.</param>
        /// <param name="linePx">Comprimento da linha da cota na tela.</param>
        /// <param name="position">Posição do instrumento.</param>
        public double TiltFor(double offsetPx, double linePx, double position)
        {
            if (Current.Tool != MeasuringTool.Tape) return 0;
            var excess = math.abs(offsetPx) - 18;
            if (excess <= 0) return 0;
            return -math.sign(offsetPx) * math.atan(excess / (0.4 * math.max(150, linePx * math.min(1, position))));
        }

        /// <summary>
        /// Quanto do movimento da mão passa para o instrumento: devagar nos últimos 6 cm, e um ímã nos últimos 8 mm que
        /// cresce a cada tentativa (HTML: prog.gain).
        /// </summary>
        /// <param name="position">Posição do instrumento.</param>
        /// <param name="holdingKey">Puxando pela tecla ou botão, não pela mão.</param>
        /// <param name="fine">Modo fino (Shift ou botão direito), só para a mão.</param>
        public double Gain(double position, bool holdingKey, bool fine)
        {
            var g = 1.0;
            if (IsCompass) g = 0.6;
            else
            {
                var rest = math.abs(Current.Real * (1 - position));
                if (rest < 6) g = holdingKey ? 5 / 45.0 : 0.27;
                if (rest < 0.8) g *= _tries == 0 ? 0.6 : _tries == 1 ? 0.3 : 0.15;
            }
            return (fine && !holdingKey ? 0.25 : 1) * g;
        }

        /// <summary>Solta o instrumento: uma dica, ou a leitura da cota (HTML: GWrel e GWres).</summary>
        /// <param name="heldMilliseconds">Quanto tempo segurou.</param>
        /// <param name="adjusted">Ajustou com as setas enquanto segurava.</param>
        public MeasureResult Release(double heldMilliseconds, bool adjusted)
        {
            if (!Attached || Done) return new MeasureResult(MeasureOutcome.HoldAndPull);
            if ((heldMilliseconds < 260 && !adjusted) || Position < 0.03)
                return new MeasureResult(MeasureOutcome.HoldAndPull);
            if (!IsCompass && Position < 0.5) return new MeasureResult(MeasureOutcome.PullFurther);

            var d = Current;
            var reading = Reading;
            _tries++;
            var grade = GradeOf(d, math.abs(reading - d.Real), _tries);
            if (grade == MeasureGrade.Far)
            {
                LastMiss = reading;
                // O instrumento continua preso e recua um pouco: 10 cm, ou 3 cm no compasso.
                Pull(Position - (IsCompass ? 3 : 10) / Unit);
            }
            else
            {
                _grades[KeyOf(d.Kind)] = grade;
                NextStep();
            }
            return new MeasureResult(MeasureOutcome.Read, reading, grade, reading < d.Real);
        }

        /// <summary>"A casa faz": todas as cotas anotadas, sem grau (HTML: n.tA).</summary>
        public void MeasureAll()
        {
            _grades.Clear();
            while (!Done) NextStep();
        }

        /// <summary>
        /// Guarda a ficha. Devolve false enquanto falta cota; <paramref name="craftNote"/> diz se é a hora do bilhete da
        /// Ada sobre "A casa faz" (HTML: "Guardar a ficha", NV.rep("med")).
        /// </summary>
        public bool Finish(out bool craftNote)
        {
            craftNote = false;
            if (!Done || !ProductionFlow.Measure(_state)) return false;
            _state.MeasureGrades.Clear();
            foreach (var g in _grades) _state.MeasureGrades[g.Key] = g.Value;
            craftNote = CraftFlow.Repeat(_state, CraftStage.Measure);
            return true;
        }

        /// <summary>O grau de uma cota já lida; nulo sem medir, ou medida pela casa (HTML: n.GWg[k]).</summary>
        public MeasureGrade? GradeFor(DimensionKind kind) =>
            _grades.TryGetValue(KeyOf(kind), out var grade) ? grade : (MeasureGrade?)null;

        /// <summary>A chave da cota no estado (HTML: k).</summary>
        public static string KeyOf(DimensionKind kind) => kind switch
        {
            DimensionKind.Width => "w",
            DimensionKind.Height => "h",
            DimensionKind.Spring => "n",
            DimensionKind.Rise => "f",
            _ => "r",
        };

        private void NextStep()
        {
            Step++;
            _tries = 0;
            LastMiss = null;
            Attached = false;
            Bent = false;
            // Depois da última, o instrumento fica na medida certa até guardar a ficha (HTML: last ? … : n.place()).
            Position = Done ? TargetPosition : 0;
            Reading = ReadingAt(Position);
        }

        private static MeasureGrade GradeOf(WindowDimension d, double error, int tries)
        {
            var compass = d.Tool == MeasuringTool.BeamCompass;
            if (error <= ExactTolerance(d)) return MeasureGrade.Exact;
            if (error <= (compass ? 2 : math.max(d.Real * 0.01, 0.6))) return MeasureGrade.Good;
            var fair = tries >= 6 || (tries >= 3 && error <= (compass ? 4 : d.Real * 0.03));
            return fair ? MeasureGrade.Fair : MeasureGrade.Far;
        }

        // HTML: tolJ.
        private static double ExactTolerance(WindowDimension d) =>
            d.Tool == MeasuringTool.BeamCompass ? 1 : math.max(d.Real * 0.005, 0.3);
    }
}
