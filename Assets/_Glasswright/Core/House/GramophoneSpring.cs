using System;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C17 · a corda do gramofone: dura 10 minutos com o jogo fora da bancada e sem pausa, e no jeito Aconchego não cansa.
    /// Não vai para o save, como no HTML. HTML: GWgramTick, GWgramWind e GWgramCansada.
    /// </summary>
    public sealed class GramophoneSpring
    {
        public const double DurationSeconds = 600;

        /// <summary>Um quadro longo (jogo em segundo plano) gasta no máximo isto.</summary>
        public const double LongestStepSeconds = 5;

        /// <summary>Segundos desde a última corda.</summary>
        public double Elapsed { get; private set; }

        public void Advance(double seconds) => Elapsed += Math.Min(LongestStepSeconds, Math.Max(0, seconds));

        /// <summary>Dar corda, pousar a agulha, levantá-la ou trocar de disco recomeça a contagem (HTML: NV.playDisc).</summary>
        public void Wind() => Elapsed = 0;

        public bool IsTired(bool cozy) => !cozy && Elapsed > DurationSeconds;
    }
}
