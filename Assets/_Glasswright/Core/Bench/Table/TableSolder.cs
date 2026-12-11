using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D06 · a solda na mesa: o jogador segura o ferro numa junta-chave e solta na faixa dourada do medidor; a gota
    /// limpa ou boa fecha a junta, a pouca solda e a escorrida contam um erro e deixam sujeira. Fechadas todas as
    /// chaves, o resto fecha em cascata, a luz corre a rede e a solda acaba. Também a solda por clique
    /// (acesso.gestos_clique) e a automática (oficio.solda "automatica"). HTML: bancada V7 com o GWSoldaInstall (baixo,
    /// mover, cima, _gwSolta, _gwSenta, _gwFechaSe, atualizar, _terminar).
    /// </summary>
    public sealed class TableSolder
    {
        /// <summary>
        /// Onde o ferro descansa, à direita do tabuleiro (HTML: posBase = [J.x + J.w + 78, J.y + J.h − 150]).
        /// </summary>
        public static readonly double2 IronHome = TableLayout.Board.xy + TableLayout.Board.zw + new double2(78, -150);

        /// <summary>
        /// Quanto a mesa completa espera antes de passar a soldar: o momento de janela (HTML: o passo do montar com
        /// completo, m2 &gt; (__gw103jan ? 3,4 : 2,1), e o gw103_janela solta o __gw103jan aos 3,3 s).
        /// </summary>
        public const double StartDelay = 3.3;

        /// <summary>
        /// Segundos que o bilhete final do tutorial fica na mesa antes de sair (HTML: _gwTutSet, setTimeout de 4,2 s e o
        /// .sai de ,5 s).
        /// </summary>
        public const double TutorialNoteStay = 4.2, TutorialNoteFade = .5;

        // HTML: _gwPerto, raio de 30 px em volta da junta.
        private const double PickRadius = 30;

        // HTML: baixo, o aviso "o ferro vai nas junções marcadas" no máximo a cada 1,2 s.
        private const double HintInterval = 1.2;

        // HTML: _gwSolta, abaixo de ,1 da volta é um toque, não uma soltura.
        private const double TouchFraction = .1;

        // HTML: atualizar, soltura sozinha ao completar a volta (fr = 1,01).
        private const double FullTurnFraction = 1.01;

        // HTML: atualizar "auto", uma junta a cada ,5 s.
        private const double AutoStep = .5;

        // HTML: atualizar, a cascata espalha o resto por ,8 s (,25 sem resto) e espera mais ,3 s.
        private const double CascadeSpread = .8, CascadeEmpty = .25, CascadeHold = .3;

        // HTML: atualizar, a luz corre em 1,5 s; a gota esfria em ,6 s (A35).
        private const double LightDuration = 1.5, CoolTime = .6;

        // HTML: atualizar, o ferro segue o alvo com 1 − e^(−dt·40), e o resto com 26.
        private const double IronFollowTarget = 40, IronFollow = 26;

        // HTML: atualizar, a gota que falhou cai por ,4 s.
        private const double FailureLife = .4;

        // HTML: atualizar, os chips somem com 1,9 s; _gwChip, o novo tira o que está a até 4 px.
        private const double ChipLife = 1.9, ChipSpacing = 4;

        // HTML: _terminar, a solda limpa pede 70% das gotas limpas.
        private const double CleanSealShare = .7;

        private readonly bool _automatic;
        private readonly bool _click;
        private readonly bool _tutorial;
        private readonly GestureTime _gestureTime;
        private bool _tutorialDone;
        private double _autoTime;
        private double _lastHint = -9;
        private readonly List<SolderFailure> _failures = new List<SolderFailure>();
        private readonly List<SolderChip> _chips = new List<SolderChip>();

        /// <param name="automatic">Solda automática: a mesa fecha as juntas sozinha (HTML: oficio.solda).</param>
        /// <param name="clickGestures">Gestos por clique: um clique fecha a junta (HTML: acesso.gestos_clique).</param>
        /// <param name="tutorial">A primeira solda feita à mão, com o tutorial da Ada (HTML: !flags.gwSoldaTut).</param>
        public TableSolder(SolderPlan plan, bool automatic, bool clickGestures, bool tutorial, GestureTime gestureTime)
        {
            Plan = plan;
            _automatic = automatic;
            _click = clickGestures;
            _tutorial = tutorial;
            _gestureTime = gestureTime;
            State = automatic ? SolderState.Auto : SolderState.Waiting;
            Iron = IronHome;
        }

        public SolderPlan Plan { get; }

        /// <summary>A solda automática (HTML: modo "automatica").</summary>
        public bool Automatic => _automatic;

        /// <summary>Os gestos por clique (HTML: clique).</summary>
        public bool ClickGestures => _click;

        /// <summary>As gotas que falharam e ainda caem (HTML: falhas).</summary>
        public IReadOnlyList<SolderFailure> Failures => _failures;

        /// <summary>Os chips das notas e dos avisos, na ordem em que nasceram (HTML: chips).</summary>
        public IReadOnlyList<SolderChip> Chips => _chips;

        public SolderState State { get; private set; }

        /// <summary>Segundos desde o começo da solda (HTML: t).</summary>
        public double Time { get; private set; }

        /// <summary>Gotas assentadas em seguida sem falha; volta a 0 numa falha (HTML: seq, que escolhe a nota).</summary>
        public int Sequence { get; private set; }

        /// <summary>A junta em que o ferro está seguro, ou null (HTML: seg.j).</summary>
        public SolderJoint Held { get; private set; }

        /// <summary>Segundos com o ferro seguro na junta (HTML: seg.t).</summary>
        public double HeldTime { get; private set; }

        /// <summary>A junta aberta sob o ponteiro, ou null (HTML: hover).</summary>
        public SolderJoint Hover { get; private set; }

        /// <summary>A junta para onde o ferro vai, ou null (HTML: alvo).</summary>
        public SolderJoint Target { get; private set; }

        /// <summary>O último ponto do ponteiro na mesa, ou null (HTML: ptr).</summary>
        public double2? Pointer { get; private set; }

        /// <summary>A junta escolhida pelas setas; o ponteiro que anda a tira (HTML: foco).</summary>
        public SolderJoint Focus { get; private set; }

        /// <summary>O ferro já foi seguro pelo teclado, para as dicas do tutorial falarem das teclas (HTML: _tecla).</summary>
        public bool KeyboardUsed { get; private set; }

        /// <summary>Segundos da cascata do resto, ou null antes dela (HTML: casc.t).</summary>
        public double? Cascade { get; private set; }

        /// <summary>A luz que corre a rede, 0–1 (HTML: luz).</summary>
        public double Light { get; private set; }

        /// <summary>De onde a luz parte: a última chave da lista (HTML: _luzC).</summary>
        public double2? LightCenter { get; private set; }

        /// <summary>Segundos desde o fim, ou null antes dele (HTML: tFim).</summary>
        public double? EndTime { get; private set; }

        /// <summary>Segundos desde que a luz começou, para o ferro e as marcas sumirem (HTML: tVolta).</summary>
        public double? ReturnTime { get; private set; }

        /// <summary>Onde o ferro está, seguindo o alvo com suavização (HTML: fx_, fy_).</summary>
        public double2 Iron { get; private set; }

        /// <summary>O selo da solda, depois que todas as juntas fecharam (HTML: gwSelo no _terminar).</summary>
        public SolderSeal Seal { get; private set; }

        /// <summary>As chaves com a gota limpa quando a solda terminou (HTML: limpos, no texto do selo).</summary>
        public int SealCleanDrops { get; private set; }

        /// <summary>O tutorial da primeira solda está em curso: volta mais lenta e faixa larga (HTML: _gwTutOn).</summary>
        public bool TutorialActive => _tutorial && !_tutorialDone && !_automatic && !_click;

        /// <summary>O passo do tutorial, o bilhete que a Ada mostra (HTML: _tut.passo).</summary>
        public SolderTutorialStep TutorialStep { get; private set; }

        /// <summary>O bilhete do passo está na mesa (HTML: _tut.el).</summary>
        public bool TutorialNoteShown { get; private set; }

        /// <summary>O bilhete fala das teclas: escolhido quando o passo mudou (HTML: tec = _tecla || foco).</summary>
        public bool TutorialKeyboard { get; private set; }

        /// <summary>Segundos desde que o bilhete apareceu; o final sai depois de <see cref="TutorialNoteStay"/>.</summary>
        public double TutorialNoteAge { get; private set; }

        /// <summary>O bilhete final está saindo (HTML: .sai, a opacidade vai a 0 em ,45 s).</summary>
        public bool TutorialNoteLeaving => TutorialNoteShown && _tutorialDone && TutorialNoteAge >= TutorialNoteStay;

        /// <summary>A barra de dicas embaixo da mesa (HTML: _gwUI).</summary>
        public SolderHints Hints { get; private set; }

        /// <summary>Uma gota assentou numa chave pelo ferro, com a nota (HTML: _gwSenta: faíscas, nota do acorde, chip).</summary>
        public event Action<SolderJoint, SolderGrade> Seated;

        /// <summary>Uma soltura falhou: pouca solda ou escorreu (HTML: _gwSolta: falha, fumaça, chip).</summary>
        public event Action<SolderJoint, SolderGrade> Failed;

        /// <summary>Soltou antes de ,1 da volta: "segure, não é clique", sem erro (HTML: _gwSolta, fr &lt; ,1).</summary>
        public event Action<SolderJoint> TooShort;

        /// <summary>
        /// Apertou fora das juntas (A34); o segundo argumento diz se vai o aviso "o ferro vai nas junções marcadas", no
        /// máximo a cada 1,2 s e nunca na solda automática (HTML: baixo sem junta).
        /// </summary>
        public event Action<double2, bool> Missed;

        /// <summary>O ponteiro do medidor entrou na faixa dourada (HTML: atualizar, A24 a 1760 Hz).</summary>
        public event Action<SolderJoint> BandReached;

        /// <summary>Uma gota esfriou, ,6 s depois de assentar (HTML: atualizar, A35).</summary>
        public event Action<SolderJoint> Cooled;

        /// <summary>Todas as juntas fecharam: começa a luz, com o selo (HTML: _terminar).</summary>
        public event Action<SolderSeal> Finished;

        /// <summary>A luz terminou e a mesa segue para o polir (HTML: aoFim).</summary>
        public event Action Ended;

        /// <summary>O tutorial da primeira solda acabou: guardar que já foi visto (HTML: flags.gwSoldaTut = true).</summary>
        public event Action TutorialFinished;

        /// <summary>As chaves ainda abertas (HTML: alvosMundo).</summary>
        public System.Collections.Generic.IEnumerable<SolderJoint> OpenKeys => Plan.Keys.Where(j => !j.Seated);

        /// <summary>Segundos de uma volta do medidor nesta junta (HTML: _gwDur).</summary>
        public double Duration(SolderJoint joint) => SolderMeter.Duration(_gestureTime, TutorialActive);

        /// <summary>A faixa dourada desta junta, que alarga com os erros dela (HTML: _gwFaixa).</summary>
        public double2 Band(SolderJoint joint) => SolderMeter.Band(_gestureTime, TutorialActive, joint.Errors);

        /// <summary>
        /// A mesa completa há <paramref name="completeTime"/> s já passa a soldar (HTML: ca); negativo é incompleta.
        /// </summary>
        public static bool Due(double completeTime) => completeTime > StartDelay;

        /// <summary>
        /// O selo pelas gotas limpas: todas, mestre; 70% ou mais, limpa; senão, firme (HTML: _terminar, gwSelo).
        /// </summary>
        public static SolderSeal SealFor(int cleanDrops, int keys) =>
            keys == 0 ? SolderSeal.None
            : cleanDrops == keys ? SolderSeal.Master
            : cleanDrops >= keys * CleanSealShare ? SolderSeal.Clean
            : SolderSeal.Firm;

        /// <summary>
        /// Apertou o ferro num ponto da mesa: segura a chave aberta mais perto (até 30 px), ou fecha na hora com
        /// clique e na automática. Devolve se o aperto foi da solda (HTML: baixo).
        /// </summary>
        public bool Press(double2 point)
        {
            if (State != SolderState.Waiting || Cascade != null) return false;
            if (Held != null) return true;
            Pointer = point;
            var j = Near(point);
            if (j == null)
            {
                var hint = Time - _lastHint > HintInterval && !_automatic;
                if (hint)
                {
                    _lastHint = Time;
                    AddChip(point, SolderChipText.Joints);
                }
                Missed?.Invoke(point, hint);
                return false;
            }
            if (_click || _automatic)
            {
                Seat(j, SolderGrade.Clean);
                return true;
            }
            Held = j;
            HeldTime = 0;
            Hover = j;
            if (TutorialActive) SetTutorial(SolderTutorialStep.Release);
            return true;
        }

        /// <summary>O ponteiro andou: marca a chave aberta sob ele, se o ferro não está seguro (HTML: mover).</summary>
        public void Move(double2 point)
        {
            if (State != SolderState.Waiting) return;
            Pointer = point;
            if (Held != null) return;
            Focus = null;
            HoverTo(Near(point));
        }

        /// <summary>
        /// Uma seta (<paramref name="direction"/> em px da mesa, y para baixo) apertada ou solta: leva o foco à junta
        /// aberta mais à frente nessa direção, a partir do foco, do hover ou do ferro em descanso, pesando o desvio
        /// lateral 2,2×; sem nenhuma e sem foco, a primeira aberta. Com o ferro seguro não muda. Devolve se a tecla é
        /// da solda (HTML: teclaChave, setas).
        /// </summary>
        public bool Arrow(int2 direction, bool press)
        {
            if (State != SolderState.Waiting) return false;
            if (!press || Held != null) return true;
            SolderJoint first = null, current = null;
            foreach (var j in Plan.Keys)
            {
                if (j.Seated) continue;
                first ??= j;
                if (j == Focus) current = j;
            }
            if (first == null) return true;
            var from = current?.Position ?? Hover?.Position ?? IronHome;
            SolderJoint best = null;
            var bs = 1e9;
            foreach (var j in Plan.Keys)
            {
                if (j.Seated || j == current) continue;
                var d = j.Position - from;
                var ahead = d.x * direction.x + d.y * direction.y;
                var side = math.abs(d.x * direction.y - d.y * direction.x);
                if (ahead <= 4) continue;
                var score = ahead + side * 2.2;
                if (score < bs)
                {
                    bs = score;
                    best = j;
                }
            }
            if (best == null && current == null) best = first;
            if (best != null)
            {
                Focus = best;
                Pointer = best.Position;
                HoverTo(best);
            }
            return true;
        }

        /// <summary>
        /// Espaço, Enter ou A apertado: segura o ferro na junta do foco, no hover aberto ou na primeira aberta (a
        /// repetição da tecla e o ferro já seguro não fazem nada). Devolve se a tecla é da solda (HTML: teclaChave).
        /// </summary>
        public bool KeyPress(bool repeat)
        {
            if (State != SolderState.Waiting) return false;
            if (repeat || Held != null) return true;
            SolderJoint first = null, focus = null;
            foreach (var j in Plan.Keys)
            {
                if (j.Seated) continue;
                first ??= j;
                if (j == Focus) focus = j;
            }
            var joint = focus ?? (Hover != null && !Hover.Seated ? Hover : first);
            if (joint == null) return true;
            Focus = joint;
            Pointer = joint.Position;
            KeyboardUsed = true;
            Press(joint.Position);
            return true;
        }

        /// <summary>Espaço, Enter ou A solto: solta o ferro (HTML: teclaChave, cima).</summary>
        public bool KeyRelease()
        {
            if (State != SolderState.Waiting) return false;
            Release();
            return true;
        }

        /// <summary>Soltou o ferro: a nota pela fração da volta em que soltou (HTML: cima, _gwSolta).</summary>
        public void Release()
        {
            if (Held == null) return;
            var j = Held;
            var fraction = HeldTime / Duration(j);
            Held = null;
            if (State == SolderState.Waiting && Cascade == null) LetGo(j, fraction);
        }

        /// <summary>Um quadro da solda (HTML: atualizar).</summary>
        public void Update(double dt)
        {
            Time += dt;
            if (TutorialNoteShown)
            {
                TutorialNoteAge += dt;
                if (_tutorialDone && TutorialNoteAge >= TutorialNoteStay + TutorialNoteFade) TutorialNoteShown = false;
            }
            UpdateHints();
            // HTML: atualizar, as falhas envelhecem e somem com ,4 s.
            for (var i = _failures.Count - 1; i >= 0; i--)
            {
                var f = _failures[i].Older(dt);
                if (f.Age < FailureLife) _failures[i] = f;
                else _failures.RemoveAt(i);
            }
            for (var i = _chips.Count - 1; i >= 0; i--)
            {
                var c = _chips[i].Older(dt);
                if (c.Age < ChipLife) _chips[i] = c;
                else _chips.RemoveAt(i);
            }
            var keys = Plan.Keys;
            var rest = Plan.Rest;
            if (State == SolderState.Auto)
            {
                Held = null;
                _autoTime += dt;
                var n = keys.Count;
                var i = (int)math.floor(_autoTime / AutoStep);
                if (i < n) Target = keys[i];
                else Target = null;
                for (var k = 0; k < math.min(n, i); k++)
                {
                    var j = keys[k];
                    if (j.Seated) continue;
                    j.Age = 0;
                    j.Grade = SolderGrade.Clean;
                }
                if (i >= n && Cascade == null)
                {
                    LightCenter = n > 0 ? keys[n - 1].Position : BoardCenter;
                    Cascade = 0;
                }
            }
            else if (State == SolderState.Waiting)
            {
                var h = Held ?? Hover;
                Target = h != null && !h.Seated ? h : null;
                if (Held != null && Cascade == null)
                {
                    var j = Held;
                    var d = Duration(j);
                    var band = Band(j);
                    var f0 = HeldTime / d;
                    HeldTime += dt;
                    var f1 = HeldTime / d;
                    if (f0 < band.x && f1 >= band.x) BandReached?.Invoke(j);
                    if (f1 >= 1)
                    {
                        Held = null;
                        LetGo(j, FullTurnFraction);
                    }
                }
            }

            if (Cascade != null)
            {
                Cascade += dt;
                var count = rest.Count;
                for (var i = 0; i < count; i++)
                {
                    var j = rest[i];
                    if (!j.Seated && Cascade.Value >= CascadeSpread * i / math.max(1, count))
                    {
                        j.Age = 0;
                        j.Grade = SolderGrade.Clean;
                    }
                }
                if (Cascade.Value >= (count > 0 ? CascadeSpread : CascadeEmpty) + CascadeHold
                    && State != SolderState.Light && State != SolderState.End)
                    Terminate();
            }

            foreach (var j in keys) Age(j, dt);
            foreach (var j in rest) Age(j, dt);

            if (State == SolderState.Light || State == SolderState.End) ReturnTime = (ReturnTime ?? 0) + dt;
            if (State == SolderState.Light)
            {
                Light += dt / LightDuration;
                if (Light >= 1)
                {
                    Light = 1;
                    State = SolderState.End;
                    EndTime = 0;
                    Ended?.Invoke();
                }
            }
            if (State == SolderState.End) EndTime += dt;

            var to = IronHome;
            var follow = 1 - math.exp(-dt * (Target != null ? IronFollowTarget : IronFollow));
            if (State == SolderState.Waiting || State == SolderState.Auto)
            {
                if (Target != null) to = Target.Position;
                else if (State == SolderState.Auto && Cascade != null) to = IronHome;
                else if (State == SolderState.Auto)
                {
                    var i = math.min(keys.Count - 1, (int)math.floor(_autoTime / AutoStep));
                    if (i >= 0) to = keys[i].Position;
                }
                else if (Pointer != null) to = Pointer.Value;
            }
            Iron += (to - Iron) * follow;
        }

        private static double2 BoardCenter => TableLayout.Board.xy + TableLayout.Board.zw / 2;

        private void Age(SolderJoint j, double dt)
        {
            if (!j.Seated) return;
            var before = j.Age;
            j.Age += dt;
            if (before < CoolTime && j.Age >= CoolTime) Cooled?.Invoke(j);
        }

        // HTML: _gwPerto, a chave aberta mais perto, a menos de 30 px.
        private SolderJoint Near(double2 point)
        {
            SolderJoint best = null;
            var bd = PickRadius;
            foreach (var j in Plan.Keys)
            {
                if (j.Seated) continue;
                var d = SolderJoints.JsHypot(point.x - j.Position.x, point.y - j.Position.y);
                if (d < bd)
                {
                    bd = d;
                    best = j;
                }
            }
            return best;
        }

        // HTML: _gwSolta.
        private void LetGo(SolderJoint j, double fraction)
        {
            if (fraction < TouchFraction)
            {
                AddChip(ChipAt(j), SolderChipText.Hold);
                if (TutorialActive) SetTutorial(SolderTutorialStep.Tap);
                TooShort?.Invoke(j);
                return;
            }
            var grade = SolderMeter.Grade(Band(j), fraction);
            if (SolderMeter.Holds(grade))
            {
                Seat(j, grade);
                return;
            }
            j.Errors++;
            j.Dirt += grade == SolderGrade.Runny ? 1 : .5;
            Sequence = 0;
            _failures.Add(new SolderFailure(j.Position, 0, grade == SolderGrade.Runny));
            AddChip(ChipAt(j), grade == SolderGrade.Runny ? SolderChipText.Runny : SolderChipText.Little);
            if (TutorialActive)
                SetTutorial(grade == SolderGrade.Runny ? SolderTutorialStep.Runny : SolderTutorialStep.Little);
            Failed?.Invoke(j, grade);
        }

        // HTML: _gwSenta. O hit-stop de ,04 s (pausa) é Juice (A03, Fase 4).
        private void Seat(SolderJoint j, SolderGrade grade)
        {
            var tutorial = TutorialActive;
            j.Grade = grade == SolderGrade.Good ? SolderGrade.Good : SolderGrade.Clean;
            j.Age = 0;
            j.FirstTry = j.Errors == 0;
            Sequence++;
            Hover = null;
            if (!_automatic && !_click)
                AddChip(ChipAt(j), grade == SolderGrade.Good ? SolderChipText.Good : SolderChipText.Clean);
            Seated?.Invoke(j, grade);
            if (tutorial) SetTutorial(grade == SolderGrade.Good ? SolderTutorialStep.Good : SolderTutorialStep.Clean);
            CloseIfDone();
        }

        // HTML: _gwTutSet. O bilhete troca pelo do passo, com as teclas se o teclado já foi usado ou há foco; a gota
        // limpa ou boa encerra o tutorial (o bilhete da Ada "ferro" no caderno fica para o D10).
        private void SetTutorial(SolderTutorialStep step)
        {
            if (!_tutorial || _tutorialDone) return;
            TutorialStep = step;
            TutorialNoteShown = true;
            TutorialNoteAge = 0;
            TutorialKeyboard = KeyboardUsed || Focus != null;
            if (step != SolderTutorialStep.Clean && step != SolderTutorialStep.Good) return;
            _tutorialDone = true;
            TutorialFinished?.Invoke();
        }

        // HTML: _gwHover. Com o tutorial, chegar à junta pede para segurar, e sair dela volta ao primeiro bilhete.
        private void HoverTo(SolderJoint j)
        {
            if (Hover == j) return;
            Hover = j;
            if (!TutorialActive || Held != null) return;
            if (j != null && TutorialStep == SolderTutorialStep.Approach) SetTutorial(SolderTutorialStep.Hold);
            else if (j == null && TutorialStep == SolderTutorialStep.Hold) SetTutorial(SolderTutorialStep.Approach);
        }

        // HTML: _gwUI. A barra de dicas muda quando a solda passa a esperar o ferro (ou deixa de esperar); ao começar,
        // o tutorial mostra o primeiro bilhete, e ao parar some o bilhete de um tutorial que não acabou.
        private void UpdateHints()
        {
            var active = State == SolderState.Waiting && !_automatic && Cascade == null;
            var hints = !active ? SolderHints.None : _click ? SolderHints.Click : SolderHints.Gesture;
            if (hints == Hints) return;
            Hints = hints;
            if (!active)
            {
                if (_tutorial && !_tutorialDone) TutorialNoteShown = false;
                return;
            }
            TutorialNoteShown = false;
            if (_tutorial && !_tutorialDone && !_click) SetTutorial(SolderTutorialStep.Approach);
        }

        // HTML: _gwChip.
        private void AddChip(double2 at, SolderChipText text)
        {
            _chips.RemoveAll(c => SolderJoints.JsHypot(c.Position.x - at.x, c.Position.y - at.y) <= ChipSpacing);
            _chips.Add(new SolderChip(at, text, 0));
        }

        // HTML: _gwRaio, o chip da junta nasce acima do anel do medidor.
        private double2 ChipAt(SolderJoint j) => j.Position - new double2(0, math.max(Plan.Radius + 28, 44));

        // HTML: _gwFechaSe, com todas as chaves fechadas começa a cascata, e a luz parte da última da lista.
        private void CloseIfDone()
        {
            if (Cascade != null || State == SolderState.Light || State == SolderState.End) return;
            if (!Plan.Keys.All(j => j.Seated)) return;
            Cascade = 0;
            LightCenter = Plan.Keys.Count > 0 ? Plan.Keys[Plan.Keys.Count - 1].Position : BoardCenter;
        }

        // HTML: _terminar.
        private void Terminate()
        {
            Held = null;
            if (State == SolderState.Light || State == SolderState.End) return;
            var keys = Plan.Keys;
            SealCleanDrops = keys.Count(j => j.Grade == SolderGrade.Clean);
            Seal = !_automatic && State != SolderState.Auto ? SealFor(SealCleanDrops, keys.Count) : SolderSeal.None;
            State = SolderState.Light;
            Light = 0;
            Finished?.Invoke(Seal);
            UpdateHints();
        }
    }
}
