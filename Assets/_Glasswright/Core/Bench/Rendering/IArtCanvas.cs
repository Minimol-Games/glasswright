namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · o pedaço do contexto 2D do canvas que os detalhes da arte usam (Ve, Se), com a mesma semântica, para o
    /// porte chamar na mesma ordem que o HTML. Traços sempre com ponta e junção redondas (o HTML só usa essas aqui);
    /// <see cref="Translate"/> é a única transformação. Ângulos em radianos, sentido horário na tela (y para baixo).
    /// </summary>
    public interface IArtCanvas
    {
        /// <summary>Largura do traço em px da arte (<c>lineWidth</c>).</summary>
        double LineWidth { get; set; }

        /// <summary>Cor do traço (<c>strokeStyle</c>).</summary>
        void SetStroke(ArtColor color);

        /// <summary>Cor do preenchimento (<c>fillStyle</c>).</summary>
        void SetFill(ArtColor color);

        /// <summary>Gradiente do preenchimento (<c>fillStyle</c>).</summary>
        void SetFill(ArtGradient gradient);

        ArtGradient CreateRadialGradient(double x0, double y0, double r0, double x1, double y1, double r1);

        void Save();

        void Restore();

        void Translate(double x, double y);

        void BeginPath();

        void MoveTo(double x, double y);

        void LineTo(double x, double y);

        void QuadraticCurveTo(double cx, double cy, double x, double y);

        void BezierCurveTo(double c1x, double c1y, double c2x, double c2y, double x, double y);

        void Arc(double x, double y, double radius, double startAngle, double endAngle);

        void Ellipse(double x, double y, double radiusX, double radiusY, double rotation, double startAngle,
            double endAngle);

        void ClosePath();

        /// <summary>Recorta o que vier depois pelo caminho atual, até o <see cref="Restore"/>.</summary>
        void Clip();

        void Fill();

        void Stroke();

        void FillRect(double x, double y, double width, double height);

        void StrokeRect(double x, double y, double width, double height);
    }
}
