using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>D11 · um papelzinho solto na mesa (HTML: ftx_papelzinho, .ftx-papel).</summary>
    public sealed class TablePaperNote
    {
        public TablePaperNote(string text, double2 at, double seconds)
        {
            Text = text;
            At = at;
            Seconds = seconds;
        }

        public string Text { get; }

        /// <summary>O ponto de baixo, no meio do papel, em px lógicos da tela (HTML: left/top com translate(−50%, −100%)).</summary>
        public double2 At { get; }

        /// <summary>Quanto fica à vista (HTML: dur).</summary>
        public double Seconds { get; }

        /// <summary>Há quanto tempo apareceu.</summary>
        public double Age { get; internal set; }
    }
}
