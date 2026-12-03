using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · o canvas de um efeito da peça (<see cref="PieceEffect"/>): tamanho, margem, onde o sprite é desenhado
    /// dentro dele e o desfoque, como as funções da bancada do HTML montam. A margem é a que o HTML guarda no canvas
    /// (margem): quem compõe desenha o efeito na caixa da peça aumentada de margem / q px lógicos.
    /// </summary>
    public sealed class PieceEffectLayout
    {
        private PieceEffectLayout(PieceEffect effect, int width, int height, int margin, double4 draw, int blur,
            int rimShift)
        {
            Effect = effect;
            Width = width;
            Height = height;
            Margin = margin;
            Draw = draw;
            Blur = blur;
            RimShift = rimShift;
        }

        public PieceEffect Effect { get; }

        /// <summary>Tamanho do canvas do efeito, em px.</summary>
        public int Width { get; }

        public int Height { get; }

        /// <summary>Margem em px do sprite (HTML: canvas.margem); 0 na silhueta.</summary>
        public int Margin { get; }

        /// <summary>Onde o sprite vai no canvas: x, y, largura e altura em px (pode ser fracionário).</summary>
        public double4 Draw { get; }

        /// <summary>Desvio padrão do desfoque, em px do canvas (HTML: filter blur(Npx)); 0 sem desfoque.</summary>
        public int Blur { get; }

        /// <summary>No relevo, quanto o sprite desce para recortar o fio de luz (px); 0 nos outros.</summary>
        public int RimShift { get; }

        /// <summary>
        /// O canvas do efeito para um sprite de <paramref name="spriteWidth"/> × <paramref name="spriteHeight"/> px na
        /// qualidade <paramref name="quality"/>. O relevo usa <paramref name="reliefScale"/> (<see cref="ReliefScale"/>).
        /// </summary>
        public static PieceEffectLayout For(PieceEffect effect, int spriteWidth, int spriteHeight, double quality,
            double reliefScale)
        {
            double w = spriteWidth, h = spriteHeight;
            switch (effect)
            {
                case PieceEffect.LiftShadow:
                {
                    // HTML: ct, o = ceil(10a), blur(round(6a)), sprite em (o, o).
                    var o = (int)math.ceil(10 * quality);
                    return new PieceEffectLayout(effect, spriteWidth + o * 2, spriteHeight + o * 2, o,
                        new double4(o, o, w, h), Round(6 * quality), 0);
                }
                case PieceEffect.LooseShadow:
                {
                    // HTML: gwSombraC, k = 0,5, mg = ceil(13q), canvas max(4, round((W + 2mg)·k)),
                    // blur(max(1, round(4,5q·k))), sprite em mg·k com metade do tamanho.
                    const double k = .5;
                    var mg = (int)math.ceil(13 * quality);
                    return new PieceEffectLayout(effect, math.max(4, Round((w + mg * 2) * k)),
                        math.max(4, Round((h + mg * 2) * k)), mg, new double4(mg * k, mg * k, w * k, h * k),
                        math.max(1, Round(4.5 * quality * k)), 0);
                }
                case PieceEffect.Thickness:
                {
                    // HTML: gwSilueta, max(4, round(W·0,5)), o sprite esticado no canvas todo.
                    int cw = math.max(4, Round(w * .5)), ch = math.max(4, Round(h * .5));
                    return new PieceEffectLayout(effect, cw, ch, 0, new double4(0, 0, cw, ch), 0, 0);
                }
                case PieceEffect.Glow:
                {
                    // HTML: lt, o = ceil(26a), t = 0,5, canvas (W + 2o)·t arredondado para cima (z2),
                    // blur(round(9a·t)) saturate(1,6), sprite em o·t com metade do tamanho.
                    const double t = .5;
                    var o = (int)math.ceil(26 * quality);
                    return new PieceEffectLayout(effect, Canvas((w + o * 2) * t), Canvas((h + o * 2) * t), o, new double4(o * t, o * t, w * t, h * t),
                        Round(9 * quality * t), 0);
                }
                default:
                {
                    // HTML: Hc, r = ceil(6a), sprite em (r, r), fio de luz recortado pelo sprite
                    // max(1, round(1,2a)) px abaixo.
                    var r = (int)math.ceil(6 * reliefScale);
                    return new PieceEffectLayout(effect, spriteWidth + r * 2, spriteHeight + r * 2, r,
                        new double4(r, r, w, h), 0, math.max(1, Round(1.2 * reliefScale)));
                }
            }
        }

        /// <summary>
        /// A escala que a mesa passa ao relevo: px do sprite por px lógico da mesa (HTML: Hc(l, l.width / S), S =
        /// largura da caixa na mesa).
        /// </summary>
        public static double ReliefScale(PieceSpriteLayout sprite, double boardScale) =>
            sprite.PixelWidth / (sprite.Width * boardScale);

        // HTML: Math.round.
        private static int Round(double x) => (int)math.floor(x + .5);

        // HTML: z2, o canvas tem max(1, ceil(lado)) px.
        private static int Canvas(double side) => math.max(1, (int)math.ceil(side));
    }
}
