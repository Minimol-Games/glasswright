using System;
using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Cutting;
using Glasswright.Framework.Bench;
using UnityEngine;

namespace Glasswright.Bench.Rendering
{
    /// <summary>
    /// D02 · as folhas da mesa de corte de um vitral, pintadas na primeira vez que a tela as pede e guardadas até ela
    /// fechar (HTML: tex). É dona das texturas (<see cref="Dispose"/>).
    /// </summary>
    public sealed class CuttingSheetTextures : ICuttingSheets, IDisposable
    {
        private readonly WindowArtRenderer _renderer;
        private readonly CuttingArt _art;
        private readonly Dictionary<(ColorFamily, int, int, int), RenderTexture> _sheets =
            new Dictionary<(ColorFamily, int, int, int), RenderTexture>();

        public CuttingSheetTextures(WindowArtRenderer renderer, CuttingArt art)
        {
            _renderer = renderer;
            _art = art;
        }

        /// <inheritdoc />
        public Texture Sheet(ColorFamily family, int option, int width, int height)
        {
            var key = (family, option, width, height);
            if (!_sheets.TryGetValue(key, out var sheet))
                _sheets[key] = sheet = _renderer.RenderCuttingSheet(family, _art.Color(family), option, width, height);
            return sheet;
        }

        public void Dispose()
        {
            foreach (var sheet in _sheets.Values)
            {
                if (sheet == null) continue;
                sheet.Release();
                if (Application.isPlaying) UnityEngine.Object.Destroy(sheet);
                else UnityEngine.Object.DestroyImmediate(sheet);
            }
            _sheets.Clear();
        }
    }
}
