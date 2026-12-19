using Glasswright.Core.Glass;

namespace Glasswright.Core.House
{
    /// <summary>O que a legenda de perto da estante de vidro diz (HTML: ge.st vidros, caption).</summary>
    public readonly struct GlassRackCaption
    {
        public GlassRackCaption(bool justArrived, bool counted, GlassAmounts coming, bool anyBuilt)
        {
            JustArrived = justArrived;
            Counted = counted;
            Coming = coming;
            AnyBuilt = anyBuilt;
        }

        /// <summary>Começa com "Chegou vidro" (de.vid.novo).</summary>
        public bool JustArrived { get; }

        /// <summary>O vidro é recurso (vidMode "on"): legenda da estante e o que vem; senão, "Estoque de folhas e sobras".</summary>
        public bool Counted { get; }

        /// <summary>O que vem a caminho (carga, senão pedido); null se nada.</summary>
        public GlassAmounts Coming { get; }

        /// <summary>Já há desenho montado; sem ele, a linha "a pasta da galeria abre depois…".</summary>
        public bool AnyBuilt { get; }
    }
}
