using System;

namespace Glasswright.UI.Paper
{
    /// <summary>E05 · o que o App faz com os toques nas ferramentas da Ada.</summary>
    public sealed class ToolShelfActions
    {
        public Action<string> Select;

        /// <summary>Anda pelo painel: colunas para a direita e linhas para baixo.</summary>
        public Action<int, int> Move;

        /// <summary>Usa ou guarda a escolhida.</summary>
        public Action Toggle;

        /// <summary>Vai à Glass Co.</summary>
        public Action Shop;

        /// <summary>Revê a lição da bancada.</summary>
        public Action<string> Lesson;

        public Action Leave;
    }
}
