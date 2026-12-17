using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D10 · a mão do gesto neste quadro (HTML: A5._mao): a origem do caminho da mão em px da mesa (já com o
    /// translate(x − 18, y − 8)) e o alfa; no girar não há mão, só o rótulo, centrado em <see cref="LabelAnchor"/>
    /// (HTML: a pílula em (x, y − raio − 26)) com <see cref="LabelAlpha"/>.
    /// </summary>
    public readonly struct GestureHandPose
    {
        public GestureHandPose(bool hand, double2 origin, double alpha, bool label = false, double2 labelAnchor = default,
            double labelAlpha = 0)
        {
            Hand = hand;
            Origin = origin;
            Alpha = alpha;
            Label = label;
            LabelAnchor = labelAnchor;
            LabelAlpha = labelAlpha;
        }

        public bool Hand { get; }
        public double2 Origin { get; }
        public double Alpha { get; }
        public bool Label { get; }
        public double2 LabelAnchor { get; }
        public double LabelAlpha { get; }
    }
}
