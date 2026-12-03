using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · arrastar a mesa vazia com o botão apertado (HTML: Q da bancada, com Q.vazio): o ponteiro tem de andar
    /// 4 px antes de a mesa se mexer; daí em diante cada movimento vira um <see cref="TableCamera.Pan"/>.
    /// </summary>
    public sealed class TableDrag
    {
        /// <summary>Quanto o ponteiro anda antes de a mesa se mexer (HTML: 4 px).</summary>
        public const double Threshold = 4;

        private double2 _last;

        /// <summary>Há um arrasto em curso.</summary>
        public bool Active { get; private set; }

        /// <summary>O arrasto já passou do limiar (HTML: Q.moveu); soltar não é um clique.</summary>
        public bool Moved { get; private set; }

        /// <summary>O botão desceu na mesa vazia em <paramref name="screen"/>.</summary>
        public void Begin(double2 screen)
        {
            Active = true;
            Moved = false;
            _last = screen;
        }

        /// <summary>O ponteiro foi a <paramref name="screen"/>: quanto a mesa anda (zero antes do limiar).</summary>
        public double2 Move(double2 screen)
        {
            if (!Active) return double2.zero;
            var delta = screen - _last;
            if (!Moved && math.length(delta) < Threshold) return double2.zero;
            Moved = true;
            _last = screen;
            return delta;
        }

        /// <summary>O botão subiu.</summary>
        public void End() => Active = false;
    }
}
