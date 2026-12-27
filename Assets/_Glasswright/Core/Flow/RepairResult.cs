using System.Collections.Generic;

namespace Glasswright.Core.Flow
{
    /// <summary>O que o auto-reparo encontrou e fez (HTML: o retorno e os efeitos de NV.arruma).</summary>
    public sealed class RepairResult
    {
        /// <summary>Incoerências encontradas e consertadas, na ordem em que foram tratadas.</summary>
        public List<Incoherence> Repaired { get; } = new List<Incoherence>();

        /// <summary>Sem saída, o Sr. Hale deixou o vidro que faltava fiado (a apresentação mostra o bilhete dele).</summary>
        public bool GlassOnCredit { get; set; }

        /// <summary>A galeria abriu antes da hora e o Sr. Tobin trouxe a carta da Sra. Pembroke.</summary>
        public bool PembrokeLetter { get; set; }

        /// <summary>Sem saída e tudo entregue: a apresentação mostra o fim da demo (NV.checkEnd).</summary>
        public bool ReachedEnd { get; set; }
    }
}
