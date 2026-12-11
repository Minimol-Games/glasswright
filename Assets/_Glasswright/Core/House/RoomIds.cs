using System.Collections.Generic;

namespace Glasswright.Core.House
{
    /// <summary>
    /// Ids dos cômodos da casa, os mesmos do HTML (chaves de <c>oi</c> e de <c>de.visited</c>), na ordem em que Q/E os
    /// percorrem. HTML: hr = ["frente", "oficina", "patio"] (L9040, preenchido em L12002).
    /// </summary>
    public static class RoomIds
    {
        /// <summary>Loja da frente (V02).</summary>
        public const string Shop = "frente";

        /// <summary>Oficina (V20).</summary>
        public const string Workshop = "oficina";

        /// <summary>Pátio de expedição (V21).</summary>
        public const string Yard = "patio";

        /// <summary>Ordem do ciclo de Q/E.</summary>
        public static readonly IReadOnlyList<string> Order = new[] { Shop, Workshop, Yard };
    }
}
