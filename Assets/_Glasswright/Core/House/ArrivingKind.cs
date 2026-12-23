namespace Glasswright.Core.House
{
    /// <summary>O que vem a caminho (HTML: NV.aCaminho, k).</summary>
    public enum ArrivingKind
    {
        /// <summary>"vidro": o vidro pedido, que a charrete traz amanhã cedo.</summary>
        Glass,

        /// <summary>"pacote": as ferramentas que o Sr. Hale põe no correio.</summary>
        Package,

        /// <summary>"disco": os discos pedidos pelo catálogo, por dia de chegada.</summary>
        Record,

        /// <summary>"vale": o pagamento que chega pelo correio.</summary>
        Payment,
    }
}
