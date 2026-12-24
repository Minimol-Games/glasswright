using Glasswright.Core.Windows;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C09 · o que a lupa da medição mostra, no canvas de 420 × 420 do HTML: a escala que para na marca de latão, a
    /// aresta da janela e o risco de lápis da tentativa anterior. HTML: B0 (fita e régua) e GWlupaVara (compasso).
    /// </summary>
    public readonly struct LensReading
    {
        /// <summary>O x da marca de latão, onde se lê (HTML: 250).</summary>
        public const double MarkX = 250;

        /// <summary>O lado do canvas.</summary>
        public const double CanvasSize = 420;

        private LensReading(MeasureSession session)
        {
            var d = session.Current;
            Kind = d.Kind;
            Tool = d.Tool;
            Reading = session.Reading;
            Touching = session.Touching;
            Bent = session.Bent;
            var compass = Tool == MeasuringTool.BeamCompass;
            // HTML: z = 1,3 a menos de 6 cm da medida; o compasso não aproxima.
            Zoom = !compass && math.abs(d.Real - Reading) <= 6 ? 1.3 : 1;
            HasEdge = false;
            EdgeX = 0;
            HasMiss = false;
            MissX = 0;
            MissShort = false;
            if (compass) return;
            EdgeX = XOf(d.Real);
            HasEdge = EdgeX < CanvasSize;
            if (session.LastMiss is not { } miss) return;
            HasMiss = true;
            MissX = XOf(miss);
            MissShort = miss < d.Real;
        }

        public static LensReading Of(MeasureSession session) => new LensReading(session);

        public DimensionKind Kind { get; }
        public MeasuringTool Tool { get; }

        /// <summary>A leitura, em cm.</summary>
        public double Reading { get; }

        public double Zoom { get; }

        /// <summary>Px do canvas por cm (HTML: r = 30 · z).</summary>
        public double PixelsPerCm => 30 * Zoom;

        /// <summary>A marca encosta na aresta, ou o giz deita na pedra.</summary>
        public bool Touching { get; }

        /// <summary>A fita está torta.</summary>
        public bool Bent { get; }

        /// <summary>A aresta da janela já entrou na lupa; o compasso não a mostra, porque a mira é o giz.</summary>
        public bool HasEdge { get; }

        public double EdgeX { get; }

        /// <summary>A aresta é de pedra na nascente e no vértice do arco, e de madeira no resto (HTML: aresta).</summary>
        public bool StoneEdge => Kind == DimensionKind.Spring || Kind == DimensionKind.Rise;

        /// <summary>Há o risco de lápis onde a mão soltou da última vez (HTML: GWrisco).</summary>
        public bool HasMiss { get; }

        public double MissX { get; }

        /// <summary>A tentativa anterior ficou curta ("faltou"), senão passou.</summary>
        public bool MissShort { get; }

        /// <summary>O número escrito embaixo, em cm inteiros (HTML: Math.round(n)).</summary>
        public int RoundedReading => (int)math.floor(Reading + 0.5);

        /// <summary>O primeiro e o último traço de 1 cm à vista (HTML: floor(n − 8/z) até n).</summary>
        public int FirstTick => (int)math.max(0, math.floor(Reading - 8 / Zoom));

        public int LastTick => (int)math.floor(Reading + 1e-6);

        /// <summary>O x de uma medida em cm.</summary>
        public double XOf(double centimeters) => MarkX + (centimeters - Reading) * PixelsPerCm;
    }
}
