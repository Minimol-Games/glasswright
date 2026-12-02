namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>Sementes dos cortes a partir do id do vitral. HTML: bancada Q1 (FNV-1a de 32 bits).</summary>
    public static class CutHash
    {
        /// <summary>FNV-1a sobre as unidades UTF-16 do texto, como o charCodeAt do JS. HTML: Q1.</summary>
        public static uint Fnv1a(string text)
        {
            unchecked
            {
                var h = 2166136261u;
                foreach (var ch in text)
                {
                    h ^= ch;
                    h *= 16777619u;
                }
                return h;
            }
        }

        /// <summary>Semente das abas do clássico. HTML: qs, C2(Q1(e.id) ^ a·7919).</summary>
        public static uint ClassicSeed(string windowId, int size) => unchecked(Fnv1a(windowId) ^ (uint)(size * 7919));
    }
}
