using Glasswright.Core.State;

namespace Glasswright.Core.Bench.Table
{
    // D04, D08 · os montes na mesa guardada (HTML: serializar, montes e nMonte; _restaurarMontes).
    public sealed partial class TablePiles
    {
        internal void SaveTo(BenchTableSave save)
        {
            save.PilesCreated = _created;
            foreach (var p in _piles)
                save.Piles.Add(new SavedPile
                {
                    Id = p.Id, Name = p.Name, Swatch = p.Swatch, Pattern = p.Pattern, Auto = p.Auto,
                    Mat = p.Mat is { } mat ? BenchTable.ToSaved(mat) : null,
                    Kind = p.Base.Kind, Number = p.Base.Number, Color = p.Base.Color, Tag = p.Base.Tag,
                    Size = p.Base.Size, Shade = p.Base.Shade, WithColor = p.Base.WithColor,
                });
        }

        internal void Resume(BenchTableSave save)
        {
            _piles.Clear();
            foreach (var p in save.Piles)
            {
                var pile = new TablePile(p.Id,
                    new PileBase(p.Kind, p.Number, p.Color, p.Tag, p.Size, p.Shade, p.WithColor), p.Swatch, p.Pattern)
                {
                    Name = p.Name, Auto = p.Auto,
                };
                if (p.Mat != null) pile.Mat = BenchTable.FromSaved(p.Mat);
                _piles.Add(pile);
            }
            _created = save.PilesCreated != 0 ? save.PilesCreated : _piles.Count;
        }
    }
}
