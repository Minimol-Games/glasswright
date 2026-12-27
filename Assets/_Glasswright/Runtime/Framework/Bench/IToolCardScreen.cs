using System;
using Glasswright.Core.Bench.Tools;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// E08 · a tela do cartão de ferramenta nova por cima da mesa (HTML: GWL8 SCR.cartao). Implementada pela view da UI;
    /// a bancada a recebe no Inspector, diz qual cartão mostrar e recebe o "Entendi" (botão, Enter, Espaço, Esc, A ou
    /// B do gamepad). Quem decide se o "Entendi" já vale é a <see cref="ToolCardQueue"/>.
    /// </summary>
    public interface IToolCardScreen
    {
        /// <summary>Mostra o cartão; null esconde.</summary>
        void Show(ToolCard card);

        /// <summary>O "Entendi" perde o ar apagado (HTML: a classe espera sai).</summary>
        void SetReady(bool ready);

        /// <summary>A demonstração fica parada (A10; HTML: red()).</summary>
        bool ReducedMotion { set; }

        /// <summary>O jogador apertou o "Entendi".</summary>
        event Action Confirmed;
    }
}
