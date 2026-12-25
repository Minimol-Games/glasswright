using Glasswright.Core.House;

namespace Glasswright.Core.Notebook
{
    /// <summary>Uma etiqueta de "Compras a caminho" (HTML: um item de NV.aCaminho, com os que já chegaram).</summary>
    public readonly struct ArrivalTag
    {
        public ArrivalTag(ArrivingKind kind, bool arrived = false, int day = 0)
        {
            Kind = kind;
            Arrived = arrived;
            Day = day;
        }

        public ArrivingKind Kind { get; }

        /// <summary>Já chegou: espera na charrete ou na mesa do correio (HTML: chegou).</summary>
        public bool Arrived { get; }

        /// <summary>O dia em que o disco chega; 0 nos outros.</summary>
        public int Day { get; }
    }
}
