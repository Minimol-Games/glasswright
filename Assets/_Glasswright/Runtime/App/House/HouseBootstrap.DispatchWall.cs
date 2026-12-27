using System;
using System.Collections.Generic;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.UI.House;

namespace Glasswright.App.House
{
    // C03 · as etiquetas de papel do muro dos despachos (HTML: NV.muroSync).
    public sealed partial class HouseBootstrap
    {
        private DispatchWallPaperView _dispatchWall;
        private int _dispatchWallShown = -1;

        /// <summary>As etiquetas do muro (para os testes).</summary>
        internal DispatchWallPaperView DispatchWall => _dispatchWall;

        // O muro só cresce: a contagem do que saiu diz se falta colar alguma etiqueta.
        private void SyncDispatchWall()
        {
            if (Navigation.Current != RoomIds.Yard || State == null) return;
            var sent = State.GallerySold.Count;
            foreach (var id in _content.OrderSequence)
                if (State.Orders[id] == OrderStage.Delivered) sent++;
            if (sent == _dispatchWallShown) return;
            _dispatchWallShown = sent;
            if (_dispatchWall == null) _dispatchWall = _house.Find(RoomIds.Yard).GetComponentInChildren<DispatchWallPaperView>(true);
            if (_dispatchWall == null) return;
            var places = new List<string>();
            foreach (var label in ZoomCaptions.DispatchWall(State))
            {
                if (places.Count == ZoomCaptions.DispatchWallPapers) break;
                places.Add(DispatchPlace(label));
            }
            _dispatchWall.Show(places);
        }

        private string DispatchPlace(DispatchLabel label)
        {
            if (label.OrderId == null) return Text(_bathGallery);
            var p = Array.Find(_orderPlaces, x => x.OrderId == label.OrderId);
            return p.Place == null || p.Place.IsEmpty ? "" : Text(p.Place);
        }
    }
}
