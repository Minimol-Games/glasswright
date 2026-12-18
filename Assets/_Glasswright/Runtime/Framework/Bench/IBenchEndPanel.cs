using System;
using Glasswright.Core.Bench.Table;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D11 · o painel do fim da mesa (HTML: ua, .t06-fim). Implementada pela view da UI; a bancada a recebe no Inspector,
    /// mostra o resumo da mesa e ouve o botão de voltar.
    /// </summary>
    public interface IBenchEndPanel
    {
        /// <summary>Mostra o painel com este resumo; null esconde.</summary>
        void Show(TableEndSummary summary);

        /// <summary>O "Voltar à mesa livre" foi apertado (HTML: L.ir("T07", …)).</summary>
        event Action Back;
    }
}
