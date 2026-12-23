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
        /// galeria fica com o verbo próprio (NV.galVerbo ainda não existe no porte).
        /// </summary>
        public static StationVerb For(GameState s, IGameContent c, string room, string station)
        {
            if (DustSheets.IsCovered(s, room, station)) return StationVerb.PullSheet;
            if (room != RoomIds.Workshop || station != "mesa" || s.ActiveBoard != null) return StationVerb.Own;
            if (StationBlocks.For(s, c, room, station) != StationBlock.None) return StationVerb.SeeWhatsMissing;
            return s.Panels == PanelsLocation.Table ? StationVerb.TakeToTheCrate : StationVerb.BuildTheWindow;
        }
    }
}
