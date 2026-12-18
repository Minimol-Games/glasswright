using System.Collections.Generic;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// A estação do próximo passo na casa, onde o marcador laranja flutua (C01–C03). HTML: Sw escolhe o cômodo e a
    /// estação pelo estado da encomenda; Q_ troca pela porta do cômodo atual quando a estação fica noutro (doors);
    /// ev põe o marcador sobre ela (L26050).
    /// </summary>
    public static class NextStation
    {
        // HTML: doors de cada cômodo: o cômodo de destino → a estação-porta que leva até ele.
        private static readonly Dictionary<string, Dictionary<string, string>> Doors = new Dictionary<string, Dictionary<string, string>>
        {
            { RoomIds.Shop, new Dictionary<string, string> { { RoomIds.Workshop, "ofi" }, { RoomIds.Yard, "ofi" } } },
            { RoomIds.Workshop, new Dictionary<string, string> { { RoomIds.Shop, "loja" }, { RoomIds.Yard, "patio" } } },
            { RoomIds.Yard, new Dictionary<string, string> { { RoomIds.Workshop, "oficina" }, { RoomIds.Shop, "oficina" } } },
        };

        /// <summary>O cômodo e a estação do próximo passo, ou null quando não há nada a apontar. HTML: Sw.</summary>
        public static (string Room, string Station)? Target(GameState s, string currentRoom)
        {
            var hasMail = s.Mail.Count > 0;
            if ((hasMail && !s.MailDone) || !s.Accepted)
                return s.Accepted || hasMail ? (RoomIds.Shop, "cor") : ((string, string)?)null;
            if (!s.Measured) return (RoomIds.Shop, "porta");
            switch (s.Panels)
            {
                case PanelsLocation.None: return (RoomIds.Workshop, "mesa");
                case PanelsLocation.Table: return (RoomIds.Workshop, "cav");
                case PanelsLocation.Yard:
                case PanelsLocation.Crate: return (RoomIds.Yard, "caixote");
            }
            if (s.Installed) return (RoomIds.Shop, "mem");
            return currentRoom == RoomIds.Yard ? (RoomIds.Yard, "portao") : (RoomIds.Shop, "porta");
        }

        /// <summary>
        /// A estação do cômodo atual que recebe o marcador: a do próximo passo, ou a porta que leva ao cômodo dela.
        /// HTML: Q_.
        /// </summary>
        public static string InRoom(GameState s, string currentRoom)
        {
            var t = Target(s, currentRoom);
            if (t == null) return null;
            var (room, station) = t.Value;
            if (room == currentRoom) return station;
            return Doors.TryGetValue(currentRoom, out var doors) && doors.TryGetValue(room, out var door) ? door : null;
        }
    }
}
