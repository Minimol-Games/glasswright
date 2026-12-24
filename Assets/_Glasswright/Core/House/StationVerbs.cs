using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>Os verbos das estações que mudam com o estado (C01–C03; HTML: GWverboCasa).</summary>
    public static class StationVerbs
    {
        /// <summary>
        /// O verbo da estação <paramref name="station"/>: o lençol vence tudo; a mesa diz o que falta quando bloqueada
        /// (GWbloqMesa), "Levar ao caixote" com os painéis nela e "Montar o vitral" no resto. A mesa com prancha da
        /// galeria fica com o verbo próprio (NV.galVerbo ainda não existe no porte). O caixote do pátio segue a expedição.
        /// </summary>
        public static StationVerb For(GameState s, IGameContent c, string room, string station)
        {
            if (DustSheets.IsCovered(s, room, station)) return StationVerb.PullSheet;
            if (room == RoomIds.Yard && station == "caixote") return Crate(s, c);
            if (room != RoomIds.Workshop || station != "mesa" || s.ActiveBoard != null) return StationVerb.Own;
            if (StationBlocks.For(s, c, room, station) != StationBlock.None) return StationVerb.SeeWhatsMissing;
            return s.Panels == PanelsLocation.Table ? StationVerb.TakeToTheCrate : StationVerb.BuildTheWindow;
        }

        // C15 · sem a tela da expedição, o caixote do pátio mostra os verbos dela (HTML: "Embalar tudo de uma vez" e hLoad).
        private static StationVerb Crate(GameState s, IGameContent c)
        {
            if (string.IsNullOrEmpty(s.CurrentOrder)) return StationVerb.Own;
            if (s.Panels == PanelsLocation.Yard) return StationVerb.PackEverything;
            if (s.Panels != PanelsLocation.Crate) return StationVerb.Own;
            return c.IsCityOrder(s.CurrentOrder) ? StationVerb.LoadTheCart : StationVerb.SendWithTobin;
        }
    }
}
