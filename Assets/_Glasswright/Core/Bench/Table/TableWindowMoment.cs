namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D05 · o momento de janela (HTML: gw103_janela, chamado no ns ao pôr a última peça): o vitral fica sozinho, grande
    /// e aceso. A câmera enquadra o tabuleiro (<see cref="TableCamera.FocusWindow"/>), a interface da mesa some por
    /// 3,3 s com a opacidade em ,6 s (#palco.gw103-jan) e o bloom da mesa dá o pulso de ,9 s (v._ftqPulso); no fim, a
    /// solda começa (<see cref="TableSolder.StartDelay"/>). O relógio é o da mesa completa (tCompleto).
    /// </summary>
    public static class TableWindowMoment
    {
        /// <summary>Quanto o momento dura, em segundos (HTML: setTimeout de 3300 ms).</summary>
        public const double Duration = 3.3;

        /// <summary>Quanto a interface leva para sumir e voltar (HTML: transition: opacity .6s).</summary>
        public const double FadeTime = .6;

        /// <summary>
        /// O momento está em curso com a mesa completa há <paramref name="completeTime"/> segundos (negativo é
        /// incompleta): a interface da mesa fica escondida e não pega o ponteiro.
        /// </summary>
        public static bool Active(double completeTime) => completeTime >= 0 && completeTime < Duration;

        /// <summary>A idade do pulso do bloom (HTML: R.tempo − _ftqPulso), ou null com a mesa incompleta.</summary>
        public static double? PulseAge(double completeTime) => completeTime >= 0 ? completeTime : null;
    }
}
