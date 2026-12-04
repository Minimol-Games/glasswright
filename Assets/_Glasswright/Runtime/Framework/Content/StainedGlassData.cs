using System;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Framework.Content
{
    /// <summary>
    /// Um desenho de vitral serializado no <see cref="StainedGlassCatalog"/>, com os mesmos campos do Z2 do HTML.
    /// O jogo usa a versão do Core (<see cref="ToStainedGlass"/>).
    /// </summary>
    [Serializable]
    public sealed class StainedGlassData
    {
        [SerializeField] private string _id;
        [SerializeField] private string _shape;
        [SerializeField] private double _width;
        [SerializeField] private double _height;
        [SerializeField] private double _leadWidth;
        [SerializeField] private bool _onePiecePerRegion;
        [SerializeField] private double2[] _silhouette;
        [SerializeField] private StainedGlassRegionData[] _regions;
        [SerializeField] private PaintStrokeData[] _paint;

        public StainedGlassData(string id, string shape, double width, double height, double leadWidth,
            bool onePiecePerRegion, double2[] silhouette, StainedGlassRegionData[] regions, PaintStrokeData[] paint)
        {
            _id = id;
            _shape = shape;
            _width = width;
            _height = height;
            _leadWidth = leadWidth;
            _onePiecePerRegion = onePiecePerRegion;
            _silhouette = silhouette;
            _regions = regions;
            _paint = paint;
        }

        /// <summary>Id do HTML: V01–V10, B01, B02.</summary>
        public string Id => _id;

        public StainedGlass ToStainedGlass() =>
            new StainedGlass(_id, _shape, _width, _height, _silhouette,
                _regions.Select(r => new StainedGlassRegion(r.Points, r.Color, r.Glass, r.Tag)).ToList(),
                _onePiecePerRegion,
                (_paint ?? Array.Empty<PaintStrokeData>()).Select(p => new PaintStroke(p.Width, p.Points)).ToList(),
                _leadWidth);
    }
}
