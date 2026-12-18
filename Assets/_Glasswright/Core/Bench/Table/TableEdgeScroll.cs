using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D11 · a rolagem pela borda (HTML: ftq_rolarBorda e ftq_setaBorda): no montar, com as mesas legíveis ligadas e a
    /// mesa grande ou a câmera aproximada além da casa, a peça arrastada a menos de 56 px da borda da área útil (G9)
    /// empurra a mesa até 720 px/s, mais forte quanto mais perto (quadrado da distância). O arrasto que começa dentro da
    /// faixa só rola depois de sair dela. A velocidade é suavizada (,05 s acelerando, ,04 s freando) e zera abaixo de
    /// 2 px/s. A seta na borda mostra para onde a mesa anda.
    /// </summary>
    public sealed class TableEdgeScroll
    {
        /// <summary>Largura da faixa da borda, em px lógicos (HTML: M = 56).</summary>
        public const double Margin = 56;

        /// <summary>Velocidade máxima, em px/s (HTML: V = 720).</summary>
        public const double Speed = 720;

        private const double DefaultDt = .016; // HTML: dt2 || ,016
        private const double PushTime = .05, BrakeTime = .04, StopSpeed = 2;
        private const double ArrowMinSpeed = 40, ArrowInset = 34, ArrowHalf = 20, ArrowFullSpeed = 500, ArrowMaxOpacity = .9;

        // HTML: G9() com R.uiK = 1, a área útil da tela.
        private const double X0 = 150, X1 = 1700, Y0 = 112, Y1 = 1056;

        private bool _armed, _wasDragging;

        /// <summary>A velocidade da mesa, em px lógicos por segundo (HTML: Ftq.rol.vx, vy).</summary>
        public double2 Velocity { get; private set; }

        /// <summary>
        /// Rola nesta mesa? No montar, com as mesas legíveis (<paramref name="legible"/>), na mesa grande ou com o zoom
        /// alvo mais de ,05 além do de casa (HTML: o se do ftq_rolarBorda).
        /// </summary>
        public static bool Active(bool assembling, bool legible, double? bigTableZoom, double targetZoom,
            double homeZoom) =>
            assembling && legible && (bigTableZoom != null || targetZoom > homeZoom + .05);

        /// <summary>
        /// Um quadro de <paramref name="dt"/> s: com <paramref name="active"/> e uma peça arrastada
        /// (<paramref name="dragging"/>) com o ponteiro em <paramref name="pointer"/> (px lógicos; null fora da mesa),
        /// anda a velocidade e devolve quanto a mesa deve andar neste quadro, em px de tela.
        /// </summary>
        public double2 Step(double dt, bool active, bool dragging, double2? pointer)
        {
            if (dt <= 0) dt = DefaultDt;
            double tx = 0, ty = 0;
            var drag = active && dragging;
            if (drag && pointer is { } p)
            {
                var zone = p.x - X0 < Margin || X1 - p.x < Margin || p.y - Y0 < Margin || Y1 - p.y < Margin;
                if (_wasDragging)
                {
                    if (!zone) _armed = true;
                }
                else _armed = !zone;
                if (_armed)
                {
                    tx = Speed * (Push(p.x - X0) - Push(X1 - p.x));
                    ty = Speed * (Push(p.y - Y0) - Push(Y1 - p.y));
                }
            }
            _wasDragging = drag;
            var k = 1 - math.exp(-dt / (tx != 0 || ty != 0 ? PushTime : BrakeTime));
            var v = Velocity + (new double2(tx, ty) - Velocity) * k;
            if (math.abs(v.x) < StopSpeed) v.x = 0;
            if (math.abs(v.y) < StopSpeed) v.y = 0;
            Velocity = v;
            return v * dt;
        }

        /// <summary>Para na hora (outra mesa, outra etapa).</summary>
        public void Reset()
        {
            Velocity = double2.zero;
            _armed = _wasDragging = false;
        }

        /// <summary>
        /// A seta (HTML: ftq_setaBorda): na elipse da área útil 34 px para dentro, apontando para onde a mesa anda, com
        /// opacidade v/500 até ,9; abaixo de 40 px/s some.
        /// </summary>
        public EdgeArrow Arrow
        {
            get
            {
                var v = math.length(Velocity);
                if (v < ArrowMinSpeed) return default;
                var ang = math.atan2(-Velocity.y, -Velocity.x);
                double cx = (X0 + X1) / 2, cy = (Y0 + Y1) / 2, rx = (X1 - X0) / 2 - ArrowInset,
                    ry = (Y1 - Y0) / 2 - ArrowInset;
                var cos = math.abs(math.cos(ang));
                var sin = math.abs(math.sin(ang));
                var t = math.min(rx / (cos == 0 ? 1e-6 : cos), ry / (sin == 0 ? 1e-6 : sin));
                return new EdgeArrow(cx + math.cos(ang) * t - ArrowHalf, cy + math.sin(ang) * t - ArrowHalf, ang,
                    math.min(ArrowMaxOpacity, v / ArrowFullSpeed));
            }
        }

        // HTML: f3, ((M − d)/M)² dentro da faixa.
        private static double Push(double d) => d >= 0 && d < Margin ? math.pow((Margin - d) / Margin, 2) : 0;
    }
}
