using System;
using Glasswright.Core.Bench.Table;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D11 · a barra do topo da mesa (HTML: .t06-topo): o vitral, o corte e as peças, o relógio e o contador.
    /// Implementada pela view da UI; a bancada a recebe no Inspector e a atualiza a cada quadro (a view só redesenha o que
    /// mudou).
    /// </summary>
    public interface IBenchTopBar
    {
        /// <summary>O título da mesa: o vitral, o corte (id do HTML) e as peças; <paramref name="glassId"/> null esconde a barra.</summary>
        /// <param name="title">O título da encomenda, no lugar do nome do vitral (HTML: M2[enc].titulo); null na mesa livre.</param>
        /// <param name="client">O cliente, no lugar do "Modo livre" (HTML: B3[cliente].nome); null na mesa livre.</param>
        void SetTitle(string glassId, string cut, int pieces, string title = null, string client = null);

        /// <summary>O contador (HTML: Y2); <paramref name="shown"/> segue a opção mesa.contador.</summary>
        void SetCounter(TableCounter counter, bool shown);

        /// <summary>O relógio (HTML: T2): os segundos, se ele existe nesta mesa (J1) e se está escondido.</summary>
        void SetClock(int seconds, bool shown, bool hidden);

        /// <summary>O relógio foi clicado (HTML: E1 click).</summary>
        event Action ClockPressed;
    }
}
