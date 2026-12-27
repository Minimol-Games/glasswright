using System;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>D11 · um aviso no canto da mesa (HTML: o item de V0 e o .aviso na tela).</summary>
    public sealed class TableNotice
    {
        private readonly Action _action;

        internal TableNotice(string text, string icon, double duration, string actionText = null, Action action = null)
        {
            ActionText = actionText;
            _action = action;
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

        /// <summary>O texto do botão, ou null no aviso sem botão (HTML: B0, .aviso.com-acao).</summary>
        public string ActionText { get; }

        /// <summary>Aperta o botão: o aviso começa a sair e a ação roda, uma vez só.</summary>
        public void Act()
        {
            if (_action == null || Leaving) return;
            Age = Duration;
            _action();
        }

        /// <summary>Já está saindo (HTML: .aviso.sai).</summary>
        public bool Leaving => Age >= Duration;
    }
}
