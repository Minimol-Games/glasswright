using System;

namespace Glasswright.UI.Paper
{
    /// <summary>H · a lista dos atalhos de teclado, embaixo da linha deles (HTML: .t10-atalhos).</summary>
    public sealed class ShortcutList
    {
        /// <summary>A linha das Opções em que a lista fica.</summary>
        public int Row;

        public ShortcutCell[] Cells = Array.Empty<ShortcutCell>();

        /// <summary>As que não se trocam (HTML: fixas).</summary>
        public ShortcutCell[] Fixed = Array.Empty<ShortcutCell>();

        public string Restore;

        /// <summary>A tecla em foco; o número de <see cref="Cells"/> é o botão de restaurar e -1, nada.</summary>
        public int Focused = -1;

        /// <summary>A que espera a tecla nova, ou -1.</summary>
        public int Listening = -1;
    }
}
