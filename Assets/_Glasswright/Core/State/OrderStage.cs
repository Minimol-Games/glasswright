namespace Glasswright.Core.State
{
    /// <summary>Etapa de uma encomenda na casa (HTML: de.o[eid]).</summary>
    public enum OrderStage
    {
        /// <summary>Ainda não chegou (sem entrada em de.o).</summary>
        NotArrived = 0,

        /// <summary>A carta chegou ou está guardada no quadro ("carta").</summary>
        Letter,

        /// <summary>Aceita ("aceita").</summary>
        Accepted,

        /// <summary>Janela medida ("medida").</summary>
        Measured,

        /// <summary>Vitral montado na bancada ("montada").</summary>
        Built,

        /// <summary>Entregue ("entregue").</summary>
        Delivered,
    }
}
