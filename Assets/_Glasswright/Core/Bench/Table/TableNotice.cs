namespace Glasswright.Core.Bench.Table
{
    /// <summary>D11 · um aviso no canto da mesa (HTML: o item de V0 e o .aviso na tela).</summary>
    public sealed class TableNotice
    {
        internal TableNotice(string text, string icon, double duration)
        {
            Text = text;
            Icon = icon;
            Duration = duration;
        }

        /// <summary>O texto já traduzido (HTML: texto).</summary>
        public string Text { get; }

        /// <summary>O ícone do HTML ("info", "girar"…) (HTML: ic).</summary>
        public string Icon { get; }

        /// <summary>Quanto fica à vista antes de sair, em segundos (HTML: dur, ftx_dur).</summary>
        public double Duration { get; }

        /// <summary>Há quanto tempo está à vista, em segundos.</summary>
        public double Age { get; internal set; }

        /// <summary>Já está saindo (HTML: .aviso.sai).</summary>
        public bool Leaving => Age >= Duration;
    }
}
