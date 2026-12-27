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

        /// <summary>
        /// Na manhã do dia 2, com lençol ainda na casa, a Ada deixa um bilhete, uma vez. HTML: NV.virarDia, bilheteLencois.
        /// </summary>
        public static bool TakeNote(GameState s)
        {
            if (s.Day != 2 || s.SheetsNoteShown) return false;
            foreach (var sheet in s.Sheets)
            {
                if (sheet.Value == 0 || Room(sheet.Key) == null) continue;
                s.SheetsNoteShown = true;
                return true;
            }
            return false;
        }
    }
}
