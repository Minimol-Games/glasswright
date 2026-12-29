using Glasswright.Core.House;
using Glasswright.House;

namespace Glasswright.App.House
{
    // C01 · o gramofone da loja mostra o disco que está no prato (HTML: ge.tick).
    public sealed partial class HouseBootstrap
    {
        private ShopGramophoneView _shopGramophone;
        private (int record, bool playing)? _shopRecordShown;

        private void SyncShopGramophone()
        {
            if (State == null || Navigation.Current != RoomIds.Shop || Navigation.Screen != null) return;
            var now = (RecordOnPlatterIndex, State.RecordPlaying);
            if (_shopRecordShown == now) return;
            if (_shopGramophone == null)
                _shopGramophone = _house.Find(RoomIds.Shop).GetComponentInChildren<ShopGramophoneView>(true);
            if (_shopGramophone == null) return;
            _shopRecordShown = now;
            _shopGramophone.Show(now.RecordOnPlatterIndex, now.RecordPlaying);
        }
    }
}
