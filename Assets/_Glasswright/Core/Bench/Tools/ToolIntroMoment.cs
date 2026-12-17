using Glasswright.Core.Bench.Table;

namespace Glasswright.Core.Bench.Tools
{
    /// <summary>
    /// D10 · o momento da mesa que decide se a Ada pode apresentar uma ferramenta (HTML: S, v.feitas, v.completo, a2,
    /// GW10.ui).
    /// </summary>
    public readonly struct ToolIntroMoment
    {
        public ToolIntroMoment(BenchStage stage, int done, bool finished = false, bool blocked = false)
        {
            Stage = stage;
            Done = done;
            Finished = finished;
            Blocked = blocked;
        }

        /// <summary>A etapa da mesa (HTML: S).</summary>
        public BenchStage Stage { get; }

        /// <summary>Peças já no lugar (HTML: v.feitas).</summary>
        public int Done { get; }

        /// <summary>A mesa está completa ou o painel do fim está aberto (HTML: v.completo, a2).</summary>
        public bool Finished { get; }

        /// <summary>A mesa de corte está aberta por cima da bancada (HTML: GW10.ui).</summary>
        public bool Blocked { get; }
    }
}
