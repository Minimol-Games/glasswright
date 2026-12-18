using System.Collections.Generic;
using Glasswright.Core.Bench.Table;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D11 · os avisos do canto da mesa (HTML: #camada-avisos e .aviso). Implementada pela view da UI; a bancada a
    /// recebe no Inspector, traduz o texto por ela e diz quais avisos estão à vista.
    /// </summary>
    public interface IBenchNotices
    {
        /// <summary>
        /// O texto da chave na língua atual, com os <paramref name="args"/> no lugar de {0}, {1}…, ou null enquanto a
        /// tabela não carregou.
        /// </summary>
        string Text(string key, params object[] args);

        /// <summary>Mostra estes avisos, do mais antigo ao mais novo; vazio esconde.</summary>
        void Show(IReadOnlyList<TableNotice> notices);
    }
}
