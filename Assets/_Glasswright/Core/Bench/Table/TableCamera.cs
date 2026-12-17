using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · a câmera da mesa (HTML: C7.cam). Tela = mundo · zoom + translação, em px lógicos de 1920 × 1080. As
    /// ações mexem no alvo (zoom no ponto, arrasto, focar) e o alvo fica dentro dos limites; a câmera atual chega ao
    /// alvo suavemente a cada quadro (<see cref="Update"/>). Com a mesa inclinada (<see cref="Tilted"/>) os pontos da
    /// tela passam pela <see cref="TableTilt"/>.
    /// </summary>
    public sealed class TableCamera
    {
        /// <summary>Zoom máximo (HTML: 2,5).</summary>
        public const double MaxZoom = 2.5;

        /// <summary>Fator de um toque nas teclas de zoom (HTML: zoom_mais / zoom_menos, 1,15).</summary>
        public const double KeyZoomStep = 1.15;

        private const double DefaultMinZoom = .6;
        private const double Smoothing = 14; // HTML: 1 − exp(−dt · 14)
        private const double SnapZoom = 5e-4;
        private const double HalfW = TableLayout.ScreenWidth / 2, HalfH = TableLayout.ScreenHeight / 2;

        /// <summary>Zoom e translação atuais (HTML: cam.z, tx, ty).</summary>
        public double Zoom { get; private set; } = 1;

        public double X { get; private set; }
        public double Y { get; private set; }

        /// <summary>Zoom e translação para onde a câmera vai (HTML: cam.zAlvo, txA, tyA).</summary>
        public double TargetZoom { get; private set; } = 1;

        public double TargetX { get; private set; }
        public double TargetY { get; private set; }

        /// <summary>Zoom de casa, em que as peças espalhadas cabem na tela (HTML: zCasa).</summary>
        public double HomeZoom { get; set; } = 1;

        /// <summary>
        /// Na mesa grande (mesas legíveis ligadas e muitas peças), o zoom em que a mesa inteira cabe na tela; null na
        /// mesa normal (HTML: _ftqGrande.zl).
        /// </summary>
        public double? BigTableZoom { get; set; }

        /// <summary>A referência está aberta em janela: a margem direita da mesa grande fica maior (HTML: refModo).</summary>
        public bool ReferenceWindowOpen { get; set; }

        /// <summary>A mesa 3D está ligada (HTML: GWTILT.on()).</summary>
        public bool Tilted { get; set; }

        /// <summary>Zoom mínimo: 0,6, ou menos na mesa grande (HTML: ftq_zMin).</summary>
        public double MinZoom => math.min(DefaultMinZoom, BigTableZoom ?? DefaultMinZoom);

        /// <summary>Do ponto da tela para o mundo da mesa (HTML: telaParaMundo).</summary>
        public double2 ScreenToWorld(double2 screen)
        {
            var p = Untilt(screen);
            return new double2((p.x - X) / Zoom, (p.y - Y) / Zoom);
        }

        /// <summary>Do mundo da mesa para a tela (HTML: mundoParaTela).</summary>
        public double2 WorldToScreen(double2 world)
        {
            var p = new double2(world.x * Zoom + X, world.y * Zoom + Y);
            return Tilted ? TableTilt.Forward(p) : p;
        }

        /// <summary>
        /// Multiplica o zoom alvo por <paramref name="factor"/> mantendo parado o ponto <paramref name="screen"/>
        /// (HTML: zoomEm).
        /// </summary>
        public void ZoomAt(double2 screen, double factor)
        {
            var p = Untilt(screen);
            var z = Clamp(TargetZoom * factor, MinZoom, MaxZoom);
            var world = new double2((p.x - TargetX) / TargetZoom, (p.y - TargetY) / TargetZoom);
            TargetZoom = z;
            TargetX = p.x - world.x * z;
            TargetY = p.y - world.y * z;
            Limit();
        }

        /// <summary>
        /// Arrasta a mesa <paramref name="delta"/> px de tela; a câmera atual anda junto, só o que os limites deixam
        /// (HTML: deslocar).
        /// </summary>
        public void Pan(double2 delta)
        {
            double x0 = TargetX, y0 = TargetY;
            TargetX += delta.x;
            TargetY += delta.y;
            Limit();
            X += TargetX - x0;
            Y += TargetY - y0;
        }

        /// <summary>
        /// D11 · arrasta a mesa como o <see cref="Pan"/> e põe a câmera atual direto no alvo; devolve quanto ela andou
        /// (HTML: ftq_rolarBorda, deslocar e c.tx = c.txA).
        /// </summary>
        public double2 Scroll(double2 delta)
        {
            double x0 = X, y0 = Y;
            Pan(delta);
            X = TargetX;
            Y = TargetY;
            return new double2(X - x0, Y - y0);
        }

        /// <summary>
        /// D11 · o alvo centrado no ponto <paramref name="world"/> da mesa, no zoom alvo e com os limites; a câmera atual
        /// chega suavemente (HTML: ftq_mapa, ir2).
        /// </summary>
        public void LookAt(double2 world)
        {
            TargetX = HalfW - world.x * TargetZoom;
            TargetY = HalfH - world.y * TargetZoom;
            Limit();
        }

        /// <summary>Volta ao tabuleiro sem zoom (HTML: focarTabuleiro).</summary>
        public void FocusBoard(bool immediate)
        {
            TargetZoom = 1;
            TargetX = 0;
            TargetY = 0;
            if (immediate) Snap();
        }

        /// <summary>
        /// D05 · o momento de janela: o tabuleiro grande e centrado, com z = min(2,5, 1080·,86 / altura), direto no alvo e
        /// sem os limites (HTML: gw103_janela); <paramref name="immediate"/> no movimento reduzido.
        /// </summary>
        public void FocusWindow(bool immediate)
        {
            var board = TableLayout.Board;
            var z = math.min(MaxZoom, TableLayout.ScreenHeight * .86 / board.w);
            TargetZoom = z;
            TargetX = HalfW - (board.x + board.z / 2) * z;
            TargetY = HalfH - (board.y + board.w / 2) * z;
            if (immediate) Snap();
        }

        /// <summary>Zoom de casa, centrado na tela (HTML: centralizar).</summary>
        public void Center(bool immediate)
        {
            var z = HomeZoom;
            TargetZoom = z;
            TargetX = HalfW * (1 - z);
            TargetY = HalfH * (1 - z);
            if (immediate) Snap();
        }

        /// <summary>
        /// Aproxima (nunca afasta) para mostrar <paramref name="rect"/> (x, y, largura, altura no mundo), centrado um
        /// pouco à esquerda e abaixo do meio (HTML: focarTapete).
        /// </summary>
        public void FocusRect(double4 rect)
        {
            var z = Clamp(math.min(TargetZoom, math.min(1380 / (rect.z + 80), 760 / (rect.w + 120))), DefaultMinZoom,
                MaxZoom);
            TargetZoom = z;
            TargetX = 900 - (rect.x + rect.z / 2) * z;
            TargetY = 560 - (rect.y + rect.w / 2) * z;
            Limit();
        }

        /// <summary>Põe a câmera e o alvo num ponto salvo, sem os limites (HTML: _restaurar).</summary>
        public void Restore(double zoom, double x, double y)
        {
            TargetZoom = zoom;
            TargetX = x;
            TargetY = y;
            Snap();
        }

        /// <summary>Um quadro de <paramref name="dt"/> s: a câmera chega perto do alvo (HTML: atualizar).</summary>
        public void Update(double dt, bool reducedMotion)
        {
            var t = reducedMotion ? 1 : 1 - math.exp(-dt * Smoothing);
            Zoom += (TargetZoom - Zoom) * t;
            X += (TargetX - X) * t;
            Y += (TargetY - Y) * t;
            if (math.abs(Zoom - TargetZoom) < SnapZoom) Zoom = TargetZoom;
        }

        /// <summary>
        /// A qualidade dos sprites para o zoom: 1, 1,5, 2 ou 2,5 conforme o maior entre o zoom atual e o alvo, vezes a
        /// densidade de pixels (limitada pelo teto da mesa), até 4 (HTML: qualidadeDesejada).
        /// </summary>
        public static double Quality(double zoom, double targetZoom, double pixelRatio, double ceiling)
        {
            var z = math.max(zoom, targetZoom);
            var step = z <= 1.05 ? 1 : z <= 1.6 ? 1.5 : z <= 2.1 ? 2 : 2.5;
            return math.min(4, math.min(pixelRatio, ceiling) * step);
        }

        /// <summary>
        /// Fator de zoom de um giro da roda de <paramref name="deltaY"/> (px do navegador; com Ctrl, a pinça do
        /// touchpad), invertido pela opção (HTML: wheel da mesa).
        /// </summary>
        public static double WheelFactor(double deltaY, bool ctrl, bool inverted) =>
            math.pow(ctrl ? 1.012 : 1.0015, -deltaY * (inverted ? -1 : 1));

        private double2 Untilt(double2 screen) => Tilted ? TableTilt.Inverse(screen) : screen;

        private void Snap()
        {
            Zoom = TargetZoom;
            X = TargetX;
            Y = TargetY;
        }

        // HTML: _limitarCam, ou ftq_limitarCam na mesa grande.
        private void Limit()
        {
            var z = TargetZoom;
            if (BigTableZoom is { } zl)
            {
                // O mundo da mesa grande é a tela vista com zoom zl; as margens deixam a mesa passar das bordas para
                // a interface não cobrir as peças.
                double x0 = HalfW - HalfW / zl, x1 = HalfW + HalfW / zl, y0 = HalfH - HalfH / zl, y1 = HalfH + HalfH / zl;
                double hw = HalfW / z, hh = HalfH / z, left = 520 / z, right = (ReferenceWindowOpen ? 640 : 480) / z,
                    top = 260 / z, bottom = 240 / z;
                double cx = (HalfW - TargetX) / z, cy = (HalfH - TargetY) / z;
                cx = x1 - x0 + left + right <= 2 * hw ? (x0 + x1) / 2 : Clamp(cx, x0 - left + hw, x1 + right - hw);
                cy = y1 - y0 + top + bottom <= 2 * hh ? (y0 + y1) / 2 : Clamp(cy, y0 - top + hh, y1 + bottom - hh);
                TargetX = HalfW - cx * z;
                TargetY = HalfH - cy * z;
                return;
            }
            double tx = HalfW * (1 - z), ty = HalfH * (1 - z), sx = 900 * z, sy = 520 * z;
            TargetX = Clamp(TargetX, tx - sx, tx + sx);
            TargetY = Clamp(TargetY, ty - sy, ty + sy);
            // O tabuleiro nunca sai da faixa central da tela.
            var b = TableLayout.Board;
            double a = 480 - b.x * z, c = 1440 - (b.x + b.z) * z, d = 260 - b.y * z, e = 820 - (b.y + b.w) * z;
            TargetX = Clamp(TargetX, math.min(a, c), math.max(a, c));
            TargetY = Clamp(TargetY, math.min(d, e), math.max(d, e));
        }

        // HTML: o2, o mínimo vence quando os limites se cruzam.
        private static double Clamp(double x, double lo, double hi) => x < lo ? lo : x > hi ? hi : x;
    }
}
