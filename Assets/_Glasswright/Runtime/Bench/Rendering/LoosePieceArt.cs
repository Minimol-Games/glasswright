using System;
using System.Collections.Generic;
using Glasswright.Core.Bench.Geometry;
using Glasswright.Core.Bench.Rendering;
using UnityEngine;

namespace Glasswright.Bench.Rendering
{
    /// <summary>
    /// D13 · as texturas que a mesa usa para desenhar as peças soltas, feitas uma vez por vitral, qualidade e luz (HTML:
    /// os canvases de cada peça: cvSil, cvSolta, cvVerso): a sombra e a espessura (da arte acesa), o relevo da arte
    /// (acesa e mistura com a mesa acesa, apagada com ela apagada) e o verso, com a folha de cada um. Guarda também a
    /// malha de cada peça no desenho, para o verso e o brilho. É dona das texturas que fez (<see cref="Dispose"/>); a
    /// arte acesa no lugar (<see cref="FrontLit"/>) e a apagada (<see cref="FrontUnlit"/>) são de quem as passou.
    /// </summary>
    public sealed class LoosePieceArt : IDisposable
    {
        internal LoosePieceArt(bool lit, double quality, double k, RenderTexture frontLit, RenderTexture frontUnlit,
            RenderTexture shadow,
            PieceSpriteSheet shadowSheet, RenderTexture thickness, PieceSpriteSheet thicknessSheet,
            RenderTexture relief, RenderTexture reliefMixed, PieceSpriteSheet reliefSheet, RenderTexture back,
            IReadOnlyList<TriangleMesh> meshes, RenderTexture liftShadow, PieceSpriteSheet liftShadowSheet,
            RenderTexture glow = null, PieceSpriteSheet glowSheet = null)
        {
            Glow = glow;
            GlowSheet = glowSheet;
            LiftShadow = liftShadow;
            LiftShadowSheet = liftShadowSheet;
            Lit = lit;
            Quality = quality;
            K = k;
            FrontLit = frontLit;
            FrontUnlit = frontUnlit;
            Shadow = shadow;
            ShadowSheet = shadowSheet;
            Thickness = thickness;
            ThicknessSheet = thicknessSheet;
            Relief = relief;
            ReliefMixed = reliefMixed;
            ReliefSheet = reliefSheet;
            Back = back;
            Meshes = meshes;
        }

        /// <summary>Feita para a mesa acesa (relevo aceso e da mistura) ou apagada (relevo apagado).</summary>
        public bool Lit { get; }

        public double Quality { get; }

        /// <summary>Px da arte no lugar (<see cref="FrontLit"/>, <see cref="Back"/>) por px do desenho.</summary>
        public double K { get; }

        public RenderTexture FrontLit { get; }

        /// <summary>A arte apagada no lugar, que a sujeira mostra por baixo com a mesa acesa (D03); de quem a passou.</summary>
        public RenderTexture FrontUnlit { get; }

        public RenderTexture Shadow { get; }

        public PieceSpriteSheet ShadowSheet { get; }

        /// <summary>D04 · a sombra da peça erguida na mão, da arte acesa (HTML: ct, cvSombra).</summary>
        public RenderTexture LiftShadow { get; }

        public PieceSpriteSheet LiftShadowSheet { get; }

        /// <summary>
        /// D04 · a luz colorida da peça erguida, da arte acesa, desfocada e saturada (HTML: lt, cvCor); null com a
        /// mesa apagada.
        /// </summary>
        public RenderTexture Glow { get; }

        public PieceSpriteSheet GlowSheet { get; }

        public RenderTexture Thickness { get; }

        public PieceSpriteSheet ThicknessSheet { get; }

        /// <summary>O relevo da arte acesa (mesa acesa) ou apagada (mesa apagada).</summary>
        public RenderTexture Relief { get; }

        /// <summary>O relevo da mistura das peças fora do tabuleiro (só com a mesa acesa).</summary>
        public RenderTexture ReliefMixed { get; }

        /// <summary>A folha dos dois relevos (as mesmas peças, os mesmos tamanhos).</summary>
        public PieceSpriteSheet ReliefSheet { get; }

        /// <summary>O verso de cada peça no lugar, da arte acesa ou apagada.</summary>
        public RenderTexture Back { get; }

        /// <summary>Os triângulos de cada peça, em px do desenho.</summary>
        public IReadOnlyList<TriangleMesh> Meshes { get; }

        public void Dispose()
        {
            foreach (var t in new[] { Shadow, Thickness, Relief, ReliefMixed, Back, LiftShadow, Glow })
            {
                if (t == null) continue;
                t.Release();
                if (Application.isPlaying) UnityEngine.Object.Destroy(t);
                else UnityEngine.Object.DestroyImmediate(t);
            }
        }
    }
}
