using Glasswright.Core.Glass;
using Glasswright.Core.Windows;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C10 · onde os painéis do vitral, as barras de ferro, o pano e a câmera ficam na instalação, em metros: x para a
    /// direita, y para cima e z a distância à frente da parede. HTML: Ze.cuts, H.panels (start e end), H.bars,
    /// H.curtain e H.CAM.close.
    /// </summary>
    public sealed class InstallLayout
    {
        private readonly double2 _origin;

        /// <param name="shape">A forma do vitral da encomenda.</param>
        /// <param name="origin">O centro do vão em x e a altura do peitoril (HTML: H.win.cx, sill).</param>
        public InstallLayout(WindowShape shape, double2 origin)
        {
            _origin = origin;
            Width = shape.Width * GlassRules.MetersPerPixel;
            Height = shape.Height * GlassRules.MetersPerPixel;
            PanelCount = WindowPanels.Count(shape.Height);
        }

        public double Width { get; }

        public double Height { get; }

        public int PanelCount { get; }

        /// <summary>A altura de cada painel: o vitral cortado em partes iguais (HTML: Ze.cuts).</summary>
        public double PanelHeight => Height / PanelCount;

        /// <summary>O centro do vão.</summary>
        public double2 Center => new double2(_origin.x, _origin.y + Height / 2);

        /// <summary>
        /// O pé do painel encostado na parede, antes de subir; ele fica inclinado 0,2 rad para trás e virado 0,3 rad
        /// (HTML: userData.start). Fica 15 cm mais à frente que no HTML, onde o lambri corta o vidro.
        /// </summary>
        public double3 Leaning(int panel) => new double3(0.55 + panel * 0.3, 0.03, 0.57 - panel * 0.1);

        /// <summary>O pé do painel no vão, de baixo para cima (HTML: userData.end).</summary>
        public double3 Placed(int panel) => new double3(_origin.x, _origin.y + panel * PanelHeight, 0.03);

        /// <summary>As barras de ferro entre os painéis (HTML: H.bars, Ze.cuts.slice(1, -1)).</summary>
        public int BarCount => PanelCount - 1;

        /// <summary>O centro de uma barra; o comprimento é a largura mais 6 cm.</summary>
        public double3 Bar(int index) => new double3(_origin.x, _origin.y + (index + 1) * PanelHeight, 0.055);

        /// <summary>O alto do pano, preso atrás do vão (HTML: H.curtain).</summary>
        public double3 ClothTop => new double3(_origin.x, _origin.y + Height + 0.05, -0.24);

        /// <summary>A câmera de perto, para onde ela vai ao pegar o primeiro painel (HTML: H.CAM.close.pos).</summary>
        public double3 CloseCamera => new double3(_origin.x + 0.75, Center.y, 4);

        /// <summary>O campo de visão vertical dela, em graus (HTML: max(24, 2·atan((big + 1,1)/2/4))).</summary>
        public double CloseFieldOfView =>
            math.max(24, math.degrees(2 * math.atan((math.max(Height, Width * 9 / 16) + 1.1) / 2 / 4)));

        /// <summary>
        /// A câmera da revelação, já no fim do recuo: a janela no terço de cima e a mancha de cor no chão.
        /// HTML: H.REVEAL.pos.lerp(H.REVEAL.tgt, −0,12) menos 0,1 em y (n.GWrevFim).
        /// </summary>
        public double3 RevealCamera =>
            math.lerp(new double3(_origin.x + 0.85, Center.y + 0.15, 5 + Height * 0.4), RevealFocus, -0.12) - new double3(0, 0.1, 0);

        /// <summary>Para onde ela olha (HTML: H.REVEAL.tgt mais 0,05 em y).</summary>
        public double3 RevealTarget => RevealFocus + new double3(0, 0.05, 0);

        /// <summary>O campo de visão vertical dela, em graus (HTML: H.REVEAL.fov).</summary>
        public const double RevealFieldOfView = 50;

        private double3 RevealFocus => new double3(_origin.x + 0.05, math.max(0.6, Center.y - Height * 0.55 - 0.45), 0);
    }
}
