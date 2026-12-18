using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · um efeito do encaixe em curso (HTML: um item de fx com tipo, p, t, dur e a). O tempo começa negativo
    /// quando o efeito espera (o contorno do encaixe, as vizinhas que acendem em cascata); o efeito acaba em
    /// <see cref="Duration"/>.
    /// </summary>
    public sealed class SnapEffect
    {
        /// <summary>Cor do contorno do encaixe (HTML: d6 "255,222,150").</summary>
        public static readonly int3 SnapRgb = new int3(255, 222, 150);

        /// <summary>Cor do contorno do clarão com a mesa de luz acesa (HTML: "255,236,190").</summary>
        public static readonly int3 FlashLitRgb = new int3(255, 236, 190);

        /// <summary>Cor do contorno do clarão com a mesa de luz apagada (HTML: "255,214,150").</summary>
        public static readonly int3 FlashUnlitRgb = new int3(255, 214, 150);

        /// <summary>Cor do preenchimento do clarão (HTML: rgba(255,240,205,…)).</summary>
        public static readonly int3 FlashFillRgb = new int3(255, 240, 205);

        public SnapEffect(SnapEffectKind kind, TablePiece piece, double time, double duration, double alpha = 1)
        {
            Kind = kind;
            Piece = piece;
            Time = time;
            Duration = duration;
            Alpha = alpha;
        }

        public SnapEffectKind Kind { get; }

        /// <summary>A peça do efeito (HTML: p).</summary>
        public TablePiece Piece { get; }

        /// <summary>Segundos desde o começo; negativo enquanto espera (HTML: t).</summary>
        public double Time { get; internal set; }

        /// <summary>Duração em segundos (HTML: dur).</summary>
        public double Duration { get; }

        /// <summary>O alfa de quem acende (HTML: a): ,35 a peça, ,16 as vizinhas.</summary>
        public double Alpha { get; }

        /// <summary>A fração do tempo, t / dur (HTML: r).</summary>
        public double Progress => Time / Duration;

        /// <summary>Já começou (HTML: o.t &lt; 0 não desenha).</summary>
        public bool Started => Time >= 0;

        /// <summary>
        /// A força do clarão: sen(π · min(1, 1,6r)) · (1 − ,4r); nada quando chega a 0 (HTML: _desenharPisca).
        /// </summary>
        public double FlashStrength =>
            math.sin(math.PI_DBL * math.min(1, Progress * 1.6)) * (1 - Progress * .4);

        /// <summary>O alfa do contorno (HTML: d6, o t): (1 − r) · ,55 no encaixe e ,55 · força no clarão.</summary>
        public double OutlineAlpha => Kind == SnapEffectKind.Snap ? (1 - Progress) * .55 : .55 * FlashStrength;

        /// <summary>A largura base do contorno em px da mesa (HTML: d6, o r): 2 + 4(1 − r) no encaixe e 3 + 7r no
        /// clarão.</summary>
        public double OutlineWidth => Kind == SnapEffectKind.Snap ? 2 + 4 * (1 - Progress) : 3 + 7 * Progress;

        /// <summary>O alfa do preenchimento do clarão (HTML: ,16 · força).</summary>
        public double FlashFillAlpha => .16 * FlashStrength;

        /// <summary>O alfa da arte acesa somada de quem acende (HTML: a · (1 − r)²).</summary>
        public double LightAlpha => Alpha * (1 - Progress) * (1 - Progress);
    }
}
