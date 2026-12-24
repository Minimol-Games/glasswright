using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C10 · a faca que corre a massa pelo caixilho. Com o mouse ela segue a mão com um nada de atraso, e a velocidade
    /// decide o cordão; segurando a tecla ela anda sozinha e para em cada quarto da volta. HTML: n.GWm (u, vn, sent,
    /// att, lift, ke), o n.fx da massa e o prog de n.hM.
    /// </summary>
    public sealed class PuttyKnife
    {
        /// <summary>Segundos segurando a tecla para uma volta inteira (HTML: prog.hold).</summary>
        public const double HoldSeconds = 1.6;

        private readonly PuttyBead _bead;
        private double _cap = 0.25;

        public PuttyKnife(PuttyBead bead)
        {
            _bead = bead;
        }

        /// <summary>A faca está na borda, com a mão apertada (HTML: M.att).</summary>
        public bool Attached { get; private set; }

        /// <summary>Onde a faca está no contorno, em voltas; pode passar de 1 (HTML: M.u).</summary>
        public double Position { get; private set; }

        /// <summary>Velocidade suavizada, em voltas por segundo (HTML: M.vn).</summary>
        public double Speed { get; private set; }

        /// <summary>1 no sentido do contorno, −1 ao contrário (HTML: M.sent).</summary>
        public int Direction { get; private set; } = 1;

        /// <summary>Quantas vezes a mão largou a borda no meio do gesto (HTML: M.lift).</summary>
        public int Lifts { get; private set; }

        /// <summary>Até onde a tecla já levou a massa, de 0 a 1 (HTML: M.ke).</summary>
        public double Held { get; private set; }

        /// <summary>A folga para pegar a borda, em px da tela (HTML: pega).</summary>
        /// <param name="windowPx">O menor lado da janela na tela.</param>
        public static double GrabDistance(double windowPx) => math.max(44, windowPx * 0.15);

        /// <summary>A folga para não largar a borda, em px da tela (HTML: segura).</summary>
        /// <param name="windowPx">O menor lado da janela na tela.</param>
        public static double KeepDistance(double windowPx) => math.max(84, windowPx * 0.3);

        /// <summary>
        /// Um quadro do gesto com o mouse apertado. Longe da borda a faca larga.
        /// </summary>
        /// <param name="target">O ponto do contorno mais perto do mouse, de 0 a 1 (HTML: uT).</param>
        /// <param name="distancePx">A distância do mouse até ele, em px (HTML: bd).</param>
        /// <param name="windowPx">O menor lado da janela na tela, em px (HTML: menor).</param>
        /// <param name="deltaTime">Segundos desde o último quadro.</param>
        public void Follow(double target, double distancePx, double windowPx, double deltaTime)
        {
            if (distancePx > (Attached ? KeepDistance(windowPx) : GrabDistance(windowPx)))
            {
                Release();
                return;
            }
            if (!Attached)
            {
                Attached = true;
                Position = target;
                Speed = 0;
                Direction = 1;
            }
            var delta = target - (Position - math.floor(Position));
            if (delta > 0.5) delta -= 1;
            if (delta < -0.5) delta += 1;
            // HTML: um salto grande (o mouse cortou por dentro da janela) recoloca a faca sem depositar no caminho.
            var jumped = math.abs(delta) > 0.3;
            var step = jumped ? 0 : delta * (1 - math.exp(-math.min(deltaTime, 0.1) * 18));
            var from = jumped ? Position + delta : Position;
            Position = from + step;
            Speed = math.lerp(Speed, math.abs(step) / math.max(deltaTime, 0.004), 0.35);
            if (math.abs(step) > 1e-5) Direction = step > 0 ? 1 : -1;
            if (math.abs(step) > 1e-6) _bead.Deposit(from, Position, AmountAt(Speed), LumpsAt(Speed));
        }

        /// <summary>A mão largou, ou saiu de perto da borda (HTML: sol).</summary>
        public void Release()
        {
            if (Attached) Lifts++;
            Attached = false;
            Speed = 0;
        }

        /// <summary>
        /// A tecla segurada leva a faca até a fração dada da volta, sem passar do quarto da vez. Devolve onde ela ficou.
        /// HTML: prog.set, com n.GWkcap.
        /// </summary>
        public double Hold(double fraction)
        {
            var reached = math.min(math.min(fraction, _cap), 1);
            if (reached > Held)
            {
                _bead.Deposit(Held, reached, 1, 0.25);
                Held = reached;
            }
            return Held;
        }

        /// <summary>
        /// Soltou a tecla: se a faca chegou ao fim do quarto, libera o próximo (HTML: prog.release).
        /// </summary>
        public void ReleaseHold()
        {
            if (Held >= _cap - 0.002) _cap = math.min(1, _cap + 0.25);
        }

        /// <summary>
        /// Quanta massa a passada deixa: cheia até 0,3 volta por segundo, afina até a metade em 0,9; quase parada, gorda.
        /// </summary>
        public static double AmountAt(double speed) => speed < 0.05 ? 1.12 : math.lerp(1, 0.52, Haste(speed));

        /// <summary>Quão encaroçada a massa sai: bem devagar ou com pressa, mais (HTML: cru).</summary>
        public static double LumpsAt(double speed) => speed < 0.05 ? 0.7 : 0.22 + 0.5 * Haste(speed);

        private static double Haste(double speed) => math.saturate((speed - 0.3) / 0.6);
    }
}
