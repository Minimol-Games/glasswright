using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04, A08 · o cursor virtual do gamepad na mesa (HTML: t1 no laço do controle): o analógico esquerdo o leva
    /// pela tela lógica (1920 × 1080) na curva de <see cref="TablePad.StickVelocity"/>, e, parado há menos de 0,6 s,
    /// ele é puxado para o centro da peça solta mais perto, a até 64 px (HTML: dc, lc). Aparece quando o analógico
    /// anda ou o botão aperta.
    /// </summary>
    public sealed class TableCursor
    {
        public const double MagnetRadius = 64; // HTML: lc(64)
        public const double MagnetTime = .6; // HTML: l7 < .6
        public const double MagnetRate = 12; // HTML: s = min(1, e·12)

        private double _idle;
        private bool _still;

        /// <summary>Onde o cursor está, em px da tela lógica (HTML: t1, começa no meio).</summary>
        public double2 Position { get; set; } = new double2(TableLayout.ScreenWidth / 2, TableLayout.ScreenHeight / 2);

        /// <summary>O cursor aparece na tela (HTML: g5, H4).</summary>
        public bool Visible { get; private set; }

        /// <summary>
        /// Um quadro de <paramref name="dt"/> s com o analógico em <paramref name="stick"/> (y para baixo). Devolve se
        /// o cursor andou.
        /// </summary>
        public bool Move(double2 stick, double dt)
        {
            var velocity = TablePad.StickVelocity(stick);
            if (velocity.Equals(double2.zero))
            {
                _still = true;
                _idle += dt;
                return false;
            }

            var p = Position + velocity * dt;
            Position = new double2(math.clamp(p.x, 0, TableLayout.ScreenWidth),
                math.clamp(p.y, 0, TableLayout.ScreenHeight));
            Visible = true;
            _still = false;
            _idle = 0;
            return true;
        }

        /// <summary>Mostra o cursor (HTML: H4(true) ao apertar A).</summary>
        public void Show() => Visible = true;

        /// <summary>
        /// Puxa o cursor parado para o alvo mais perto em <paramref name="targets"/> (px da tela), a menos de 64 px;
        /// não puxa com o botão apertado (HTML: dc, que sai com w3).
        /// </summary>
        public void Attract(IEnumerable<double2> targets, double dt, bool pressed)
        {
            if (!Visible || !_still || pressed || _idle >= MagnetTime) return;
            var best = MagnetRadius;
            double2? target = null;
            foreach (var t in targets)
            {
                var d = math.distance(t, Position);
                if (d < best)
                {
                    best = d;
                    target = t;
                }
            }

            if (target is { } a) Position += (a - Position) * math.min(1, dt * MagnetRate);
        }
    }
}
