using System.Collections.Generic;

namespace Glasswright.UI.Paper
{
    /// <summary>O papel com o vidro de uma encomenda (HTML: vidro, .slip).</summary>
    public sealed class NotebookGlassSlip
    {
        public string Heading { get; set; }
        public List<NotebookGlassRow> Rows { get; } = new List<NotebookGlassRow>();
        public string Note { get; set; }
    }
}
