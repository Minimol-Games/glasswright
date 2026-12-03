using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · a faixa de brilho especular que corre a 45° pela mesa conforme a câmera anda (HTML: gwBrilho, uma faixa
    /// a cada 560 px de tela). Na peça é um gradiente de (255, 248, 228) com alfa 0 → 1 → 0, recortado pelo sprite e
    /// somado (lighter); no tabuleiro, (255, 246, 222) com alfa até 0,075, recortado pela silhueta (gwBrilhoMesa).
    /// </summary>
    public readonly struct SpecularBand
    {
        /// <summary>Distância entre faixas, em px de tela (HTML: PER).</summary>
        public const double Period = 560;

        /// <summary>Alfa no meio da faixa do tabuleiro (HTML: gwBrilhoMesa).</summary>
        public const double BoardAlpha = .075;

        /// <summary>Cor do brilho da peça (HTML: gwBrilho), 0–255.</summary>
        public static readonly double3 PieceColor = new double3(255, 248, 228);

        /// <summary>Cor do brilho do tabuleiro (HTML: gwBrilhoMesa), 0–255.</summary>
        public static readonly double3 BoardColor = new double3(255, 246, 222);

        private const double Diagonal = .70711; // HTML: cos 45°, como está no código
        private const double PieceHalfWidth = 62, BoardHalfWidth = 70; // px de tela
        private const double TiltForFullLamp = .0349; // HTML: 2° de inclinação acende o brilho todo

        private SpecularBand(bool drawn, double alpha, int spriteWidth, int spriteHeight, double2 start, double2 end)
        {
            Drawn = drawn;
            Alpha = alpha;
            SpriteWidth = spriteWidth;
            SpriteHeight = spriteHeight;
            Start = start;
            End = end;
        }

        /// <summary>Se a faixa passa pela peça (senão o HTML não desenha nada).</summary>
        public bool Drawn { get; }

        /// <summary>Alfa com que o sprite do brilho é somado à peça.</summary>
        public double Alpha { get; }

        /// <summary>Tamanho do sprite do brilho (meia resolução do sprite da peça), em px.</summary>
        public int SpriteWidth { get; }

        public int SpriteHeight { get; }

        /// <summary>Pontas do gradiente: no sprite do brilho (peça) ou em px da mesa (tabuleiro).</summary>
        public double2 Start { get; }

        public double2 End { get; }

        /// <summary>A câmera da mesa: zoom e translação em px de tela (HTML: me.cam z, tx, ty).</summary>
        public readonly struct Camera
        {
            public Camera(double zoom, double x, double y)
            {
                Zoom = zoom;
                X = x;
                Y = y;
            }

            public double Zoom { get; }
            public double X { get; }
            public double Y { get; }
        }

        /// <summary>
        /// O brilho de uma peça desenhada com centro <paramref name="center"/> (px da mesa), girada
        /// <paramref name="angle"/>, na caixa local <paramref name="box"/> (x, y, largura, altura em px da mesa) com um
        /// sprite de <paramref name="spriteWidth"/> × <paramref name="spriteHeight"/> px e alfa
        /// <paramref name="alpha"/>; erguida, a inclinação <paramref name="tilt"/> acende mais (HTML: gwBrilho).
        /// </summary>
        public static SpecularBand ForPiece(Camera camera, double2 center, double angle, double4 box, int spriteWidth,
            int spriteHeight, double alpha, bool lifted, double tilt)
        {
            double ch = math.cos(angle), sh = math.sin(angle);
            double ex = box.x + box.z / 2, ey = box.y + box.w / 2;
            double wx = center.x + ex * ch - ey * sh, wy = center.y + ex * sh + ey * ch;
            var del = Offset((wx * camera.Zoom + camera.X + (wy * camera.Zoom + camera.Y)) * Diagonal);
            double hw = PieceHalfWidth / camera.Zoom, dw = del / camera.Zoom;
            var hd = math.sqrt(box.z * box.z + box.w * box.w) / 2;
            if (math.abs(dw) > hd + hw) return default;

            int sw = math.max(6, Round(spriteWidth * .5)), sg = math.max(6, Round(spriteHeight * .5));
            var k = sw / box.z;
            double nx = Diagonal * (ch + sh), ny = Diagonal * (ch - sh);
            double cx = sw / 2.0 - nx * dw * k, cy = sg / 2.0 - ny * dw * k, r = hw * k;
            var lamp = lifted ? math.min(1, math.abs(tilt) / TiltForFullLamp) : 0;
            return new SpecularBand(true, alpha * (.11 + .07 * lamp), sw, sg, new double2(cx - nx * r, cy - ny * r),
                new double2(cx + nx * r, cy + ny * r));
        }

        /// <summary>
        /// As faixas que passam pelo tabuleiro <paramref name="board"/> (x, y, largura, altura em px da mesa), cada uma
        /// pintada na caixa do tabuleiro com 10 px de folga e recortada pela silhueta (HTML: gwBrilhoMesa).
        /// </summary>
        public static IReadOnlyList<SpecularBand> ForBoard(Camera camera, double4 board)
        {
            double cx = board.x + board.z / 2, cy = board.y + board.w / 2;
            var del = Offset((cx * camera.Zoom + camera.X + (cy * camera.Zoom + camera.Y)) * Diagonal);
            var hw = BoardHalfWidth / camera.Zoom;
            var bands = new List<SpecularBand>();
            for (var i = -2; i <= 2; i++)
            {
                var off = (-del + i * Period) / camera.Zoom;
                if (math.abs(off) > (board.z + board.w) * .36 + hw) continue;
                bands.Add(new SpecularBand(true, BoardAlpha, 0, 0,
                    new double2(cx + Diagonal * (off - hw), cy + Diagonal * (off - hw)),
                    new double2(cx + Diagonal * (off + hw), cy + Diagonal * (off + hw))));
            }
            return bands;
        }

        // HTML: ((P + PER/2) % PER + PER) % PER − PER/2; o % do JS e o do C# têm o sinal do dividendo.
        private static double Offset(double p) => ((p + Period / 2) % Period + Period) % Period - Period / 2;

        private static int Round(double x) => (int)math.floor(x + .5);
    }
}
