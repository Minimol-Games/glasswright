namespace Glasswright.Core.State
{
    /// <summary>Disco pedido pelo catálogo, a caminho (HTML: item de de.discos.ped).</summary>
    public sealed class RecordOrder
    {
        public string RecordId { get; set; }

        /// <summary>Dia em que chega no correio (chega).</summary>
        public int ArrivalDay { get; set; }

        /// <summary>Já foi para o correio (mail).</summary>
        public bool Mailed { get; set; }
    }
}
