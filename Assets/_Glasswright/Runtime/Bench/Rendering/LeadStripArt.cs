using System;
using System.Collections.Generic;
using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Bench.Rendering
{
    /// <summary>
    /// D13 · os sprites das tiras de chumbo do corte de estrutura (HTML: a6 com tipo "chumbo"), numa folha
    /// (<see cref="WindowArtRenderer.RenderLeadStrips"/>), com a caixa e o centro de cada tira, para desenhá-las soltas
    /// e encaixadas. É dona da textura (<see cref="Dispose"/>).
    /// </summary>
    public sealed class LeadStripArt : IDisposable
    {
        public LeadStripArt(RenderTexture sheetTexture, PieceSpriteSheet sheet, IReadOnlyList<PieceSpriteLayout> layouts,
            IReadOnlyList<double2> centers, double quality, RenderTexture liftShadow = null,
            PieceSpriteSheet liftShadowSheet = null)
        {
            LiftShadow = liftShadow;
            LiftShadowSheet = liftShadowSheet;
            Texture = sheetTexture;
            Sheet = sheet;
            Layouts = layouts;
            Centers = centers;
            Quality = quality;
        }

        /// <summary>A folha com os sprites das tiras.</summary>
        public RenderTexture Texture { get; }

        /// <summary>O lugar de cada tira na folha.</summary>
        public PieceSpriteSheet Sheet { get; }

        /// <summary>A caixa e o tamanho do sprite de cada tira.</summary>
        public IReadOnlyList<PieceSpriteLayout> Layouts { get; }

        /// <summary>O centro de cada tira no desenho (HTML: cx, cy).</summary>
        public IReadOnlyList<double2> Centers { get; }

        public double Quality { get; }

        /// <summary>D04 · a sombra de cada tira erguida na mão (HTML: ct da tira), numa folha própria; pode faltar.</summary>
        public RenderTexture LiftShadow { get; }

        public PieceSpriteSheet LiftShadowSheet { get; }

        /// <summary>D04 · a sombra da tira <paramref name="i"/> na folha das sombras: x, y, largura e altura em px.</summary>
        public double4 LiftShadowSlot(int i)
        {
            var e = PieceEffectLayout.For(PieceEffect.LiftShadow, Layouts[i].PixelWidth, Layouts[i].PixelHeight,
                Quality, 0);
            return new double4(LiftShadowSheet.Slots[i].x, LiftShadowSheet.Slots[i].y, e.Width, e.Height);
        }

        /// <summary>O sprite da tira <paramref name="i"/> na folha: x, y, largura e altura em px.</summary>
        public double4 Slot(int i) =>
            new double4(Sheet.Slots[i].x, Sheet.Slots[i].y, Layouts[i].PixelWidth, Layouts[i].PixelHeight);

        public void Dispose()
        {
            foreach (var t in new[] { Texture, LiftShadow })
            {
                if (t == null) continue;
                t.Release();
                if (Application.isPlaying) UnityEngine.Object.Destroy(t);
                else UnityEngine.Object.DestroyImmediate(t);
            }
        }
    }
}
