namespace Glasswright.Core.Bench.Table
{
    /// <summary>D10 · o texto de um item da barra de dicas do montar (HTML: gwDicasRender).</summary>
    public enum TableHint
    {
        /// <summary>"Arraste as peças", sem tecla (mouse).</summary>
        Drag,

        /// <summary>"Pausa e levantar da mesa" (Esc no teclado, B no gamepad).</summary>
        Pause,

        /// <summary>"Mostrar ou esconder o desenho" (Q; só no mouse e teclado).</summary>
        Reference,

        /// <summary>"Pegar e soltar" (A; só no gamepad).</summary>
        PickDrop,

        /// <summary>"Girar" (LB e RB; só no gamepad, com a rotação ligada).</summary>
        Rotate,

        /// <summary>"Montes" (Y; só no gamepad).</summary>
        Piles,
    }
}
