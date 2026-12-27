namespace Glasswright.Core.Bench.Tools
{
    /// <summary>E05, E08 · o sorteio das demonstrações, sempre igual para a mesma semente (HTML: rnd, LCG 9301/49297/233280).</summary>
    public struct ToolDemoRandom
    {
        private double _t;

        public ToolDemoRandom(double seed) => _t = seed;

        public double Next() => (_t = (_t * 9301 + 49297) % 233280) / 233280;
    }
}
