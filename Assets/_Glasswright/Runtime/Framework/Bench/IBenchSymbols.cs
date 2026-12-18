using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using Unity.Mathematics;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// H · os símbolos de cor sobre as peças soltas (HTML: _desenharPeca com r.simbolos, ao segurar Alt). Implementado
    /// pela view da UI; a bancada o recebe no Inspector e o refaz a cada quadro.
    /// </summary>
    public interface IBenchSymbols
    {
        /// <summary>
        /// Desenha os símbolos com o centro em cada ponto (px da tela lógica de 1920 × 1080), na escala do zoom. Lista
        /// vazia esconde.
        /// </summary>
        void Show(IReadOnlyList<(double2 At, ColorSymbol Symbol)> symbols, float scale);
    }
}
