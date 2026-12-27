namespace Glasswright.Core.House
{
    /// <summary>E13 · os tempos da cena das seis janelas, em segundos desde que ela abre. HTML: NV.cenaFinal.</summary>
    public static class FinaleClock
    {
        /// <summary>Antes disso nenhuma tecla ou clique conta.</summary>
        public const double AcceptAfter = 1.5;

        /// <summary>Quanto segurar para pular.</summary>
        public const double HoldToSkip = 0.6;

        private const double FirstWindow = 2.2;
        private const double Between = 2.8;

        /// <summary>Quantas janelas já acenderam.</summary>
        public static int LitWindows(double time, int windows)
        {
            var lit = 0;
            while (lit < windows && time >= FirstWindow + lit * Between) lit++;
            return lit;
        }

        /// <summary>O azul da vitrine da oficina, pouco antes da frase.</summary>
        public static bool BlueIsLit(double time, int windows) => time >= PhraseAt(windows) - 0.6;

        public static bool PhraseIsShown(double time, int windows) => time >= PhraseAt(windows);

        public static bool IsOver(double time, int windows) => time >= PhraseAt(windows) + 4.2;

        private static double PhraseAt(int windows) => FirstWindow + windows * Between;
    }
}
