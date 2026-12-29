using System;
using System.Collections.Generic;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Geometry;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Windows;
using Glasswright.Framework.Content;
using Glasswright.House;
using Glasswright.UI.House;
using UnityEngine;

namespace Glasswright.App.House
{
    // C02, C13 · o cartão 1:1, os painéis prontos e o papel de escala da mesa de montagem seguem o vitral em curso, e as
    // pranchas ficam atrás da pasta da galeria (HTML: me.refreshVitral, r.buildCart, me.sync e me.GWpanels).
    public sealed partial class HouseBootstrap
    {
        private const string UnknownSize = "? \u00D7 ?";

        [Header("Mesa de montagem (C13)")]
        [Tooltip("As figuras dos cortes clássicos, as mesmas da bancada: o cartão mostra em cores as peças já no lugar.")]
        [SerializeField] private FigureCatalog _cartoonFigures;

        private readonly Dictionary<string, RenderTexture> _cartoonArt = new Dictionary<string, RenderTexture>();
        private readonly CutCache _cartoonCuts = new CutCache();
        private WorkshopTableView _workshopTable;
        private CartoonPaperView _cartoon;
        private WindowScalePaperView _windowScale;
        private (WorkshopTable table, BenchTableSave bench, string language)? _workshopTableShown;

        /// <summary>O cartão 1:1 da mesa (para os testes).</summary>
        internal CartoonPaperView Cartoon => _cartoon;

        /// <summary>O papel de escala do carrinho de peças (para os testes).</summary>
        internal WindowScalePaperView WindowScale => _windowScale;

        private void SyncWorkshopTable()
        {
            if (State == null || Navigation.Current != RoomIds.Workshop || Navigation.Screen != null) return;
            var table = WorkshopTable.Of(State, _content);
            var bench = BenchInProgress(table);
            var now = (table, bench, Language);
            if (_workshopTableShown.HasValue && _workshopTableShown.Value.Equals(now)) return;
            _workshopTableShown = now;
            if (_workshopTable == null)
            {
                var room = _house.Find(RoomIds.Workshop);
                _workshopTable = room.GetComponent<WorkshopTableView>();
                _cartoon = room.GetComponentInChildren<CartoonPaperView>(true);
                _windowScale = room.GetComponentInChildren<WindowScalePaperView>(true);
            }
            if (_workshopTable == null || _stainedGlassCatalog == null) return;

            var page = CartoonOf(table, bench);
            _workshopTable.ShowBoards(table.Boards);
            _workshopTable.ShowCartoon(page.Meters.x, page.Meters.y, CartoonPaperView.UsedHeight(page.Meters));
            _workshopTable.ShowPanels(table.PanelsOnTable ? ArtOf(table.StainedGlass, _panelArt, null, forPanels: true) : null,
                table.PanelsOnTable ? page.Panels : 0, page.Meters.x, page.Meters.y / page.Panels);
            if (_cartoon != null) _cartoon.Show(page);
            if (_windowScale != null) _windowScale.Show(page);
        }

        private CartoonPage CartoonOf(WorkshopTable table, BenchTableSave bench)
        {
            var glass = _stainedGlassCatalog.Get(table.StainedGlass.ToUpperInvariant());
            var shape = _content.StainedGlassShape(table.StainedGlass);
            var outline = new Vector2[glass.Silhouette.Length];
            for (var i = 0; i < outline.Length; i++)
                outline[i] = new Vector2((float)glass.Silhouette[i].x, (float)glass.Silhouette[i].y);
            var panels = WindowPanels.Count(shape.Height);
            var placed = PlacedPieces(table.Order, glass, bench);
            return new CartoonPage
            {
                WindowSize = new Vector2((float)glass.Width, (float)glass.Height),
                Meters = new Vector2((float)(shape.Width * GlassRules.MetersPerPixel), (float)(shape.Height * GlassRules.MetersPerPixel)),
                Silhouette = outline,
                Panels = panels,
                Sketch = _cartoon != null ? ArtOf(table.StainedGlass, _cartoonArt, _cartoon.ArtFilter) : null,
                Color = placed.Count > 0 ? GlassPicture(table.StainedGlass) : null,
                Placed = placed,
                Size = table.NotMeasured ? UnknownSize : SizeText(WindowSize.Of(shape)),
                PanelCount = PanelCountText(panels),
            };
        }

        // Só a mesa da encomenda, com peças e ainda por acabar (HTML: NV.cartProgress).
        private BenchTableSave BenchInProgress(WorkshopTable table) =>
            table.Order != null && !table.PanelsOnTable && State.BenchOrders.TryGetValue(table.Order, out var record)
                ? record.Table : null;

        private IReadOnlyList<TriangleMesh> PlacedPieces(string order, StainedGlass glass, BenchTableSave bench)
        {
            if (bench == null || !bench.Pieces.Exists(p => p.Placed)) return Array.Empty<TriangleMesh>();
            var record = State.BenchOrders[order];
            var cutId = _content.Cut(order);
            var size = record.Size ?? _content.NominalSize(order);
            var figures = BenchTableOptions.From(State, _content).Figures && _cartoonFigures != null ? _cartoonFigures.Set : null;
            var cut = _cartoonCuts.Get(glass, CutKinds.FromHtmlId(cutId), BenchSizeRules.TableSize(cutId, size, record.ShortScale) ?? size,
                figures);
            // A mesa guardada é de outro corte: melhor o cartão só a lápis.
            if (cut.Pieces.Count != bench.Pieces.Count) return Array.Empty<TriangleMesh>();
            var placed = new List<TriangleMesh>();
            for (var i = 0; i < bench.Pieces.Count; i++)
                if (bench.Pieces[i].Placed) placed.Add(Triangulator.Triangulate(cut.Pieces[i].Piece.Polygons));
            return placed;
        }
    }
}
