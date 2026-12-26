using System;

namespace Glasswright.UI.Paper
{
    /// <summary>E06 · o que o App faz com os toques na estante de pranchas.</summary>
    public sealed class BoardShelfActions
    {
        /// <summary>Escolhe a prancha pela posição.</summary>
        public Action<int> Select;

        /// <summary>Anda pela fila.</summary>
        public Action<int> Move;

        /// <summary>A ação da escolhida: levar à mesa, ir para a mesa ou abrir a pasta.</summary>
        public Action Main;

        /// <summary>Desfaz a escolhida.</summary>
        public Action Undo;

        public Action Leave;
    }
}
