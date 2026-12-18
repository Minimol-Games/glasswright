namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D11 · a seta da rolagem pela borda (HTML: .ftq-seta): canto de cima à esquerda do quadrado de 40 px, em px
    /// lógicos, o ângulo em radianos (0 aponta para a direita) e a opacidade; opacidade 0 é a seta escondida.
    /// </summary>
    public readonly struct EdgeArrow
    {
        public EdgeArrow(double left, double top, double angle, double opacity)
        {
            Left = left;
            Top = top;
            Angle = angle;
            Opacity = opacity;
        }

        public double Left { get; }
        public double Top { get; }
        public double Angle { get; }
        public double Opacity { get; }
    }
}
