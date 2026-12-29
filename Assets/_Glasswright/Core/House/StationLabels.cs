using System.Linq;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>A etiqueta da estação em foco no cômodo (A06, A08; HTML: o #label do hub, st.dyn e GW.benchLabel).</summary>
    public static class StationLabels
    {
        public static StationLabel For(GameState s, string room, string station)
        {
            if (DustSheets.IsCovered(s, room, station)) return StationLabel.PullSheet;
            switch (room)
            {
                case RoomIds.Shop:
                    if (station == "cor" && s.MailDone) return StationLabel.NoNewMail;
                    if (station == "lata") return StationLabel.TinCoins;
                    break;
                case RoomIds.Workshop:
                    if (station == "mesa") return Table(s);
                    break;
                case RoomIds.Yard:
                    if (station == "carroca" && DayCard.CartInTheYard(s)) return StationLabel.CartToUnload;
                    break;
            }
            return StationLabel.Name;
        }

        /// <summary>
        /// A etiqueta traz a tecla e o canto traz a pílula do A: some só na estação que não faz nada (HTML: dyn sem dynA).
        /// </summary>
        public static bool ShowsTheKey(StationLabel label) => label != StationLabel.NoNewMail;

        /// <summary>As passagens entre os cômodos, com o "Porta" na frente do nome (HTML: st.kind "room").</summary>
        public static bool IsDoor(string room, string station) => room switch
        {
            RoomIds.Shop => station == "ofi",
            RoomIds.Workshop => station == "loja" || station == "patio",
            RoomIds.Yard => station == "oficina",
            _ => false,
        };

        /// <summary>As peças encaixadas e o total da mesa da encomenda atual; zeros sem mesa. HTML: NV.benchCount.</summary>
        public static (int Done, int Total) BenchCount(GameState s)
        {
            if (string.IsNullOrEmpty(s.CurrentOrder) || !s.BenchOrders.TryGetValue(s.CurrentOrder, out var record)
                || record.Table == null) return (0, 0);
            return (record.Table.Pieces.Count(p => p.Placed), record.Table.Pieces.Count);
        }

        // HTML: GW.benchLabel.
        private static StationLabel Table(GameState s)
        {
            if (string.IsNullOrEmpty(s.CurrentOrder) || !s.Accepted) return StationLabel.Name;
            if (s.Panels == PanelsLocation.Table) return StationLabel.TablePanelsReady;
            if (s.Panels != PanelsLocation.None) return StationLabel.Name;
            var (done, total) = BenchCount(s);
            return done > 0 && done < total ? StationLabel.TableResume : StationLabel.TableBuild;
        }
    }
}
