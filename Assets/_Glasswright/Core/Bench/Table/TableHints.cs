using System.Collections.Generic;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · a barra de dicas da montagem (HTML: gwD, gwDicasTick e gwDicasRender, o .gw-dicas): os controles da mesa,
    /// à vista no montar até três peças encaixadas pelo jogador.
    /// </summary>
    public static class TableHints
    {
        /// <summary>Quantas peças encaixadas tiram a barra (HTML: v.feitas − gwD.base &lt; 3).</summary>
        public const int PiecesToHide = 3;

        private static readonly TableHintItem[] Keyboard =
        {
            new TableHintItem("bench.hints.drag"),
            new TableHintItem("bench.hints.pause", "Esc"),
            new TableHintItem("bench.hints.reference", "Q"),
        };

        private static readonly TableHintItem[] PadWithRotation =
        {
            new TableHintItem("bench.hints.grab", "A"),
            new TableHintItem("bench.hints.pause", "B"),
            new TableHintItem("bench.hints.rotate", "LB", "RB"),
            new TableHintItem("bench.hints.piles", "Y"),
        };

        private static readonly TableHintItem[] Pad =
        {
            new TableHintItem("bench.hints.grab", "A"),
            new TableHintItem("bench.hints.pause", "B"),
            new TableHintItem("bench.hints.piles", "Y"),
        };

        /// <summary>
        /// A barra está à vista: no montar, sem o painel do fim, e com menos de três peças do jogador encaixadas
        /// (as fixas do restauro não contam; HTML: v.feitas).
        /// </summary>
        public static bool Shown(BenchStage stage, bool endPanel, TableCounter counter) =>
            stage == BenchStage.Assemble && !endPanel && counter.Placed - counter.Fixed < PiecesToHide;

        /// <summary>
        /// Os itens: no teclado e mouse, arrastar, Esc e Q; no gamepad, A, B, LB · RB só com a rotação ligada, e Y
        /// (HTML: gwDicasRender com P3()).
        /// </summary>
        public static IReadOnlyList<TableHintItem> Items(bool gamepad, bool rotation) =>
            !gamepad ? Keyboard : rotation ? PadWithRotation : Pad;
    }
}
