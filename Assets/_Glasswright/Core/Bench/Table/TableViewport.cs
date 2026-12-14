using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · onde a tela lógica da mesa (1920 × 1080) fica dentro da janela: inteira, na maior escala que cabe,
    /// centrada, com faixas do lado que sobra (o palco do HTML). Pixels da janela com y para cima, como no Input
    /// System; a tela lógica tem y para baixo, como o canvas.
    /// </summary>
    public readonly struct TableViewport
    {
        private TableViewport(double width, double height, double4 rect, double scale)
        {
            Width = width;
            Height = height;
            Rect = rect;
            Scale = scale;
        }

        /// <summary>Tamanho da janela em pixels.</summary>
        public double Width { get; }

        public double Height { get; }

        /// <summary>A área da tela lógica na janela, normalizada (x, y, largura, altura; y de baixo), como Camera.rect.</summary>
        public double4 Rect { get; }

        /// <summary>Pixels da janela por px lógico.</summary>
        public double Scale { get; }

        /// <summary>Encaixa a tela lógica numa janela de <paramref name="width"/> × <paramref name="height"/>.</summary>
        public static TableViewport Fit(double width, double height)
        {
            var scale = math.min(width / TableLayout.ScreenWidth, height / TableLayout.ScreenHeight);
            double w = TableLayout.ScreenWidth * scale, h = TableLayout.ScreenHeight * scale;
            var rect = new double4((width - w) / 2 / width, (height - h) / 2 / height, w / width, h / height);
            return new TableViewport(width, height, rect, scale);
        }

        /// <summary>Da tela lógica (y para baixo) ao pixel da janela (y para cima).</summary>
        public double2 ToPixel(double2 logical)
        {
            double x0 = Rect.x * Width, y0 = Rect.y * Height;
            return new double2(x0 + logical.x * Scale, y0 + (TableLayout.ScreenHeight - logical.y) * Scale);
        }

        /// <summary>Do pixel da janela (y para cima) à tela lógica (y para baixo).</summary>
        public double2 ToLogical(double2 pixel)
        {
            double x0 = Rect.x * Width, y0 = Rect.y * Height;
            return new double2((pixel.x - x0) / Scale, TableLayout.ScreenHeight - (pixel.y - y0) / Scale);
        }

        /// <summary>O pixel da janela cai na tela lógica (fora das faixas).</summary>
        public bool Contains(double2 pixel)
        {
            var p = ToLogical(pixel);
            return p.x >= 0 && p.x <= TableLayout.ScreenWidth && p.y >= 0 && p.y <= TableLayout.ScreenHeight;
        }
    }
}
