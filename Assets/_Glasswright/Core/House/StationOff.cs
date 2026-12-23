using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// As estações da casa que ficam desligadas: sem foco, sem clique e sem nome, até a condição passar. HTML: o
    /// <c>off()</c> da estação, pulado pelo picking (GWpick, intersectObjects filtrado) e pelas setas (bw).
    /// </summary>
    public static class StationOff
    {
        /// <summary>
        /// A estação está desligada agora. O gato só entra em foco depois da carta da Ada (v6 A-06: de.ftue &lt; 1); o
        /// muro dos despachos vazio fica desligado (!NV.muroLista().length). A égua desligada com a charrete em movimento
        /// (NV.cartMov) não entra: a charrete troca de lugar por corte (decisão 6).
        /// </summary>
        public static bool IsOff(GameState s, string room, string station)
        {
            if (room == RoomIds.Shop && station == "gato") return s.Ftue < 1;
            if (room == RoomIds.Yard && station == "muro") return ZoomCaptions.DispatchWall(s).Count == 0;
            return false;
        }
    }
}
