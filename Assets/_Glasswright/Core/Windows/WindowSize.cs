
namespace Glasswright.Core.Windows
{
    /// <summary>A medida do vão em cm, como o desenho da encomenda a escreve (HTML: NV.cm, NV.redondo, NV.arcoNome, NV.dimTxt).</summary>
    public readonly struct WindowSize
    {
        public WindowSize(int width, int height, bool round, ArchKind arch)
        {
            Width = width;
            Height = height;
            Round = round;
            Arch = arch;
        }

        /// <summary>Largura em cm (NV.cm: Math.round(W·0,15)).</summary>
        public int Width { get; }

        /// <summary>Altura em cm (NV.cm: Math.round(H·0,15)).</summary>
        public int Height { get; }

        /// <summary>Óculo ou rosácea: escreve-se só o diâmetro (NV.redondo).</summary>
        public bool Round { get; }

        /// <summary>O tipo de arco, que vem depois da medida (NV.arcoNome antes do " · ").</summary>
        public ArchKind Arch { get; }

        /// <summary>A medida de uma forma (HTML: NV.dimTxt com a medida real).</summary>
        public static WindowSize Of(WindowShape s)
        {
            var w = JsRound(s.Width * 0.15);
            var h = JsRound(s.Height * 0.15);
            var round = s.Shape != null && (s.Shape.Contains("oculo") || s.Shape.Contains("rosacea"));
            return new WindowSize(w, h, round, ArchOf(s, w));
        }

        // HTML: NV.arcoNome; a flecha f = Math.round(ys·0,15) (NV.cotas).
        private static ArchKind ArchOf(WindowShape s, int w)
        {
            if (s.SpringY <= 0) return ArchKind.None;
            if (s.Shape == "lanceta") return ArchKind.Pointed;
            var f = JsRound(s.SpringY * 0.15);
            return f >= w / 2.0 - 2.5 ? ArchKind.Round : ArchKind.Segmental;
        }

        private static int JsRound(double x) => (int)Unity.Mathematics.math.floor(x + 0.5);
    }
}
