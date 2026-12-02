namespace Glasswright.Core.Flow
{
    /// <summary>Resultado de despachar o caixote da galeria para Bath (NV.galCarroca / galDespachar).</summary>
    public enum ShipResult
    {
        Shipped,

        /// <summary>Não há prancha embalada no caixote.</summary>
        NotPacked,

        /// <summary>A charrete ainda está com vidro para descarregar.</summary>
        CartHasGlass,

        /// <summary>A charrete está levando os painéis de um cliente.</summary>
        CartHasOrder,
    }
}
