namespace Glasswright.Core.House
{
    /// <summary>A frase da confirmação de virar a folha (HTML: NV.virarPrev, msg).</summary>
    public enum DayTurnMessage
    {
        /// <summary>"Há cartas por abrir." (bloqueio_cartas).</summary>
        Letters,

        /// <summary>"A charrete ainda está carregada. O Sr. Tobin espera." (bloqueio_charrete).</summary>
        Cart,

        /// <summary>"Amanhã não chega nada. A janela de {cliente} continua na etapa: {etapa}." (confirma_nada).</summary>
        Nothing,

        /// <summary>"Virar a folha? Amanhã cedo chega: {itens}." (confirma_a_caminho).</summary>
        OnTheWay,

        /// <summary>"Virar a folha? Amanhã cedo o carteiro passa com carta nova." (confirma_livre).</summary>
        NewLetter,

        /// <summary>"…com carta nova, e chega: {itens}." (confirma_livre_itens).</summary>
        NewLetterWithItems,

        /// <summary>"Virar a folha? Amanhã cedo não chega carta nova." (confirma_fim).</summary>
        NoLetter,
    }
}
