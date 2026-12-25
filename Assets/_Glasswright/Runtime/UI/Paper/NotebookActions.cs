using System;

namespace Glasswright.UI.Paper
{
    /// <summary>O que o caderno pede à casa. As escolhas que levam a outro lugar correm com o caderno já fechado.</summary>
    public sealed class NotebookActions
    {
        /// <summary>O botão do passo de agora.</summary>
        public Action Step { get; set; }

        /// <summary>Uma linha de "Depois".</summary>
        public Action<int> Later { get; set; }

        /// <summary>O conteúdo da aba Encomendas com a encomenda pedida escolhida (null: a que o jogo escolhe).</summary>
        public Func<string, NotebookOrders> Orders { get; set; }

        /// <summary>O botão do passo na folha de uma encomenda.</summary>
        public Action<string> OrderStep { get; set; }

        /// <summary>
        /// O conteúdo da aba Cartas lidas com a carta da posição pedida aberta (e já sem a marca de nova) e, no máximo,
        /// tantas linhas à vista.
        /// </summary>
        public Func<int, int, NotebookLetters> Letters { get; set; }

        /// <summary>O conteúdo da aba Ofício com, no máximo, tantas linhas do livro-caixa e tantas lições.</summary>
        public Func<int, int, NotebookCraft> Craft { get; set; }

        /// <summary>"Ir à Glass Co."</summary>
        public Action Shop { get; set; }
    }
}
