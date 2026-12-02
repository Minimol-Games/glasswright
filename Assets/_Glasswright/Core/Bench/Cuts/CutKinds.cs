using System;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>Ids do HTML de cada corte.</summary>
    public static class CutKinds
    {
        private static readonly string[] HtmlIds = { "classico", "radial", "chumbo", "estrutura" };

        /// <summary>Id do HTML (classico, radial, chumbo, estrutura).</summary>
        public static string HtmlId(this CutKind kind) => HtmlIds[(int)kind];

        /// <summary>Corte pelo id do HTML.</summary>
        public static CutKind FromHtmlId(string id)
        {
            var i = Array.IndexOf(HtmlIds, id);
            if (i < 0) throw new ArgumentException("corte desconhecido: " + id, nameof(id));
            return (CutKind)i;
        }
    }
}
