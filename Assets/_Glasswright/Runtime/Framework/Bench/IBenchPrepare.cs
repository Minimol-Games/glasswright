using System;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D03 · a tela do preparar (HTML: ts, a camada .t06-prep): os rótulos da bandeja de limpeza e das peças limpas e os
    /// botões "Limpar tudo" e "Montar já". Implementada pela view da UI; a bancada a recebe no Inspector.
    /// </summary>
    public interface IBenchPrepare
    {
        /// <summary>
        /// Mostra a tela; <paramref name="tray"/> põe os rótulos da bandeja e <paramref name="cleanAll"/> o "Limpar
        /// tudo". Com <paramref name="shown"/> false, esconde tudo.
        /// </summary>
        void Show(bool shown, bool tray, bool cleanAll);

        /// <summary>O "Limpar tudo" foi apertado (HTML: q7).</summary>
        event Action CleanAllPressed;

        /// <summary>O "Montar já" foi apertado (HTML: y6).</summary>
        event Action AssemblePressed;
    }
}
