namespace Glasswright.Core.House
{
    /// <summary>O objeto que leva cada item do correio ao centro da mesa. HTML: correio kindObj (l, g, S).</summary>
    public enum MailDeskObject
    {
        /// <summary>Carta com lacre, aberta pela espátula (l): Ada, encomenda, carta avulsa, agradecimento.</summary>
        Letter,

        /// <summary>Maço com barbante (g): pagamento, pacote da Glass Co., disco.</summary>
        Bundle,

        /// <summary>Postal, que só se vira (S).</summary>
        Postcard,
    }
}
