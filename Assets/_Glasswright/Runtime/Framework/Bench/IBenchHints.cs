using System.Collections.Generic;
using Glasswright.Core.Bench.Table;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D04 · a barra de dicas da montagem (HTML: .gw-dicas). Implementada pela view da UI; a bancada a recebe no
    /// Inspector.
    /// </summary>
    public interface IBenchHints
    {
        /// <summary>
        /// Mostra os itens, com as teclas do teclado ou os botões do gamepad (<paramref name="gamepad"/>); null
        /// esconde.
        /// </summary>
        void Show(IReadOnlyList<TableHintItem> items, bool gamepad);
    }
}
