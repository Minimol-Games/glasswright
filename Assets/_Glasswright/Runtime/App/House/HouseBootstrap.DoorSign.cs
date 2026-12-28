using Glasswright.Core.House;
using Glasswright.UI.House;

namespace Glasswright.App.House
{
    // C01 · a placa da porta da rua vira ABERTO com a primeira encomenda aceita (HTML: GWplacaSync).
    public sealed partial class HouseBootstrap
    {
        private const string DoorSignStation = "placa";

        private SignPaperView _doorSign;

        private void SyncDoorSign()
        {
            if (Navigation.Current != RoomIds.Shop || State == null) return;
            if (_doorSign == null) _doorSign = _house.Find(RoomIds.Shop)?.Station(DoorSignStation)?.GetComponentInChildren<SignPaperView>(true);
            if (_doorSign != null) _doorSign.Open = DoorSign.IsOpen(State);
        }
    }
}
