using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · um passo do desenho de uma peça solta, como o canvas faz: translate(<see cref="Position"/>),
    /// rotate(<see cref="Angle"/>), scale(<see cref="Scale"/>), scale(−1, 1) se <see cref="Mirrored"/>, e o sprite na caixa <see cref="Rect"/>
    /// (x, y, largura, altura em px da mesa) com alfa <see cref="Alpha"/>, em source-over ou somado (lighter).
    /// </summary>
    public readonly struct LooseDraw
    {
        public LooseDraw(LooseSprite sprite, LooseArt art, double2 position, double angle, bool mirrored, double4 rect,
            double alpha, bool additive, SpecularBand band = default, double scale = 1, double2? stretch = null,
            LooseBlend blend = LooseBlend.Normal)
        {
            Blend = blend;
            Stretch = stretch ?? new double2(1, 1);
            Scale = scale;
            Sprite = sprite;
            Art = art;
            Position = position;
            Angle = angle;
            Mirrored = mirrored;
            Rect = rect;
            Alpha = alpha;
            Additive = additive;
            Band = band;
        }

        public LooseSprite Sprite { get; }

        /// <summary>
        /// D04 · a escala depois do giro, em volta de <see cref="Position"/>: a caixa e a peça crescem juntas (HTML: a
        /// peça erguida, scale(1 + ,06K)).
        /// </summary>
        public double Scale { get; }

        /// <summary>
        /// D04 · a escala em x e y depois de <see cref="Scale"/>, antes do espelho: o aperto da peça recém-pega (HTML:
        /// scale(1 + _ftqSq, 1 − _ftqSq)).
        /// </summary>
        public double2 Stretch { get; }

        /// <summary>D04 · multiply ou screen, na luz colorida da peça erguida (<see cref="LooseSprite.Glow"/>).</summary>
        public LooseBlend Blend { get; }

        /// <summary>A arte do relevo ou do verso; nos outros passos, a acesa.</summary>
        public LooseArt Art { get; }

        public double2 Position { get; }

        public double Angle { get; }

        public bool Mirrored { get; }

        public double4 Rect { get; }

        public double Alpha { get; }

        /// <summary>Soma em vez de source-over (HTML: globalCompositeOperation = "lighter").</summary>
        public bool Additive { get; }

        /// <summary>A faixa do brilho, no sprite do brilho (só em <see cref="LooseSprite.Specular"/>).</summary>
        public SpecularBand Band { get; }
    }
}
