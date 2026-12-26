namespace Glasswright.Core.House
{
    /// <summary>E03 · uma linha do registro da estante: uma família de vidro (HTML: SCR.est rows). Áreas em m².</summary>
    public sealed class RackLedgerRow
    {
        public RackLedgerRow(string family) => Family = family;

        public string Family { get; }

        /// <summary>Na estante.</summary>
        public double Stock { get; internal set; }

        /// <summary>Pago e ainda não descarregado: o que vem amanhã mais o que está no pátio.</summary>
        public double Coming { get; internal set; }

        /// <summary>O que vem já está na charrete, no pátio, e nada mais desta família foi pedido.</summary>
        public bool InTheYard { get; internal set; }

        /// <summary>Alguma parte foi pedida e chega na manhã seguinte.</summary>
        public bool Ordered { get; internal set; }

        /// <summary>O que a encomenda aberta pede.</summary>
        public double Need { get; internal set; }

        /// <summary>O que falta para a encomenda, já contando o que vem.</summary>
        public double Missing { get; internal set; }

        public RackNeed State { get; internal set; }

        /// <summary>Folhas de 0,1 m² que chegaram desde a última vez que o registro foi aberto.</summary>
        public int NewSheets { get; internal set; }

        /// <summary>O que saiu da estante desde a última vez, em m².</summary>
        public double Used { get; internal set; }

        /// <summary>Folhas em pé na estante, de 0,1 m² cada.</summary>
        public int Sheets => RackLedger.Tenths(Stock);

        /// <summary>Folhas tracejadas: as que ainda não chegaram à estante.</summary>
        public int ComingSheets => RackLedger.Tenths(Coming);
    }
}
