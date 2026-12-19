using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// Os lençóis da casa (C06): que estação cada um cobre e em que cômodo. HTML: NV.SHEETS (vit, quadro e mem na
    /// loja; mesa e cav na oficina) e de.sheets (1 coberto, 0 descoberto).
    /// </summary>
    public static class DustSheets
    {
        /// <summary>O cômodo da estação que tem lençol, ou null se ela nunca tem.</summary>
        public static string Room(string station) => station switch
        {
            "vit" or "quadro" or "mem" => RoomIds.Shop,
            "mesa" or "cav" => RoomIds.Workshop,
            _ => null,
        };

        public static bool IsCovered(GameState s, string room, string station) =>
            room != null && Room(station) == room && s.Sheets.TryGetValue(station, out var v) && v != 0;
    }
}
