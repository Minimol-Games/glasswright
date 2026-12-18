using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D11 · o segredo do vitral na tela (HTML: fs e ftx_papelzinho): a cintilação sobre o motivo e os papeizinhos
    /// soltos da dica e do achado. Implementada pela view da UI; a bancada a recebe no Inspector.
    /// </summary>
    public interface IBenchSecret
    {
        /// <summary>
        /// O texto da chave na língua atual, com <paramref name="args"/> no lugar de {0}, {1}…, ou null enquanto a
        /// tabela não carregou.
        /// </summary>
        string Text(string key, params object[] args);

        /// <summary>A cintilação em <paramref name="center"/> (px lógicos), do tamanho Z e com o alfa; alfa 0 esconde.</summary>
        void ShowTwinkle(Vector2 center, float size, float alpha);

        /// <summary>Mostra estes papéis, do mais antigo ao mais novo; vazio esconde.</summary>
        void ShowNotes(IReadOnlyList<TablePaperNote> notes);
    }
}
