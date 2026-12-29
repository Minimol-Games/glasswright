using System;
using System.Collections.Generic;
using Glasswright.Core.Bench.Geometry;
using UnityEngine;

namespace Glasswright.UI.House
{
    /// <summary>C13 · o que os papéis da mesa de montagem mostram do vitral, já na língua do jogo.</summary>
    public sealed class CartoonPage
    {
        /// <summary>O tamanho do vitral no desenho, em px.</summary>
        public Vector2 WindowSize { get; set; }

        /// <summary>O tamanho do vitral em metros.</summary>
        public Vector2 Meters { get; set; }

        /// <summary>A silhueta do vão, em px do desenho.</summary>
        public IReadOnlyList<Vector2> Silhouette { get; set; } = Array.Empty<Vector2>();

        /// <summary>Em quantos painéis o vitral vai.</summary>
        public int Panels { get; set; } = 1;

        /// <summary>O vitral a lápis, para o fundo do cartão.</summary>
        public RenderTexture Sketch { get; set; }

        /// <summary>O vitral em cores, para as peças já no lugar.</summary>
        public RenderTexture Color { get; set; }

        /// <summary>As peças já no lugar na bancada, em px do desenho (HTML: NV.cartProgress).</summary>
        public IReadOnlyList<TriangleMesh> Placed { get; set; } = Array.Empty<TriangleMesh>();

        /// <summary>HTML: NV.dimTxt; "? × ?" antes de medir.</summary>
        public string Size { get; set; } = "";

        /// <summary>HTML: NV.painelTxt.</summary>
        public string PanelCount { get; set; } = "";
    }
}
