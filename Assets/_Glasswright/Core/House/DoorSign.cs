using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// A placa ao lado da porta da rua (C01): FECHADO até a primeira encomenda aceita, e ABERTO dali em diante.
    /// HTML: GWaberto (A-13).
    /// </summary>
    public static class DoorSign
    {
        public static bool IsOpen(GameState s)
        {
            var ids = s.Orders.Ids;
            for (var i = 0; i < ids.Count; i++)
                if (s.Orders[ids[i]] > OrderStage.Letter) return true;
            return false;
        }
    }
}
