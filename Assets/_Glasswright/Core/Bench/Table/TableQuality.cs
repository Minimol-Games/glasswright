using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · a qualidade em que os sprites da mesa estão desenhados e quando redesenhar (HTML: verificarQualidade).
    /// Na primeira vez desenha logo; depois espera a qualidade desejada (<see cref="TableCamera.Quality"/>) ficar
    /// diferente por mais de <see cref="Delay"/> s seguidos, para um zoom de passagem não redesenhar tudo.
    /// </summary>
    public sealed class TableQuality
    {
        /// <summary>Quanto tempo a qualidade desejada precisa ficar diferente (HTML: _qT &gt; .25).</summary>
        public const double Delay = .25;

        private double _wait;

        /// <summary>A qualidade dos sprites desenhados; 0 antes do primeiro desenho (HTML: q).</summary>
        public double Current { get; private set; }

        /// <summary>
        /// Um quadro de <paramref name="dt"/> s com a qualidade <paramref name="desired"/>. Devolve true quando é para
        /// redesenhar, e então <see cref="Current"/> já é a nova.
        /// </summary>
        public bool Update(double desired, double dt)
        {
            if (Current == 0)
            {
                Current = desired;
                return true;
            }
            if (math.abs(desired - Current) <= .01)
            {
                _wait = 0;
                return false;
            }
            _wait += dt;
            if (_wait <= Delay) return false;
            _wait = 0;
            Current = desired;
            return true;
        }
    }
}
