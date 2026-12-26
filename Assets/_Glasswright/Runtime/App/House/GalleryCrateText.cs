namespace Glasswright.App.House
{
    /// <summary>Os textos do caixote da galeria e do despacho para Bath, na ordem do campo do Inspector (B09, C15).</summary>
    internal enum GalleryCrateText
    {
        /// <summary>O caixote pronto, com a etiqueta (HTML: galeria.ciclo.caixote_pronto).</summary>
        Packed,

        /// <summary>A encomenda espera o caixote da galeria sair; {0} é o cliente.</summary>
        OrderWaits,

        /// <summary>A charrete ainda tem vidro.</summary>
        CartHasGlass,

        /// <summary>A charrete já leva o caixote de {0}.</summary>
        CartHasOrder,

        /// <summary>A pergunta do despacho.</summary>
        AskToSend,

        /// <summary>Despacha e encerra o dia.</summary>
        Send,

        /// <summary>Fecha a pergunta.</summary>
        NotYet,

        /// <summary>A 1ª fala do Sr. Tobin; as três rodam com os despachos (HTML: galeria.tobin_bath).</summary>
        TobinFirst,

        /// <summary>A 2ª fala do Sr. Tobin.</summary>
        TobinSecond,

        /// <summary>A 3ª fala do Sr. Tobin.</summary>
        TobinThird,

        /// <summary>A legenda do despacho, antes de virar o dia.</summary>
        Sent,
    }
}
