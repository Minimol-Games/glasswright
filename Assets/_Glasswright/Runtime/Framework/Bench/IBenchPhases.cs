using Glasswright.Core.Bench.Table;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D04 · a barra de fases da mesa (HTML: .t06-fases). Implementada pela view da UI; a bancada a recebe no Inspector
    /// e a atualiza quando a etapa, o anel ou a rede de chumbo mudam.
    /// </summary>
    public interface IBenchPhases
    {
        /// <summary>Mostra a barra; null (ou menos de dois passos) esconde.</summary>
        void Show(TablePhases? phases);
    }
}
