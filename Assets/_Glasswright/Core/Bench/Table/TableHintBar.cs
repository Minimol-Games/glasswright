using System.Collections.Generic;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D10 · a barra de dicas do montar (HTML: gwD, gwDicasTick, gwDicasRender; .gw-dicas centrada a 98 px do pé da tela
    /// da mesa): na tela no montar, sem diálogo aberto nem pausa, até três peças a mais no lugar desde a última pausa
    /// (HTML: v.feitas − gwD.base &lt; 3; a pausa leva a base para as feitas). Os itens trocam com o dispositivo: no mouse
    /// e teclado, arrastar, a pausa (Esc) e o desenho (Q); no gamepad, pegar e soltar (A), a pausa (B), girar (LB, RB,
    /// com a rotação ligada) e os montes (Y).
    /// </summary>
    public sealed class TableHintBar
    {
        /// <summary>Peças a mais no lugar até a barra sair (HTML: v.feitas − gwD.base &lt; 3).</summary>
        public const int Placements = 3;

        /// <summary>A distância do pé da barra ao pé da tela da mesa (HTML: .gw-dicas, bottom: 98px).</summary>
        public const double Bottom = 98;

        // HTML: S1("pausa") || "Esc", S1("referencia") || "Q"; G8("A"), G8("B"), G8("LB"), G8("RB"), G8("Y").
        private static readonly TableHintItem[] Mouse =
        {
            new TableHintItem(TableHint.Drag),
            new TableHintItem(TableHint.Pause, "Esc"),
            new TableHintItem(TableHint.Reference, "Q"),
        };

        private static readonly TableHintItem[] Pad =
        {
            new TableHintItem(TableHint.PickDrop, "A"),
            new TableHintItem(TableHint.Pause, "B"),
            new TableHintItem(TableHint.Piles, "Y"),
        };

        private static readonly TableHintItem[] PadRotation =
        {
            new TableHintItem(TableHint.PickDrop, "A"),
            new TableHintItem(TableHint.Pause, "B"),
            new TableHintItem(TableHint.Rotate, "LB", "RB"),
            new TableHintItem(TableHint.Piles, "Y"),
        };

        private int _base;

        /// <summary>A barra está na tela.</summary>
        public bool Visible { get; private set; }

        /// <summary>Os itens da barra pelo dispositivo (HTML: P3(), o gamepad) e pela rotação (HTML: mesa.rotacao).</summary>
        public static IReadOnlyList<TableHintItem> Items(bool pad, bool rotation) =>
            !pad ? Mouse : rotation ? PadRotation : Pad;

        /// <summary>O passo da barra (HTML: gwDicasTick), com as peças feitas da mesa (HTML: v.feitas).</summary>
        public bool Update(bool assembling, bool dialog, bool paused, int done)
        {
            if (paused) _base = done;
            Visible = assembling && !dialog && !paused && done - _base < Placements;
            return Visible;
        }
    }
}
